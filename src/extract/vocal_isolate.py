# -*- coding: utf-8 -*-
"""纯 numpy + onnxruntime 的 MDX-Net 人声分离（Kim_Vocal_2 / Voc_FT），供音色提取器净化参考音色。
不依赖 torch / audio-separator；44.1k 立体声 → STFT(n_fft=7680, hop=1024) → ONNX → iSTFT → 22.05k 单声道。
"""
import os, sys, json
import numpy as np
import soundfile as sf
import soxr

SR = 44100
N_FFT = 7680
HOP = 1024
DIM_F = 3072
FRAMES = 256
SEG = 256
OVERLAP = 0.25
COMPENSATE = 1.009
TRIM = N_FFT // 2
N_BINS = N_FFT // 2 + 1
CHUNK = HOP * (SEG - 1)
STEP = int((1.0 - OVERLAP) * CHUNK)

def _hann(n):
    return (0.5 - 0.5 * np.cos(2.0 * np.pi * np.arange(n) / n)).astype(np.float32)

_WIN = _hann(N_FFT)

def _stft(x):
    """x [ch, n] → [ch*2, dim_f, frames]（real/imag 交错）。"""
    ch, n = x.shape
    pad = N_FFT // 2
    xp = np.pad(x, ((0, 0), (pad, pad)), mode="reflect")
    nf = 1 + (xp.shape[1] - N_FFT) // HOP
    idx = np.arange(N_FFT)[None, :] + HOP * np.arange(nf)[:, None]
    frames = xp[:, idx] * _WIN[None, None, :]            # [ch, nf, nfft]
    spec = np.fft.rfft(frames, n=N_FFT, axis=-1)[:, :, :DIM_F]  # [ch, nf, dim_f]
    spec[:, :, :3] = 0.0
    real = spec.real.transpose(0, 2, 1).astype(np.float32)   # [ch, dim_f, nf]
    imag = spec.imag.transpose(0, 2, 1).astype(np.float32)
    return np.stack([real, imag], axis=1).reshape(ch * 2, DIM_F, nf)

def _istft(spec):
    """spec [ch*2, dim_f, frames] → [ch, n]；torch.istft(center=True) 等价。"""
    n_planes, f, nf = spec.shape
    ch = n_planes // 2
    s = spec.reshape(ch, 2, f, nf)
    complex_spec = s[:, 0] + 1j * s[:, 1]                 # [ch, f, nf]
    full = np.zeros((ch, N_BINS, nf), dtype=np.complex64)
    full[:, :f, :] = complex_spec
    frames = np.fft.irfft(full, n=N_FFT, axis=1).transpose(0, 2, 1)  # [ch, nf, nfft]
    frames = frames * _WIN[None, None, :]
    size = (nf - 1) * HOP + N_FFT
    y = np.zeros((ch, size), dtype=np.float32)
    env = np.zeros((size,), dtype=np.float32)
    for i in range(nf):
        a = i * HOP
        y[:, a:a + N_FFT] += frames[:, i]
        env[a:a + N_FFT] += _WIN ** 2
    trim = N_FFT // 2
    out = y[:, trim:trim + (nf - 1) * HOP] / np.maximum(env[trim:trim + (nf - 1) * HOP], 1e-8)
    return out.astype(np.float32)

_SESS_CACHE = {}

def _load_model(model_path, provider="cuda"):
    key = (os.path.abspath(model_path), provider)
    if key in _SESS_CACHE:
        return _SESS_CACHE[key]
    import onnxruntime as ort
    so = ort.SessionOptions()
    so.intra_op_num_threads = 4
    prov = [("CUDAExecutionProvider", {"arena_extend_strategy": "kSameAsRequested"}), "CPUExecutionProvider"] if provider == "cuda" else ["CPUExecutionProvider"]
    sess = ort.InferenceSession(model_path, so, providers=prov)
    iname = sess.get_inputs()[0].name
    _SESS_CACHE[key] = (sess, iname)
    return sess, iname

def isolate_vocals(wav, sr, model_path, provider="cuda"):
    """wav: 22050/44.1k mono float32 → 返回 22050 mono 人声。"""
    wav = np.asarray(wav, dtype=np.float32)
    if sr != SR:
        wav = soxr.resample(wav, sr, SR, quality="HQ").astype(np.float32)
    mono = wav
    mix = np.stack([mono, mono], axis=0).astype(np.float32)  # [2, n]
    peak = float(np.abs(mix).max())
    if peak < 1e-6:
        return np.zeros(0, dtype=np.float32)
    mix = mix * (0.9 / peak)
    gen_size = CHUNK - 2 * TRIM
    pad = gen_size + TRIM - (mix.shape[-1] % gen_size)
    mixture = np.concatenate([np.zeros((2, TRIM), np.float32), mix, np.zeros((2, pad), np.float32)], axis=1)
    result = np.zeros((1, 2, mixture.shape[-1]), np.float32)
    divider = np.zeros((1, 2, mixture.shape[-1]), np.float32)
    sess, iname = _load_model(model_path, provider)
    step = STEP
    for start in range(0, mixture.shape[-1], step):
        end = min(start + CHUNK, mixture.shape[-1])
        chunk = mixture[:, start:end]
        if end != start + CHUNK:
            chunk = np.concatenate([chunk, np.zeros((2, start + CHUNK - end), np.float32)], axis=1)
        win = np.hanning(CHUNK).astype(np.float32) if OVERLAP else None
        feed = _stft(chunk)[None]   # [1,4,dim_f,256]
        pred = sess.run(None, {iname: feed})[0][0]  # [4,dim_f,256]
        wave = _istft(pred)  # [2,CHUNK]
        w = win[:end - start] if win is not None else 1.0
        result[0, :, start:end] += wave[:, :end - start] * w
        divider[0, :, start:end] += w
    tar = result / np.maximum(divider, 1e-8)
    tar = tar[:, :, TRIM:-TRIM][:, :, :mixture.shape[-1] - 2 * TRIM]
    # trim leading zero pad and trailing pad; output length = original mix length
    out = tar[0, 0, TRIM:TRIM + (mix.shape[-1])] if False else tar[0, 0]
    # tar currently starts at original mix start (TRIM..-TRIM) and length = mixture len - 2*TRIM = mix len + pad
    out = out[:mix.shape[-1]]
    out = out * peak
    if sr != 22050:
        out = soxr.resample(out, SR, 22050, quality="HQ").astype(np.float32)
    else:
        out = soxr.resample(out, SR, 22050, quality="HQ").astype(np.float32)
    return np.clip(out, -1.0, 1.0).astype(np.float32)

def _read_app_config():
    """读麦克风美声的 数据/config.ini（模型装载器可能不在软件旁边，路径由主程序定位后写入）。"""
    here = os.path.dirname(os.path.abspath(__file__))
    root = os.path.dirname(here)
    cfg = {}
    for p in (os.path.join(root, "数据", "config.ini"), os.path.join(here, "..", "数据", "config.ini")):
        try:
            if not os.path.isfile(p):
                continue
            with open(p, "r", encoding="utf-8-sig", errors="ignore") as f:
                for line in f:
                    line = line.strip()
                    if not line or line.startswith("#") or "=" not in line:
                        continue
                    k, v = line.split("=", 1)
                    cfg[k.strip()] = v.strip()
            if cfg:
                break
        except Exception:
            pass
    return cfg


def default_model_dir():
    here = os.path.dirname(os.path.abspath(__file__))
    root = os.path.dirname(here)
    cfg = _read_app_config()
    cands = []
    if os.environ.get("UVR_MODEL_DIR"):
        cands.append(os.environ["UVR_MODEL_DIR"])
    if cfg.get("uvr_model_dir"):
        cands.append(cfg["uvr_model_dir"])
    ldr = cfg.get("loader_dir", "") or os.environ.get("LOADER_DIR", "")
    if ldr:
        cands += [os.path.join(ldr, "引擎", "vc", "models", "uvr"), os.path.join(ldr, "uvr")]
    md = cfg.get("meanvc2_model_dir", "")
    if md:
        # ...\引擎\vc\models\meanvc2-onnx\int8 -> ...\引擎\vc\models\uvr
        d = md
        for _ in range(4):
            d = os.path.dirname(d)
        cands.append(os.path.join(d, "uvr"))
    cands += [os.path.join(root, "模型装载器", "引擎", "vc", "models", "uvr"),
              os.path.normpath(os.path.join(root, "..", "模型装载器", "引擎", "vc", "models", "uvr")),
              os.path.normpath(os.path.join(root, "..", "..", "模型装载器", "引擎", "vc", "models", "uvr")),
              os.path.join(root, "引擎", "vc", "models", "uvr"),
              os.path.join(root, "uvr")]
    for c in cands:
        if c and os.path.isfile(os.path.join(c, "Kim_Vocal_2.onnx")):
            return c
    return ""

if __name__ == "__main__":
    import argparse, time
    ap = argparse.ArgumentParser()
    ap.add_argument("input"); ap.add_argument("output")
    ap.add_argument("--model", default="Kim_Vocal_2.onnx")
    ap.add_argument("--model-dir", default="")
    ap.add_argument("--cpu", action="store_true")
    a = ap.parse_args()
    md = a.model_dir or default_model_dir()
    wav, sr = sf.read(a.input, dtype="float32", always_2d=True)
    wav = wav.mean(1)
    t = time.time()
    y = isolate_vocals(wav, sr, os.path.join(md, a.model), "cpu" if a.cpu else "cuda")
    sf.write(a.output, y, 22050)
    print("isolated", round(len(y) / 22050, 2), "s in", round(time.time() - t, 1), "s")

