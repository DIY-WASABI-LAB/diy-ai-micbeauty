# -*- coding: utf-8 -*-
"""
音色提取器后端：从视频 / 音频文件中按说话人分离不同音色，各保存一份参考音色 wav。
- 输入：视频（mp4 / mkv / mov / avi / flv / wmv / ts / webm …）或音频（wav / mp3 / flac / m4a / aac / ogg / opus / wma / ape …）
- 解码：用便携环境自带的 ffmpeg 解成 22050Hz 单声道声波，不依赖系统解码器
- 分离：能量 VAD 断句 → 降噪 → CAM++ 声纹嵌入 → 中心化平均连接层次聚类 → 二阶段精并
        （同口径簇间平均余弦 + 基频门控 + 合并后内聚度下限）→ 自动识别说话人数（或按指定人数截断）
- 过滤（分不清就不计算）：浊音占比/自相关峰不达标的片段（噪声、音乐、多人叠说、混响过重）不参与聚类；
        内聚度过低或男女声混杂的混合簇整簇剔除；被剔除的时长与占比不计入任何统计
- 净化：可选 MDX-Net（Kim_Vocal_2）人声分离去背景音乐/伴奏 → 统一响度 -23dB；原始拼接另存 _raw
- 输出：每位说话人一份 22050Hz 单声道 16bit wav（可直接作为主程序的目标音色参考录音）

调用方式（由 音色提取器.exe 拉起）：
  python.exe -u extract_voice.py --job job.json
job.json: {"files": [...], "outdir": "...", "speakers": 0, "max_sec": 30, "max_minutes": 0}
standard output 每行一个 JSON 事件：
  {"type":"stage","text":...}
  {"type":"file_start","index":0,"total":1,"name":...}
  {"type":"progress","pct":0..100}
  {"type":"speaker","index":0,"file":...,"idx":1,"label":"说话人1","path":...,"speech":12.3,"share":0.52,"duration":30.0}
  {"type":"file_done","index":0,"ok":true,"message":...}
  {"type":"done","speakers":3,"elapsed":12.3}
  {"type":"error","message":...}
"""
import os
import sys
import re
import json
import time
import wave
import subprocess

import numpy as np

_HERE = os.path.dirname(os.path.abspath(__file__))
_ROOT = os.path.dirname(_HERE)
_ENGINE_DIR = os.path.join(_ROOT, "音色引擎")
if _ENGINE_DIR not in sys.path:
    sys.path.insert(0, _ENGINE_DIR)

SR = 22050
CONV_DIR = os.path.join(_ROOT, "引擎", "openvoice", "converter")

# 声纹模型（CAM++，3D-Speaker 中文通用）：真正的说话人识别模型，用来把不同音色的片段分开。
# 旧的 OpenVoice 音色嵌入不是声纹模型（所有嵌入共享一个公共方向，男女声质心余弦 0.43~0.50），
# 阈值法会把男女声聚进同一簇，所以改用声纹模型做聚类，OpenVoice 只在缺模型时兜底。
SPK_MODEL = os.path.join(_ROOT, "引擎", "speaker", "campplus_sv_zh-cn_16k.onnx")
SPK_SR = 16000

# 聚类：嵌入先做中心化（减去全体均值方向，消除公共偏移）再算余弦，平均连接阈值按中心化空间标定
CLUSTER_THR = 0.22
# 二阶段精并（同音合并）：必须与 cluster_embeddings 用同一把尺子——簇间“按说话时长加权的平均两两余弦”
# （= 两簇加权均值向量的点积）。此前用的是“归一化质心的余弦”，质心归一化会把内聚度低的松散簇的相似度
# 抬高（实测两簇平均相似只有 0.13，质心余弦却有 0.42），导致 0.30 的阈值把不同的人大量并成一簇。
# 同口径下：同一说话人拆成两半的跨簇平均相似度中位数约 0.32~0.36（p10 约 0.27），不同说话人簇间 p99 约 0.20，
# 所以精并阈值取 0.20（略低于粗聚 0.22，只追回边界上的同音），并附加基频相容 + 合并后内聚度仍达标两道闸门。
MERGE_SAME_THR = 0.20
# 基频门控：两簇基频中位数相差超过 25%（约 3.5 个半音）视为不同音域，不合并（防止男女声互并）
# 同一人情绪/语气带来的基频波动一般在 ±15% 内，放宽到 25% 以追回被拆开的同人簇
MERGE_F0_RATIO = 1.25
# 说话人最少说话时长（秒）：更短的簇只有音色/音域确实对得上才并回最接近的说话人，否则丢弃不硬塞
MIN_SPEAKER_SPEECH = 1.20
# 最终列为“说话人”的最少说话时长：碎片簇不当作说话人输出，占比按保留的说话人归一（加和=100%）
MIN_REPORT_SPEECH = 2.0

# ===== “分不清就不计算”过滤 =====
# 片段级：浊音帧占比 / 平均自相关峰低于门限的片段 = 噪声、音乐、多人叠着说、混响过重，
# 判为“无法分辨”，不参与聚类、不输出、不计入任何时长与占比统计。
SEG_MIN_VOICED = 0.50
SEG_MIN_PEAK = 0.45
# 簇级：簇内加权内聚度（段嵌入与簇质心的余弦，中心化空间）低于此值 → 一簇里混了不止一个音色，整簇剔除
MIN_CLUSTER_COHESION = 0.55
# 片段级：同一片段前后两半嵌入余弦低于此值 → 段内话轮交替/两人叠说，判为分不清，不参与聚类
SEG_HALF_COS = 0.35
# 簇内离群段：段嵌入与簇质心余弦低于此值 → 属于另一说话人的残留片段，从该簇剔除（不塞进别人的音色）
OUTLIER_COS = 0.28
# 簇级：低音域(<150Hz)与高音域(>200Hz)说话量各占 >=25% → 男女声混在一簇，整簇剔除
PITCH_LOW_HZ = 150.0
PITCH_HIGH_HZ = 200.0
GENDER_MIX_FRAC = 0.25


# ====================== 声纹模型：Kaldi 风格 80 维 fbank + CAM++ ONNX ======================
_SPK_MEL = None


def _spk_mel_banks():
    """Kaldi 风格三角 Mel 滤波器组（80 bins，20Hz~8000Hz，16k 采样）。"""
    global _SPK_MEL
    if _SPK_MEL is None:
        nfft = 512
        nb = 80
        ff = np.arange(nfft // 2 + 1) * SPK_SR / float(nfft)

        def mel(f):
            return 1127.0 * np.log(1.0 + f / 700.0)
        ml = mel(20.0)
        mh = mel(SPK_SR / 2.0)
        d = (mh - ml) / (nb + 1)
        mk = mel(np.maximum(ff, 1e-3))
        M = np.zeros((nb, nfft // 2 + 1), dtype=np.float32)
        for i in range(nb):
            left = ml + i * d
            cen = left + d
            right = cen + d
            M[i] = np.where((mk > left) & (mk <= cen), (mk - left) / (cen - left),
                            np.where((mk > cen) & (mk < right), (right - mk) / (right - cen), 0.0))
        _SPK_MEL = M
    return _SPK_MEL


def _spk_fbank(x16):
    """16k 单声道波形 -> [T,80] log-mel（不做 CMN：该 ONNX 模型吃原始 fbank 特征）。"""
    fl, hop, nfft = 400, 160, 512
    x = np.asarray(x16, dtype=np.float64) * 32768.0
    x = np.append(x[0], x[1:] - 0.97 * x[:-1])              # 预加重
    n = len(x)
    if n < fl:
        x = np.pad(x, (0, fl - n))
        n = fl
    nf = 1 + (n - fl) // hop
    idx = np.arange(fl)[None, :] + hop * np.arange(nf)[:, None]
    fr = x[idx]
    fr = fr - fr.mean(axis=1, keepdims=True)                 # 去直流
    fr = fr * np.power(0.5 - 0.5 * np.cos(2 * np.pi * np.arange(fl) / (fl - 1)), 0.85)  # povey 窗
    X = np.fft.rfft(fr, nfft, axis=1)
    P = (X.real ** 2 + X.imag ** 2).astype(np.float32)
    e = np.log(np.maximum(P @ _spk_mel_banks().T, 1e-10))
    return e.astype(np.float32)


def _resample_fft(x, sr_from, sr_to):
    """带限重采样（FFT 截断/补零），避免线性插值混叠污染声纹特征。"""
    x = np.asarray(x, dtype=np.float32)
    if sr_from == sr_to or len(x) == 0:
        return x
    n_in = len(x)
    n_out = max(1, int(round(n_in * sr_to / float(sr_from))))
    X = np.fft.rfft(x)
    m = min(len(X), n_out // 2 + 1)
    Y = np.zeros(n_out // 2 + 1, dtype=complex)
    Y[:m] = X[:m]
    y = np.fft.irfft(Y, n_out) * (n_out / float(n_in))
    return y.astype(np.float32)


class _SpeakerEncoder:
    """CAM++ 声纹嵌入（onnxruntime CPU 推理），返回单位向量。"""

    def __init__(self, model_path):
        if not os.path.exists(model_path):
            raise FileNotFoundError(model_path)
        import onnxruntime as ort
        so = ort.SessionOptions()
        so.intra_op_num_threads = 2
        so.inter_op_num_threads = 1
        self.sess = ort.InferenceSession(model_path, so, providers=["CPUExecutionProvider"])
        self.iname = self.sess.get_inputs()[0].name

    def emb(self, x16):
        f = _spk_fbank(x16)[None, :, :]
        v = self.sess.run(None, {self.iname: f})[0][0].astype(np.float64)
        nrm = float(np.linalg.norm(v))
        return v / nrm if nrm > 1e-9 else v

    def emb_seg22050(self, seg_22050):
        """输入 22050Hz 片段，内部带限重采样到 16k 后提声纹。"""
        return self.emb(_resample_fft(seg_22050, SR, SPK_SR))


def emit(obj):
    try:
        sys.stdout.write(json.dumps(obj, ensure_ascii=False) + "\n")
        sys.stdout.flush()
    except Exception:
        pass


def _ffmpeg_exe():
    import imageio_ffmpeg
    return imageio_ffmpeg.get_ffmpeg_exe()


_DUR_RE = re.compile(r"Duration:\s*(\d+):(\d+):(\d+(?:\.\d+)?)")


def probe_media(path):
    """返回 (是否含音轨, 时长秒)。用 ffmpeg -i 的 stderr 信息探测。"""
    exe = _ffmpeg_exe()
    try:
        p = subprocess.run([exe, "-hide_banner", "-i", path], capture_output=True,
                           creationflags=subprocess.CREATE_NO_WINDOW)
        text = p.stderr.decode("utf-8", "ignore")
    except Exception as ex:
        return False, 0.0, str(ex)
    has_audio = "Audio:" in text
    dur = 0.0
    m = _DUR_RE.search(text)
    if m:
        dur = int(m.group(1)) * 3600 + int(m.group(2)) * 60 + float(m.group(3))
    return has_audio, dur, text


def decode_audio_stream(path, max_seconds=0.0, duration=0.0, on_progress=None):
    """用内置 ffmpeg 解码为 22050Hz 单声道 float32 数组（视频只取音轨）。"""
    exe = _ffmpeg_exe()
    limit = int(max_seconds * SR) if max_seconds and max_seconds > 0 else 0
    cmd = [exe, "-hide_banner", "-loglevel", "error", "-nostdin",
           "-i", path, "-vn", "-sn", "-dn",
           "-ac", "1", "-ar", str(SR), "-f", "s16le", "-acodec", "pcm_s16le", "pipe:1"]
    proc = subprocess.Popen(cmd, stdout=subprocess.PIPE, stderr=subprocess.PIPE,
                            creationflags=subprocess.CREATE_NO_WINDOW)
    chunks = []
    total = 0
    carry = b""
    last_emit = 0.0
    try:
        while True:
            buf = proc.stdout.read(1 << 20)
            if not buf:
                break
            if carry:
                buf = carry + buf
                carry = b""
            if len(buf) % 2:
                carry = buf[-1:]
                buf = buf[:-1]
            if not buf:
                continue
            a = np.frombuffer(buf, dtype="<i2").astype(np.float32) / 32768.0
            chunks.append(a)
            total += len(a)
            if on_progress is not None:
                now = time.time()
                if now - last_emit >= 0.15:
                    last_emit = now
                    if limit > 0:
                        frac = total / float(limit)
                    elif duration > 0:
                        frac = (total / float(SR)) / duration
                    else:
                        frac = 0.0
                    if frac > 1.0:
                        frac = 1.0
                    on_progress(frac)
            if limit > 0 and total >= limit:
                try:
                    proc.kill()
                except Exception:
                    pass
                break
    finally:
        try:
            proc.wait(timeout=5)
        except Exception:
            try:
                proc.kill()
            except Exception:
                pass
    if on_progress is not None:
        on_progress(1.0)
    wav = np.concatenate(chunks) if chunks else np.zeros(0, dtype=np.float32)
    if limit > 0 and len(wav) > limit:
        wav = wav[:limit]
    return wav


def save_wav(path, wav):
    """单声道 22050Hz 16bit wav 落盘，返回时长秒。"""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    pcm = (np.clip(np.asarray(wav, dtype=np.float32), -1.0, 1.0) * 32767.0).astype("<i2")
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    return float(len(pcm)) / SR


def _normalize_ref(wav, target_db=-23.0, peak_limit=0.95):
    """参考音色统一响度：目标 -23dBFS，峰值不超过 0.95，避免有的目标 -17dB、有的 -30dB。"""
    wav = np.asarray(wav, dtype=np.float32)
    if len(wav) == 0:
        return wav
    rms = float(np.sqrt(np.mean(wav * wav)))
    if rms > 1e-6:
        wav = wav * (10.0 ** (target_db / 20.0) / rms)
    pk = float(np.abs(wav).max())
    if pk > peak_limit:
        wav = np.tanh(wav / pk * 1.1) / np.tanh(1.1) * peak_limit
    return wav.astype(np.float32)


def _denoise(wav, sr=SR, frame_ms=0.02, hop_ms=0.01):
    """轻量 numpy 频谱门限降噪：去直流/低频隆隆声，按安静帧估计噪声谱，软压贴近噪声底的频段。
    只压环境杂音与底噪，保留人声的语气和起伏；不做语音识别，不改变音色走向。
    注意：本函数只作用于已经切出来的人声片段，VAD 切分仍在原始波形上完成，避免误吞人声。"""
    wav = np.asarray(wav, dtype=np.float32)
    n = len(wav)
    if n < int(sr * 0.4):
        return wav
    wav = wav - float(np.mean(wav))
    fl = int(frame_ms * sr)
    hop = int(hop_ms * sr)
    if fl < 16:
        fl = 16

    # 前后补 hop 防止边缘帧越界
    pad = hop
    wp = np.zeros(n + 2 * pad, dtype=np.float32)
    wp[pad:pad + n] = wav
    N = len(wp)
    nfr = 1 + (N - fl) // hop
    if nfr <= 0:
        return wav
    win = np.hanning(fl).astype(np.float32)
    frames = np.stack([wp[i * hop:i * hop + fl] * win for i in range(nfr)])
    F = np.fft.rfft(frames, axis=1)
    M = np.abs(F)
    P = np.angle(F)

    # 用最安静 25% 的帧估计每 bins 的噪声底
    order = np.argsort(M.mean(axis=1))
    quiet = order[:max(1, nfr // 4)]
    noise = np.median(M[quiet], axis=0)
    noise = np.maximum(noise, 1e-4)

    # 软门限：明显高于噪声底的频段保留；贴近底噪的频段压到残余地板（0.25），避免咬字发闷
    over = 1.25
    soft = np.clip((M - over * noise) / (over * noise + 1e-6), 0.0, 1.0)
    mask = 0.25 + 0.75 * soft
    M2 = M * mask
    F2 = M2 * np.exp(1j * P)
    frames2 = np.fft.irfft(F2, fl, axis=1)

    # iSTFT 后再乘一次分析窗，重叠相加后按窗能量归一，再裁掉补的边
    out = np.zeros(N, dtype=np.float32)
    norm = np.zeros(N, dtype=np.float32)
    for i in range(nfr):
        a = i * hop
        out[a:a + fl] += frames2[i] * win
        norm[a:a + fl] += win * win
    norm = np.maximum(norm, 1e-6)
    out = out / norm
    out = out[pad:pad + n]

    # 片段首尾低于 2% 峰值的静音直接置零，防止残留底噪蔓延进间隙
    pk = float(np.abs(out).max())
    if pk > 1e-6:
        gate = 0.02 * pk
        voice = np.abs(out) > gate
        idx = np.flatnonzero(voice)
        if len(idx) > 0:
            out[:idx[0]] = 0.0
            out[idx[-1] + 1:] = 0.0
    return out.astype(np.float32)


def cluster_embeddings(embs, durations, want_k=0, thr=CLUSTER_THR):
    """时长加权、余弦相似度的平均连接(UPGMA)层次聚类，返回自然说话人簇标签。

    嵌入先中心化（减去全体均值方向）再归一：声纹嵌入都带一个共同偏置方向
    （原始余弦全员 0.6 上下），不去掉就会被阈值法把不同人并成一簇。
    向量化实现，替换原来纯 Python 三层循环（1600 段时慢到不可用）。
    返回各片段簇标签，0 为说话总时长最大的簇。
    """
    X = np.asarray(embs, dtype=np.float64)
    k = len(X)
    if k == 0:
        return []
    if k == 1:
        return [0]
    X = X - X.mean(axis=0)
    nrm = np.linalg.norm(X, axis=1, keepdims=True)
    X = X / np.maximum(nrm, 1e-12)
    S = X @ X.T
    w = np.asarray(durations, dtype=np.float64)

    # 加权相似度和矩阵 N[i,j] = sum_{a in Ci, b in Cj} w_a w_b s_ab；簇间相似度 = N / (Wi*Wj)
    N = S * np.outer(w, w)
    W = w.copy()
    alive = np.ones(k, dtype=bool)
    members = [[i] for i in range(k)]
    cnt = k
    while cnt > 1:
        a_idx = np.flatnonzero(alive)
        sub = N[np.ix_(a_idx, a_idx)] / np.maximum(np.outer(W[a_idx], W[a_idx]), 1e-12)
        np.fill_diagonal(sub, -2.0)
        pos = int(np.argmax(sub))
        i, j = divmod(pos, len(a_idx))
        if sub[i, j] < thr:
            break
        a, b = a_idx[i], a_idx[j]
        N[a, :] += N[b, :]
        N[:, a] = N[a, :]
        N[a, a] = 0.0
        W[a] += W[b]
        members[a].extend(members[b])
        members[b] = []
        alive[b] = False
        cnt -= 1

    roots = sorted(np.flatnonzero(alive), key=lambda r: -W[r])
    labels = [0] * k
    for lab, r in enumerate(roots):
        for m in members[r]:
            labels[m] = lab
    return labels


def _pitch_info(seg, sr=SR, fmin=65.0, fmax=450.0):
    """返回 (基频中位数Hz, 浊音帧占比, 平均自相关峰)。
    浊音帧占比/自相关峰用来判断片段是否“清晰可辨”（单人清亮浊音高；噪声/音乐/多人叠说/混响重低）。"""
    x = np.asarray(seg, dtype=np.float32)
    fl = int(0.040 * sr)
    hop = int(0.020 * sr)
    if len(x) < fl + 2:
        return 0.0, 0.0, 0.0
    n = len(x)
    nfr = 1 + (n - fl) // hop
    idx = np.arange(fl)[None, :] + hop * np.arange(nfr)[:, None]
    fr = x[idx].astype(np.float64)
    fr = fr - fr.mean(axis=1, keepdims=True)
    rms = np.sqrt((fr * fr).mean(axis=1))
    keep = rms > 0.008
    if not keep.any():
        return 0.0, 0.0, 0.0
    fr = fr[keep]
    fr = fr * np.hanning(fl)[None, :]
    nfft = 2048
    F = np.fft.rfft(fr, nfft, axis=1)
    ac = np.fft.irfft(F * np.conj(F), nfft, axis=1)[:, :fl]
    ac0 = np.maximum(ac[:, 0], 1e-12)
    lo = int(sr / fmax)
    hi = min(int(sr / fmin), fl - 2)
    seg_ac = ac[:, lo:hi + 1] / ac0[:, None]
    best = np.argmax(seg_ac, axis=1)
    peak = seg_ac[np.arange(len(best)), best]
    voiced = peak > 0.45
    v_ratio = float(voiced.mean())
    m_peak = float(peak.mean())
    if not voiced.any():
        return 0.0, v_ratio, m_peak
    lags = (best[voiced] + lo).astype(np.float64)
    f0 = sr / lags
    return float(np.median(f0)), v_ratio, m_peak


def _pitch_of(seg, sr=SR, fmin=65.0, fmax=450.0):
    """只要基频中位数的旧接口（内部走 _pitch_info）。"""
    return _pitch_info(seg, sr, fmin, fmax)[0]


def _voice_cluster_stats(X, w, f0, labels):
    """按簇统计：总时长 W、按时长加权的均值向量 m（单位向量加权平均，未归一）、
    内聚度 coh=||m||、基频中位数 fmed。X 为中心化并单位归一后的嵌入。
    簇间平均两两余弦 = m_a · m_b（W 加权后正好是全部跨簇片段对余弦的加权平均）。"""
    out = {}
    lab = np.asarray(labels)
    for l in sorted(set(lab.tolist())):
        if l < 0:
            continue
        msk = lab == l
        ww = w[msk]
        W = float(ww.sum())
        mv = (X[msk] * ww[:, None]).sum(axis=0) / max(1e-9, W)
        ff = f0[msk]
        ff = ff[ff > 0]
        out[l] = {"W": W, "m": mv, "coh": float(np.linalg.norm(mv)),
                  "fmed": float(np.median(ff)) if len(ff) >= 3 else None}
    return out


def _merge_same_voice(embs, durations, f0s, labels, thr2=MERGE_SAME_THR, f0_ratio=MERGE_F0_RATIO):
    """二阶段精并：细簇之间同时满足三条才判为同一人的不同片段/录音条件并合并——
    1) 簇间平均两两余弦 > thr2（与 cluster_embeddings 同一口径，不会像质心余弦那样高估松散簇）；
    2) 基频中位数相差 < 16%（防止音色相近但男女不同的人并成一簇）；
    3) 合并后簇内聚度仍 >= MIN_CLUSTER_COHESION（合并后仍是“分得清的单人簇”，不会并出混合簇再被整簇剔除）。"""
    X = np.asarray(embs, dtype=np.float64)
    if len(X) == 0:
        return labels
    X = X - X.mean(axis=0)
    X = X / np.maximum(np.linalg.norm(X, axis=1, keepdims=True), 1e-12)
    w = np.asarray(durations, dtype=np.float64)
    f0 = np.asarray(f0s, dtype=np.float64)
    labels = np.asarray(labels).copy()
    cs = _voice_cluster_stats(X, w, f0, labels)
    if len(cs) <= 1:
        return labels.tolist()
    active = set(cs)
    while len(active) > 1:
        al = sorted(active)
        best_s, ba, bb = thr2, None, None
        for i in range(len(al)):
            ca = cs[al[i]]
            for j in range(i + 1, len(al)):
                a, b = al[i], al[j]
                cb = cs[b]
                s = float(ca["m"] @ cb["m"])
                if s <= best_s:
                    continue
                fa, fb = ca["fmed"], cb["fmed"]
                if fa and fb and max(fa, fb) / min(fa, fb) > f0_ratio:
                    continue
                Wm = ca["W"] + cb["W"]
                mm = (ca["m"] * ca["W"] + cb["m"] * cb["W"]) / Wm
                if float(np.linalg.norm(mm)) < MIN_CLUSTER_COHESION:
                    continue
                best_s, ba, bb = s, a, b
        if ba is None:
            break
        ca, cb = cs[ba], cs[bb]
        Wm = ca["W"] + cb["W"]
        mm = (ca["m"] * ca["W"] + cb["m"] * cb["W"]) / Wm
        fa, fb = ca["fmed"], cb["fmed"]
        if fa and fb:
            nf = (fa * ca["W"] + fb * cb["W"]) / Wm
        else:
            nf = fa or fb
        cs[ba] = {"W": Wm, "m": mm, "coh": float(np.linalg.norm(mm)), "fmed": nf}
        labels[labels == bb] = ba
        active.discard(bb)
    # 重新按总时长排序编号
    totals = {}
    for lab, d in zip(labels.tolist(), w):
        totals[lab] = totals.get(lab, 0.0) + float(d)
    order = sorted(totals, key=lambda x: -totals[x])
    remap = {lab: i for i, lab in enumerate(order)}
    return [remap[l] for l in labels.tolist()]


def _cluster_quality(embs, durations, f0s, labels):
    """逐簇评估“是否分得清”：返回 {簇标签: (内聚度, 低音域占比, 高音域占比)}。
    内聚度 = 各段嵌入（中心化归一）与簇质心的余弦，按说话时长加权平均。
    内聚度低说明一簇里混了不止一个音色；低/高音域各占一大块说明男女声混在一簇。"""
    X = np.asarray(embs, dtype=np.float64)
    out = {}
    if len(X) == 0:
        return out
    X = X - X.mean(axis=0)
    X = X / np.maximum(np.linalg.norm(X, axis=1, keepdims=True), 1e-12)
    w = np.asarray(durations, dtype=np.float64)
    f0 = np.asarray(f0s, dtype=np.float64)
    lab_arr = np.asarray(labels)
    for l in sorted(set(lab_arr.tolist())):
        m = lab_arr == l
        wm = w[m]
        Xm = X[m]
        tot = max(1e-9, float(wm.sum()))
        c = (Xm * wm[:, None]).sum(axis=0)
        c = c / max(1e-12, float(np.linalg.norm(c)))
        coh = float(((Xm @ c) * wm).sum() / tot)
        fm = f0[m]
        lo = float(wm[fm < PITCH_LOW_HZ].sum() / tot)
        hi = float(wm[fm > PITCH_HIGH_HZ].sum() / tot)
        out[l] = (coh, lo, hi)
    return out


def _truncate_top_k(labels, durations, k):
    """自然簇数超过指定人数时，按时长只保留前 k 个说话人，其余片段标记 -1 丢弃。

    不把被丢弃的不同说话人并入保留簇，保证每份参考音色都是单人。
    """
    if not k or k <= 0:
        return labels
    totals = {}
    for lab, d in zip(labels, durations):
        if lab < 0:
            continue
        totals[lab] = totals.get(lab, 0.0) + d
    if len(totals) <= k:
        return labels
    keep = set(sorted(totals, key=lambda x: -totals[x])[:k])
    return [lab if lab in keep else -1 for lab in labels]


def _merge_tiny_clusters(embs, durations, f0s, labels, min_speech, thr2=MERGE_SAME_THR, f0_ratio=MERGE_F0_RATIO):
    """说话时长过短（< min_speech）的小簇：只有与某个大簇同口径相似度 > thr2、基频相容、
    合并后内聚度仍 >= MIN_CLUSTER_COHESION 时才并入该大簇；否则不硬塞给任何人，丢弃（标 -1）。
    以前不管像不像都塞给最近的大簇，会把不同人的零星话语混进别人的参考音色里。"""
    labels = np.asarray(labels).copy()
    X = np.asarray(embs, dtype=np.float64)
    if len(X) == 0:
        return labels.tolist()
    X = X - X.mean(axis=0)
    X = X / np.maximum(np.linalg.norm(X, axis=1, keepdims=True), 1e-12)
    w = np.asarray(durations, dtype=np.float64)
    f0 = np.asarray(f0s, dtype=np.float64)
    cs = _voice_cluster_stats(X, w, f0, labels)
    if len(cs) <= 1:
        return labels.tolist()
    big = [l for l in cs if cs[l]["W"] >= min_speech]
    if not big:
        # 全都很短：只保留最长的那一簇
        big = [max(cs, key=lambda x: cs[x]["W"])]
    out = labels.tolist()
    for l in sorted(cs):
        if l in big:
            continue
        c = cs[l]
        best_s, bl = thr2, None
        for b in big:
            cb = cs[b]
            s = float(c["m"] @ cb["m"])
            if s <= best_s:
                continue
            fa, fb = c["fmed"], cb["fmed"]
            if fa and fb and max(fa, fb) / min(fa, fb) > f0_ratio:
                continue
            Wm = c["W"] + cb["W"]
            mm = (c["m"] * c["W"] + cb["m"] * cb["W"]) / Wm
            if float(np.linalg.norm(mm)) < MIN_CLUSTER_COHESION:
                continue
            best_s, bl = s, b
        target = bl if bl is not None else -1
        out = [target if x == l else x for x in out]
    # 重新按总时长排序编号（-1 保持为丢弃）
    totals = {}
    for lab, d in zip(out, w):
        if lab < 0:
            continue
        totals[lab] = totals.get(lab, 0.0) + float(d)
    order = sorted(totals, key=lambda x: -totals[x])
    remap = {lab: i for i, lab in enumerate(order)}
    return [remap.get(l, -1) for l in out]


def _reject_outliers(embs, durations, labels, outlier_cos=OUTLIER_COS):
    """簇内离群段剔除：与簇质心相似度低于 outlier_cos 的段视为另一说话人的残留，
    标 -1 不进入任何人的参考音色；避免把别人的零星话语混进本簇。"""
    labels = np.asarray(labels).copy()
    X = np.asarray(embs, dtype=np.float64)
    if len(X) == 0:
        return labels.tolist()
    X = X - X.mean(axis=0)
    X = X / np.maximum(np.linalg.norm(X, axis=1, keepdims=True), 1e-12)
    w = np.asarray(durations, dtype=np.float64)
    for l in sorted(set(labels.tolist())):
        if l < 0:
            continue
        m = labels == l
        wm = w[m]
        if wm.sum() < 1e-9:
            continue
        c = (X[m] * wm[:, None]).sum(axis=0)
        c = c / max(1e-12, float(np.linalg.norm(c)))
        cos = X[m] @ c
        idx = np.flatnonzero(m)
        for i, drop in zip(idx, cos < outlier_cos):
            if drop:
                labels[i] = -1
    return labels.tolist()


def _safe_name(name):
    bad = '\\/:*?"<>|'
    s = "".join(("_" if ch in bad else ch) for ch in name).strip().strip(".")
    if not s:
        s = "音色"
    return s[:60]


def _unique_path(outdir, base, ext=".wav"):
    p = os.path.join(outdir, base + ext)
    if not os.path.exists(p):
        return p
    i = 2
    while True:
        p = os.path.join(outdir, "%s_%d%s" % (base, i, ext))
        if not os.path.exists(p):
            return p
        i += 1


def analyze_file(path, vad_fn, embed_fn, max_minutes,
                 base_pct=0.0, span_pct=100.0, on_progress=None):
    """解码 → 降噪 → 切分 → 取音色嵌入，返回该文件的语料条目（含降噪后波形与片段）。
    不在这里聚类，交给 main 做跨文件全局说话人归并。"""
    name = os.path.basename(path)

    def prog(frac):
        if on_progress is not None:
            pct = base_pct + span_pct * max(0.0, min(1.0, frac))
            on_progress(pct)

    has_audio, duration, _ = probe_media(path)
    if not has_audio:
        raise RuntimeError("没有找到音轨（不是音频文件，或视频不含声音）")
    max_seconds = float(max_minutes) * 60.0 if max_minutes and max_minutes > 0 else 0.0

    emit({"type": "stage", "text": "正在解码：" + name + ("（%.0f 秒）" % duration if duration > 0 else "")})
    raw = decode_audio_stream(path, max_seconds, duration, lambda f: prog(f * 0.30))
    if len(raw) < int(0.40 * SR):
        raise RuntimeError("音轨太短（不足 0.4 秒），无法提取音色")
    peak = float(np.abs(raw).max())
    if peak < 0.003:
        raise RuntimeError("音量太小（峰值 %.4f），几乎没有声音" % peak)

    emit({"type": "stage", "text": "正在切分语音片段：" + name})
    # VAD 切分基于原始波形（已验证基线），降噪只作用于保留下来的人声片段，避免误吞人声
    segs = vad_fn(raw)
    if not segs:
        segs = [(0, len(raw))]
    # 片段太多（超长视频）时均匀抽样分析，覆盖整段内容
    MAX_SEGS = 1600
    if len(segs) > MAX_SEGS:
        step = len(segs) / float(MAX_SEGS)
        segs = [segs[int(i * step)] for i in range(MAX_SEGS)]

    emit({"type": "stage", "text": "正在分析音色（%d 个语音片段）：%s" % (len(segs), name)})
    recs = []
    n = len(segs)
    for i, (s, e) in enumerate(segs):
        try:
            seg_raw = np.asarray(raw[s:e], dtype=np.float32)
            seg_den = _denoise(seg_raw, SR)
            v = embed_fn(seg_den)
            if float(np.linalg.norm(v)) > 1e-6:
                f0, v_ratio, m_peak = _pitch_info(seg_den)
                # 半段一致性：太短的段无法分半，跳过本项闸门；长段前后两半音色差太大说明段内话轮交替/两人叠说
                half_cos = 1.0
                if len(seg_raw) >= int(0.6 * SR):
                    h = len(seg_raw) // 2
                    v1 = embed_fn(_denoise(seg_raw[:h], SR))
                    v2 = embed_fn(_denoise(seg_raw[h:], SR))
                    half_cos = float(v1 @ v2)
                clear = (v_ratio >= SEG_MIN_VOICED and m_peak >= SEG_MIN_PEAK
                         and half_cos >= SEG_HALF_COS)
                recs.append({"seg": (s, e), "seg_den": seg_den, "emb": v,
                             "f0": f0, "voiced": v_ratio, "peak": m_peak,
                             "half_cos": half_cos, "clear": clear,
                             "dur": (e - s) / float(SR)})
        except Exception:
            pass
        if i % 8 == 0 or i == n - 1:
            prog(0.30 + 0.55 * ((i + 1) / float(n)))
    return {"file": path, "name": name, "wav": raw, "recs": recs}


def _assemble_global(items, corpus, max_sec):
    """把同一全局说话人在各文件里的片段按时间顺序拼成一份参考音色（峰值归一、片段淡入淡出）。
    items: [(corpus_index, rec), 返回 (wav, 保留时长, 说话总时长)。"""
    fade = int(0.010 * SR)
    gap = np.zeros(int(0.12 * SR), dtype=np.float32)
    pieces = []
    used = 0.0
    speech = 0.0
    for ci, r in items:
        if "seg_den" in r:
            seg = np.asarray(r["seg_den"], dtype=np.float32).copy()
        else:
            wav = corpus[ci]["wav"]
            s, e = r["seg"]
            seg = np.asarray(wav[s:e], dtype=np.float32).copy()
        speech += r["dur"]
        if max_sec and max_sec > 0:
            remain = int(max_sec * SR) - int(used * SR)
            if remain <= 0:
                break
            if len(seg) > remain:
                seg = seg[:remain]
        if len(seg) > 2 * fade:
            seg[:fade] *= np.linspace(0.0, 1.0, fade, dtype=np.float32)
            seg[-fade:] *= np.linspace(1.0, 0.0, fade, dtype=np.float32)
        pieces.append(seg)
        pieces.append(gap)
        used += float(len(seg)) / SR
        if max_sec and used >= max_sec:
            break
    one = np.concatenate(pieces[:-1]) if pieces else np.zeros(0, dtype=np.float32)
    if len(one) == 0:
        return one, 0.0, speech
    pk = float(np.abs(one).max())
    if pk > 1e-6:
        one = np.clip(one * (0.85 / pk), -1.0, 1.0)
    return one, used, speech


def main():
    try:
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    except Exception:
        pass
    job_path = None
    argv = sys.argv[1:]
    for i, a in enumerate(argv):
        if a == "--job" and i + 1 < len(argv):
            job_path = argv[i + 1]
    if not job_path or not os.path.exists(job_path):
        emit({"type": "error", "message": "缺少任务文件（--job）"})
        return 2
    with open(job_path, "r", encoding="utf-8") as f:
        job = json.load(f)
    files = [p for p in job.get("files", []) if p]
    outdir = job.get("outdir") or os.path.join(_ROOT, "数据", "音色提取")
    want_k = int(job.get("speakers", 0) or 0)
    max_sec = float(job.get("max_sec", 30) or 30)
    max_minutes = float(job.get("max_minutes", 0) or 0)
    if not files:
        emit({"type": "error", "message": "没有待处理的文件"})
        return 2

    t0 = time.time()
    embed_fn = None
    vad_fn = None
    try:
        emit({"type": "stage", "text": "正在加载声纹分析模型…"})
        import vc_server as VS
        vad_fn = VS._vad_segments
        try:
            enc = _SpeakerEncoder(SPK_MODEL)
            embed_fn = enc.emb_seg22050
            emit({"type": "stage", "text": "声纹模型：CAM++（3D-Speaker）"})
        except Exception:
            # 兜底：没有声纹模型时退回 OpenVoice 音色嵌入（区分度较弱）
            from vc_engine import VcEngine
            engine = VcEngine(CONV_DIR)
            embed_fn = lambda seg: VS._seg_embedding(engine, seg)
    except Exception as ex:
        emit({"type": "error", "message": "模型加载失败：" + str(ex)})
        return 3

    corpus = []
    report = []
    nfiles = len(files)
    for fi, path in enumerate(files):
        name = os.path.basename(path)
        emit({"type": "file_start", "index": fi, "total": nfiles, "name": name})
        base_pct = 100.0 * fi / nfiles
        span = 100.0 / nfiles

        def on_prog(pct, _fi=fi):
            emit({"type": "progress", "pct": round(pct, 1), "index": _fi, "total": nfiles})

        try:
            if not os.path.exists(path):
                raise RuntimeError("文件不存在")
            entry = analyze_file(path, vad_fn, embed_fn,
                                 max_minutes, base_pct, span, on_prog)
            corpus.append(entry)
            emit({"type": "file_done", "index": fi, "ok": True,
                  "message": "分析完成：%d 个有效片段" % len(entry["recs"])})
        except Exception as ex:
            emit({"type": "file_done", "index": fi, "ok": False, "message": str(ex)})
            report.append("%s | 失败：%s" % (name, str(ex)))

    # 跨文件全局说话人归并：同一音色在不同文件里的片段合并到一份 wav
    all_recs = [(ci, r) for ci, ent in enumerate(corpus) for r in ent["recs"]]
    if not all_recs:
        emit({"type": "error", "message": "没有检测到有效人声"})
        return 4
    total_all = float(sum(r["dur"] for _, r in all_recs))
    # 片段级过滤：噪声/音乐/多人叠说/混响重 → 浊音占比或自相关峰不达标 → 判为“无法分辨”，不参与也不计入
    clear_recs = [(ci, r) for ci, r in all_recs if r.get("clear", True)]
    unclear_seg_dur = total_all - float(sum(r["dur"] for _, r in clear_recs))
    if not clear_recs:
        emit({"type": "error", "message": "没有清晰可辨的单人语音片段（全是噪声、音乐或多人叠说），无法提取"})
        return 4
    all_recs = clear_recs
    embs = np.stack([r["emb"] for _, r in all_recs])
    durs = [r["dur"] for _, r in all_recs]
    f0s = [r.get("f0", 0.0) for _, r in all_recs]
    emit({"type": "stage", "text": "正在全局归并相同音色（跨文件同人合并）…"})
    labels = cluster_embeddings(embs, durs, want_k)
    labels = _merge_same_voice(embs, durs, f0s, labels)
    labels = _merge_tiny_clusters(embs, durs, f0s, labels, MIN_SPEAKER_SPEECH)
    # 簇内离群段剔除：别人音色的零星残留不混进本簇参考音色
    labels = _reject_outliers(embs, durs, labels)
    # 簇级过滤：一簇里内聚度过低（混了不止一个音色）或男女声混杂 → 分不清，整簇剔除不计
    qual = _cluster_quality(embs, durs, f0s, labels)
    bad = set()
    for l, (coh, lo_f, hi_f) in qual.items():
        # l < 0：_merge_tiny_clusters 因音色/音域对不上而丢弃的短簇，同样计入“已剔除”
        if l < 0 or coh < MIN_CLUSTER_COHESION or (lo_f >= GENDER_MIX_FRAC and hi_f >= GENDER_MIX_FRAC):
            bad.add(l)
    unclear_cluster_dur = float(sum(d for d, l in zip(durs, labels) if l in bad))
    if bad:
        labels = [(-1 if l in bad else l) for l in labels]

    # 指定人数：自然簇数超上限时按时长截断保留前 N 人，其余丢弃（不混合不同音色）
    if want_k and want_k > 0:
        labels = _truncate_top_k(labels, durs, int(want_k))

    groups = {}
    for (ci, r), lab in zip(all_recs, labels):
        if lab < 0:
            continue
        groups.setdefault(lab, []).append((ci, r))
    if not groups:
        emit({"type": "error", "message": "没有可分辨的单人语音片段（片段太短或过于混杂），无法提取"})
        return 4
    # 碎片簇不当作说话人：低于 MIN_REPORT_SPEECH 的簇整簇丢弃，占比按保留的说话人归一
    speech_by_lab = {l: float(sum(x[1]["dur"] for x in g)) for l, g in groups.items()}
    keep_labs = [l for l, s in speech_by_lab.items() if s >= MIN_REPORT_SPEECH]
    if not keep_labs:
        keep_labs = [max(speech_by_lab, key=lambda l: speech_by_lab[l])]
    frag_dur = float(sum(s for l, s in speech_by_lab.items() if l not in keep_labs))
    skipped_total = unclear_seg_dur + unclear_cluster_dur + frag_dur
    if skipped_total > 0.0:
        emit({"type": "stage", "text": "已剔除无法分辨或过短的片段：%.1f 秒（占 %.0f%%），只统计可分辨的单人语音" % (
            skipped_total, 100.0 * skipped_total / max(1e-9, total_all))})
    keep_labs = sorted(keep_labs, key=lambda l: -speech_by_lab[l])
    total_speech = float(sum(speech_by_lab[l] for l in keep_labs))
    labs = keep_labs
    multi_file = len(corpus) > 1
    os.makedirs(outdir, exist_ok=True)
    out = []
    for k, lab in enumerate(labs):
        items = sorted(groups[lab], key=lambda x: (corpus[x[0]]["file"], x[1]["seg"][0]))
        one, kept, _capped = _assemble_global(items, corpus, max_sec)
        if len(one) < int(0.3 * SR):
            continue
        speech = speech_by_lab[lab]          # 该说话人的实际说话总时长（不因 wav 截断而变小）
        if multi_file:
            fname = "合并音色_说话人%d.wav" % (len(out) + 1)
        else:
            first = corpus[items[0][0]]["name"]
            base = _safe_name(os.path.splitext(first)[0])
            fname = ("%s_说话人%d.wav" % (base, len(out) + 1)) if len(labs) > 1 else ("%s_音色.wav" % base)
        clean_on = bool(job.get("clean", True))
        clean_ok = False
        clean_wav = None
        if clean_on and kept >= 3.0:
            try:
                import vocal_isolate
                md = vocal_isolate.default_model_dir()
                if md:
                    emit({"type": "stage", "text": "正在净化人声（去背景音乐）：%s" % ("说话人%d" % (len(out) + 1))})
                    voc = vocal_isolate.isolate_vocals(one, SR, os.path.join(md, "Kim_Vocal_2.onnx"), "cuda")
                    if len(voc) >= int(1.0 * SR):
                        clean_wav = _normalize_ref(voc)
                        clean_ok = True
            except Exception as ex:
                emit({"type": "stage", "text": "人声净化跳过（%s），保留原始片段" % str(ex)[:60]})
        fpath = _unique_path(outdir, os.path.splitext(fname)[0])
        if clean_ok:
            # 原始拼接另存 _raw，主输出用净化后的干净人声
            raw_base = os.path.splitext(os.path.basename(fpath))[0] + "_raw"
            raw_path = _unique_path(outdir, raw_base)
            save_wav(raw_path, _normalize_ref(one))
            save_wav(fpath, clean_wav)
        else:
            save_wav(fpath, _normalize_ref(one))
        sp = {
            "idx": len(out) + 1,
            "label": "说话人%d" % (len(out) + 1),
            "path": fpath,
            "name": os.path.basename(fpath),
            "speech": round(speech, 2),
            "duration": round(kept, 2),
            "share": round(speech / total_speech, 4) if total_speech > 0 else 1.0,
        }
        out.append(sp)
        emit({"type": "speaker", "index": 0, "file": corpus[items[0][0]]["name"],
              "idx": sp["idx"], "label": sp["label"], "path": sp["path"], "name": sp["name"],
              "speech": sp["speech"], "share": sp["share"], "duration": sp["duration"]})
        report.append("%s | %s | 说话 %.1fs | 占比 %d%% | %s%s" % (
            "多文件" if multi_file else corpus[items[0][0]]["name"],
            sp["label"], sp["speech"], int(round(sp["share"] * 100)), sp["name"],
            "（已净化）" if clean_ok else ""))

    total_speakers = len(out)
    if total_speakers == 0:
        emit({"type": "error", "message": "没有检测到有效人声"})
        return 4

    elapsed = time.time() - t0
    try:
        os.makedirs(outdir, exist_ok=True)
        rp = os.path.join(outdir, "提取结果_%s.txt" % time.strftime("%Y%m%d_%H%M%S"))
        with open(rp, "w", encoding="utf-8") as f:
            f.write("音色提取结果  %s\n" % time.strftime("%Y-%m-%d %H:%M:%S"))
            f.write("文件数：%d  说话人数：%d  用时：%.1f 秒\n" % (nfiles, total_speakers, elapsed))
            f.write("参数：说话人数=%s  每位最多保留=%.0f 秒  最长分析=%s\n" % (
                "自动" if want_k <= 0 else str(want_k), max_sec,
                ("全部" if max_minutes <= 0 else ("%.0f 分钟" % max_minutes))))
            if skipped_total > 0.0:
                f.write("已剔除无法分辨或过短：共 %.1f 秒（占 %.0f%%）｜其中不清晰片段 %.1f 秒，混合簇/碎片簇 %.1f 秒\n" % (
                    skipped_total, 100.0 * skipped_total / max(1e-9, total_all),
                    unclear_seg_dur, unclear_cluster_dur + frag_dur))
            f.write("-" * 60 + "\n")
            for line in report:
                f.write(line + "\n")
    except Exception:
        pass
    emit({"type": "done", "speakers": total_speakers, "elapsed": round(elapsed, 1), "files": nfiles,
          "skipped": round(skipped_total, 1)})
    return 0


if __name__ == "__main__":
    sys.exit(main())