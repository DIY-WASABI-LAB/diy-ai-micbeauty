# -*- coding: utf-8 -*-
"""
实时音色转换本地服务（便携文件夹内运行）。
链路：麦克风声波 → OpenVoice V2 转换为参考音色 → 耳返 + 虚拟麦克风(CABLE Input)
不做语音识别、不转文字；只换音色，保留本人语气、节奏与情绪。

控制接口（仅本机回环）：
  GET  /health   设备列表与引擎状态
  POST /start    启动实时变声（JSON：ref_path, input, monitor, cable, tau, chunk_sec, overlap_sec, gain, monitor_on, cable_on）
  POST /stop     停止
  GET  /status   运行状态 / 电平 / 推理耗时

对方通道（对方声音 → 音色转换 → 播放到耳机）：
  POST /peer/capture  从「对方声音来源」录制 N 秒并保存为对方音色 wav（JSON：input, seconds）
  POST /peer/start    启动对方变声（JSON：ref_path, input, output, tau, chunk_sec, overlap_sec, gain）
  POST /peer/stop     停止对方变声
  GET  /peer/status   对方变声状态 / 电平 / 推理耗时 / 已抓取的对方音色
"""
import os
import sys
import re
import json
import time
import threading
import subprocess
import tempfile

# 限制 CPU 算子线程与 BLAS 线程数量，避免 OMP 线程与音频回调线程互相抢占调度
os.environ.setdefault("OMP_NUM_THREADS", "2")
os.environ.setdefault("OPENBLAS_NUM_THREADS", "2")
os.environ.setdefault("MKL_NUM_THREADS", "2")

import numpy as np
import sounddevice as sd

_HERE = os.path.dirname(os.path.abspath(__file__))
_ROOT = os.path.dirname(_HERE)
if _HERE not in sys.path:
    sys.path.insert(0, _HERE)

from dsp_engine import DspEngine
import calibrate
import transcriber

HOST = "127.0.0.1"
PORT = 1240
SR = 22050

CONV_DIR = os.path.join(_ROOT, "引擎", "openvoice", "converter")
PEER_DIR = os.path.join(_ROOT, "数据", "对方音色")


def _resolve_loader_dir(loader_dir=""):
    """模型装载器目录：优先用界面传入/配置；否则自动找同版本目录下的 ../模型装载器。"""
    d = str(loader_dir or "").strip().strip('"')
    if d and os.path.isdir(d):
        return d
    sib = os.path.normpath(os.path.join(_ROOT, "..", "模型装载器"))
    if os.path.isdir(sib):
        return sib
    return d


def _meanvc2_model_dir(cfg=None):
    """MeanVC2 ONNX 模型目录：优先界面/配置，其次同版本模型装载器；找不到报清晰错误。"""
    cfg = cfg or {}
    cands = []
    for k in ("model_dir", "meanvc2_model_dir"):
        v = str(cfg.get(k, "") or "").strip().strip('"')
        if v:
            cands.append(v)
    env = os.environ.get("MEANVC2_MODEL_DIR", "").strip()
    if env:
        cands.append(env)
    loader = _resolve_loader_dir(cfg.get("loader_dir", ""))
    bases = [loader, os.path.normpath(os.path.join(_ROOT, "..", "模型装载器")),
             os.path.normpath(os.path.join(_ROOT, "模型装载器"))]
    for b in bases:
        if not b:
            continue
        cands.append(os.path.join(b, "引擎", "vc", "models", "meanvc2-onnx", "int8"))
        cands.append(os.path.join(b, "引擎", "vc", "models", "meanvc2-onnx"))
    # 兜底：在装载器/软件同级目录里找 content_160ms.onnx 所在目录
    for b in bases:
        if not b or not os.path.isdir(b):
            continue
        for root, dirs, files in os.walk(b):
            if "content_160ms.onnx" in files and "speaker.onnx" in files:
                cands.append(root)
                break
    seen = []
    for c in cands:
        c = os.path.abspath(c)
        if c in seen:
            continue
        seen.append(c)
        if os.path.isfile(os.path.join(c, "content_160ms.onnx")) and os.path.isfile(os.path.join(c, "speaker.onnx")):
            return c
    raise RuntimeError("找不到 MeanVC2 ONNX 模型（需要 content_160ms.onnx / speaker.onnx 等）；已查：\n" + "\n".join(seen[:5]))


def _read_clip(path, start_sec=0.0, sec=0.0):
    """读目标素材的指定片段：start_sec 起、sec 秒（0=到结尾）；返回 22050 单声道数组。"""
    wav = calibrate.read_audio(path)
    try:
        start = max(0, int(round(float(start_sec or 0.0) * SR)))
    except Exception:
        start = 0
    if start >= len(wav):
        start = 0
    if sec and float(sec) > 0:
        end = min(len(wav), start + int(round(float(sec) * SR)))
        wav = wav[start:end]
    else:
        wav = wav[start:]
    return wav


TMP_DIR = os.path.join(_ROOT, "数据", "临时")


def _write_temp_wav(wav):
    # 临时文件只落在本软件自己的 数据\临时 目录内，不写到系统 TEMP 等外部位置
    try:
        os.makedirs(TMP_DIR, exist_ok=True)
    except Exception:
        pass
    tmp = tempfile.NamedTemporaryFile(suffix=".wav", delete=False,
                                      dir=TMP_DIR if os.path.isdir(TMP_DIR) else None)
    tmp.close()
    _save_wav(tmp.name, wav)
    return tmp.name


class Ring:
    """线程安全的声波环形缓冲（按块存取，欠补零）。"""
    def __init__(self):
        self._lock = threading.Lock()
        self._chunks = []
        self._pending = np.zeros(0, dtype=np.float32)

    def push(self, arr):
        if arr is None or len(arr) == 0:
            return
        with self._lock:
            self._chunks.append(np.asarray(arr, dtype=np.float32))

    def pull(self, n):
        out = np.zeros(n, dtype=np.float32)
        filled = 0
        with self._lock:
            while filled < n and (self._pending.size or self._chunks):
                if not self._pending.size and self._chunks:
                    self._pending = self._chunks.pop(0)
                take = min(self._pending.size, n - filled)
                out[filled:filled + take] = self._pending[:take]
                self._pending = self._pending[take:]
                filled += take
        return out


def _friendly_device_name(raw):
    """把 WASAPI 蓝牙设备的驱动路径长名规整成和 Windows 声音设置一致的短名：
    '耳机 (@System32\\...;(HECATE G5BT))' → '耳机 (HECATE G5BT)'；其余名字原样返回。"""
    if not raw:
        return raw
    s = str(raw).replace("\r", " ").replace("\n", " ").strip()
    if "@System32" in s or ";" in s:
        m = re.match(r"^(.*?)\s*\((.*)\)$", s)
        if m:
            head, tail = m.group(1).strip(), m.group(2).strip()
            tail = tail.split(";")[-1].strip().strip("()").strip()
            if tail:
                return "%s (%s)" % (head, tail)
    return s


def _chunk_params(cfg, sr=SR):
    """低延迟 DSP 分块参数（秒 → 样本）。

    默认 0.10s 分块 / 0.02s 重叠；允许范围 0.05–0.25s / 0–0.08s。
    旧配置里的 1.0s / 0.25s 会在服务器侧被钳到 0.25s，界面启动时会迁移成新默认值。
    """
    try:
        cs = float(cfg.get("chunk_sec", 0.10))
    except Exception:
        cs = 0.10
    cs = max(0.05, min(0.25, cs))
    try:
        ov = float(cfg.get("overlap_sec", 0.02))
    except Exception:
        ov = 0.02
    ov = max(0.0, min(0.08, ov, cs * 0.5))
    chunk_n = max(int(0.05 * sr), int(round(cs * sr)))
    overlap_n = min(int(round(ov * sr)), chunk_n // 2)
    return chunk_n, overlap_n


def _ensure_com():
    """WASAPI 流在 HTTP 工作线程里打开/启动需要本线程先初始化 COM，否则会 AUDCLNT_E_UNSUPPORTED_FORMAT。"""
    try:
        import ctypes
        ctypes.windll.ole32.CoInitializeEx(None, 0x2)  # COINIT_APARTMENTTHREADED
    except Exception:
        pass


class VcSession:
    def __init__(self, engine):
        self.engine = engine
        self.in_stream = None
        self.worker = None
        self.stop_evt = threading.Event()
        self.in_buf = np.zeros(0, dtype=np.float32)
        self.tail = np.zeros(0, dtype=np.float32)
        self.cfg = {}
        self.running = False
        self.neutral = False
        self.level_in = 0.0
        self.level_out = 0.0
        self.infer_ms = 0.0
        self.message = ""
        self._ref_lock = threading.Lock()
        self.in_sr = SR
        self.in_ch = 1
        self.in_rs = None
        self.out_specs = []
        self.chunk_ms = 0.0
        self.overlap_ms = 0.0

    # ---------- 设备匹配 ----------
    @staticmethod
    def _find_device(name_sub, want_input):
        if not name_sub:
            return None
        sub = _friendly_device_name(name_sub).strip().lower()
        try:
            apis = [str(h.get("name", "")) for h in sd.query_hostapis()]
        except Exception:
            apis = []
        best = None
        best_score = 99
        for idx, d in enumerate(sd.query_devices()):
            cap = d["max_input_channels"] if want_input else d["max_output_channels"]
            if cap <= 0:
                continue
            if sub not in _friendly_device_name(d["name"]).lower():
                continue
            api = ""
            try:
                api = apis[int(d.get("hostapi", 0))].lower()
            except Exception:
                pass
            # 优先 WASAPI 共享模式（低延迟）；其次 DirectSound/WDM-KS；MME 仅兜底
            if "wasapi" in api:
                score = 0
            elif "directsound" in api or "wdm-ks" in api:
                score = 1
            else:
                score = 2
            if score < best_score:
                best_score = score
                best = idx
        return best

    # ---------- 启动 / 停止 ----------
    def start(self, cfg):
        self.stop()
        _ensure_com()
        self.cfg = cfg
        # DSP 模式：偏差参数（calib_path）是实时套用依据；模版 ref_path 仅作记录。
        calib_path = cfg.get("calib_path", "")
        if isinstance(self.engine, DspEngine):
            if calib_path and os.path.isfile(calib_path):
                self.engine.load_delta_file(calib_path)
            elif cfg.get("ref_path") and os.path.isfile(cfg["ref_path"]):
                self.engine.load_reference(cfg["ref_path"])
            else:
                self.engine.load_reference("")
            self.neutral = self.engine.is_neutral()
        else:
            if not os.path.isfile(cfg.get("ref_path", "")):
                raise RuntimeError("参考录音文件不存在")
            self.engine.load_reference(cfg["ref_path"])

        in_idx = self._find_device(cfg.get("input", ""), True)
        if in_idx is None:
            raise RuntimeError("找不到所选麦克风输入设备")

        wanted = []
        if cfg.get("monitor_on", True):
            m_idx = self._find_device(cfg.get("monitor", ""), False)
            if m_idx is not None:
                wanted.append(("monitor", m_idx))
        if cfg.get("cable_on", True):
            c_idx = self._find_device(cfg.get("cable", ""), False)
            if c_idx is not None:
                wanted.append(("cable", c_idx))

        # 同设备合并：耳返与虚拟麦指向同一物理输出时只开一条流，
        # 避免同一段声音被两路回调重复播放，形成回音/叠加失真。
        merged = []
        seen = {}
        for kind, idx in wanted:
            if idx in seen:
                continue
            seen[idx] = kind
            merged.append((kind, idx))
        if not merged:
            raise RuntimeError("耳返输出与虚拟麦克风至少选一个")

        self.in_buf = np.zeros(0, dtype=np.float32)
        self.tail = np.zeros(0, dtype=np.float32)
        self.out_specs = []
        self.stop_evt = threading.Event()
        self.level_in = 0.0
        self.level_out = 0.0
        self.infer_ms = 0.0

        self.in_stream, self.in_sr, self.in_ch = _open_input_any(
            in_idx, self._on_input, prefer_stereo=False)
        self.in_rs = None if self.in_sr == SR else _Resampler(self.in_sr, SR)

        for kind, idx in merged:
            spec = {
                "kind": kind,
                "ring": Ring(),
                "pend": np.zeros(0, dtype=np.float32),
                "rs": None,
                "out_sr": SR,
                "out_ch": 1,
                "stream": None,
            }
            out_cb = self._make_output_cb(spec)
            s, out_sr, out_ch = _open_output_any(idx, out_cb)
            spec["out_sr"] = out_sr
            spec["out_ch"] = out_ch
            spec["rs"] = None if out_sr == SR else _Resampler(SR, out_sr)
            spec["stream"] = s
            self.out_specs.append(spec)

        self.in_stream.start()
        for spec in self.out_specs:
            spec["stream"].start()

        self.running = True
        if not self.neutral:
            self.worker = threading.Thread(target=self._worker, daemon=True)
            self.worker.start()
        self.message = "实时变声运行中"

    def _make_output_cb(self, spec):
        def cb(outdata, frames, time_info, status):
            self._on_output_spec(outdata, frames, spec, status)
        return cb

    def stop(self):
        self.stop_evt.set()
        self.running = False
        for spec in self.out_specs:
            try:
                s = spec.get("stream")
                if s is not None:
                    s.stop()
                    s.close()
            except Exception:
                pass
        self.out_specs = []
        if self.in_stream is not None:
            try:
                self.in_stream.stop()
                self.in_stream.close()
            except Exception:
                pass
        self.in_stream = None
        if self.worker is not None:
            self.worker.join(timeout=1.0)
        self.worker = None
        self.in_rs = None

    # ---------- 输入回调 ----------
    def _on_input(self, indata, frames, time_info, status):
        if self.stop_evt.is_set():
            return
        if status:
            self.xruns = getattr(self, "xruns", 0) + 1
        if indata.ndim == 1:
            mono = indata.copy()
        elif indata.shape[1] == 1:
            mono = indata[:, 0].copy()
        else:
            l = indata[:, 0].astype(np.float32)
            r = indata[:, 1].astype(np.float32)
            el = float(np.mean(l * l))
            er = float(np.mean(r * r))
            c = float(np.mean(l * r))
            den = float(np.sqrt(el * er)) + 1e-12
            if c / den < -0.5:
                mono = l.copy() if el >= er else r.copy()
            else:
                mono = (l + r) * 0.5
        mono = np.asarray(mono, dtype=np.float32)
        if self.in_rs is not None:
            mono = self.in_rs.process(mono)
        if len(mono) == 0:
            return
        peak = float(np.abs(mono).max())
        self.level_in = max(self.level_in * 0.85, peak)
        if self.neutral:
            # 未校准中性直通：输入块直接推各输出缓冲，不分块、不攒缓冲、不起交叉淡化。
            gain = float(self.cfg.get("gain", 1.0))
            self._push_output(np.tanh(mono * gain))
            return
        self.in_buf = np.concatenate([self.in_buf, mono])

    # ---------- 输出回调（每条输出流独立缓冲与重采样） ----------
    def _on_output_spec(self, outdata, frames, spec, status=None):
        if status:
            self.xruns = getattr(self, "xruns", 0) + 1
        ring = spec["ring"]
        rs = spec["rs"]
        if rs is None:
            data = ring.pull(frames)
        else:
            pend = spec["pend"]
            while len(pend) < frames:
                need_in = max(64, int(np.ceil((frames - len(pend)) * SR / float(spec["out_sr"]))) + 2)
                src = ring.pull(need_in)
                out = rs.process(src)
                if len(out) == 0:
                    break
                pend = np.concatenate([pend, out])
            if len(pend) < frames:
                data = np.concatenate([pend, np.zeros(frames - len(pend), dtype=np.float32)])
                pend = np.zeros(0, dtype=np.float32)
            else:
                data = pend[:frames]
                pend = pend[frames:]
            spec["pend"] = pend
        if outdata.shape[1] > 1:
            for ch in range(outdata.shape[1]):
                outdata[:, ch] = data
        else:
            outdata[:, 0] = data
        self.level_out = max(self.level_out * 0.85, float(np.abs(data).max()) if len(data) else 0.0)

    # ---------- 推理工作线程 ----------
    def _worker(self):
        # 工作线程提到高于常规优先级，避免被音频回调/HTTP 线程抢占导致推理排队
        try:
            import ctypes
            k32 = ctypes.windll.kernel32
            k32.SetThreadPriority(k32.GetCurrentThread(), 2)  # THREAD_PRIORITY_ABOVE_NORMAL
        except Exception:
            pass
        if self.neutral:
            return
        cfg = self.cfg
        sr = SR
        tau = float(cfg.get("tau", 0.3))
        gain = float(cfg.get("gain", 1.0))
        chunk_n, overlap_n = _chunk_params(cfg, sr)
        hop_n = chunk_n - overlap_n
        self.chunk_ms = round(chunk_n * 1000.0 / sr, 1)
        self.overlap_ms = round(overlap_n * 1000.0 / sr, 1)

        fade_in = np.linspace(0.0, 1.0, overlap_n, dtype=np.float32) if overlap_n > 0 else np.zeros(0, dtype=np.float32)
        fade_out = 1.0 - fade_in

        max_buf = chunk_n * 4
        first_chunk = True
        while not self.stop_evt.is_set():
            if len(self.in_buf) > max_buf:
                # 推理跟不上采集时，丢弃最旧的积压，避免延迟无限累积
                self.in_buf = self.in_buf[-max_buf:]
            if len(self.in_buf) < chunk_n:
                time.sleep(0.005)
                continue
            chunk = self.in_buf[:chunk_n]
            # 关键：每次前进 hop = chunk - overlap，而不是 overlap；
            # 输出也要扣掉“留给下一块交叉淡化”的尾段，否则输出会比输入长，
            # 缓冲越积越大（旧版 1.25s 分块 + 这个错误 = 延迟持续升高）。
            self.in_buf = self.in_buf[hop_n:]

            t0 = time.time()
            out_chunk = self.engine.convert_array(chunk, tau=tau)
            self.infer_ms = (time.time() - t0) * 1000.0

            # 增益 + 软限幅
            out_chunk = np.tanh(out_chunk * gain)

            # 重叠拼接（交叉淡化）；同一块结果同时推入各自输出缓冲
            if overlap_n <= 0:
                self._push_output(out_chunk)
            elif first_chunk:
                # 第一块先输出不重叠的前段，尾段留给下一块交叉淡化
                self._push_output(out_chunk[:hop_n])
                self.tail = out_chunk[hop_n:].copy()
                first_chunk = False
            else:
                head = out_chunk[:overlap_n]
                mixed = self.tail * fade_out + head * fade_in
                self._push_output(mixed)
                mid_end = chunk_n - overlap_n
                if mid_end > overlap_n:
                    self._push_output(out_chunk[overlap_n:mid_end])
                self.tail = out_chunk[mid_end:].copy()

    def _push_output(self, arr):
        """把推理结果块推入主通道各输出流的独立缓冲（对方通道覆写为本方 out_ring）。"""
        for spec in self.out_specs:
            spec["ring"].push(arr)

    def status(self):
        return {
            "running": self.running,
            "ref_name": os.path.basename(self.engine._ref_name) if self.engine._ref_name else "",
            "level_in": round(self.level_in, 3),
            "level_out": round(self.level_out, 3),
            "infer_ms": round(self.infer_ms, 1),
            "chunk_ms": self.chunk_ms,
            "overlap_ms": self.overlap_ms,
            "message": self.message,
        }


# ==================== 对方通道 ====================

class _Resampler:
    """线性插值重采样器，跨块保持相位连续。"""

    def __init__(self, in_sr, out_sr):
        self.ratio = float(in_sr) / float(out_sr)
        self.buf = np.zeros(0, dtype=np.float32)
        self.pos = 0.0

    def process(self, x):
        x = np.asarray(x, dtype=np.float32)
        if abs(self.ratio - 1.0) < 1e-6:
            return x
        if len(x) == 0:
            return np.zeros(0, dtype=np.float32)
        self.buf = np.concatenate([self.buf, x])
        if len(self.buf) < 2:
            return np.zeros(0, dtype=np.float32)
        n_out = int((len(self.buf) - 1 - self.pos) / self.ratio) + 1
        if n_out <= 0:
            return np.zeros(0, dtype=np.float32)
        idx = self.pos + np.arange(n_out, dtype=np.float64) * self.ratio
        i0 = idx.astype(np.int64)
        frac = (idx - i0).astype(np.float32)
        i0 = np.clip(i0, 0, len(self.buf) - 2)
        out = self.buf[i0] * (1.0 - frac) + self.buf[i0 + 1] * frac
        self.pos = float(idx[-1] + self.ratio)
        drop = int(self.pos)
        if drop > 0:
            self.buf = self.buf[drop:]
            self.pos -= drop
        return out.astype(np.float32, copy=False)


def _dev_sr_candidates(dev):
    out = []
    for sr in (SR, int(round(float(dev.get("default_samplerate", 0) or 0))), 48000, 44100):
        if sr >= 8000 and sr not in out:
            out.append(sr)
    return out


def _open_input_any(dev_idx, callback, prefer_stereo=False):
    """打开输入流：优先 SR，失败退设备默认采样率；可开两声道时按两声道开（便于分声道处理）。"""
    dev = sd.query_devices(dev_idx)
    max_in = int(dev.get("max_input_channels", 1) or 1)
    chs = (2, 1) if (prefer_stereo and max_in >= 2) else (1, 2)
    last = None
    for ch in chs:
        for sr in _dev_sr_candidates(dev):
            for lat in ("low", None):
                try:
                    s = sd.InputStream(device=dev_idx, samplerate=sr, channels=ch, dtype="float32",
                                       blocksize=0, latency=lat, callback=callback)
                    return s, sr, ch
                except Exception as e:
                    last = e
    raise RuntimeError("无法打开输入设备（%s）：%s" % (dev.get("name", ""), last))


def _open_output_any(dev_idx, callback):
    """打开输出流：立体声设备按两声道开（同一份人声写入左右，避免单声道被系统改路由）。"""
    dev = sd.query_devices(dev_idx)
    max_out = int(dev.get("max_output_channels", 1) or 1)
    chs = (2, 1) if max_out >= 2 else (1, 2)
    last = None
    for ch in chs:
        for sr in _dev_sr_candidates(dev):
            for lat in ("low", None):
                try:
                    s = sd.OutputStream(device=dev_idx, samplerate=sr, channels=ch, dtype="float32",
                                        blocksize=0, latency=lat, callback=callback)
                    return s, sr, ch
                except Exception as e:
                    last = e
    raise RuntimeError("无法打开输出设备（%s）：%s" % (dev.get("name", ""), last))


class PeerSession(VcSession):
    """对方通道：对方声音来源 → 音色转换（用已加载的参考音色）→ 播放到耳机。"""

    def __init__(self, engine):
        VcSession.__init__(self, engine)
        self.out_stream = None
        self.in_sr = SR
        self.out_sr = SR
        self.in_ch = 1
        self.out_ch = 1
        self.in_rs = None
        self.out_rs = None
        self.out_pend = np.zeros(0, dtype=np.float32)

    def _push_output(self, arr):
        # 对方通道沿用单条 out_ring，不参与主通道的 out_specs 多缓冲
        self.out_ring.push(arr)

    def start(self, cfg):
        self.stop()
        self.cfg = cfg
        if isinstance(self.engine, DspEngine):
            calib_path = cfg.get("calib_path", "")
            if calib_path and os.path.isfile(calib_path):
                self.engine.load_delta_file(calib_path)
            elif cfg.get("ref_path") and os.path.isfile(cfg["ref_path"]):
                self.engine.load_reference(cfg["ref_path"])
            else:
                self.engine.load_reference("")
            self.neutral = self.engine.is_neutral()
        else:
            if not os.path.isfile(cfg.get("ref_path", "")):
                raise RuntimeError("目标音色参考录音不存在")
            self.engine.load_reference(cfg["ref_path"])

        in_idx = self._find_device(cfg.get("input", ""), True)
        out_idx = self._find_device(cfg.get("output", ""), False)
        if in_idx is None:
            raise RuntimeError("找不到「对方声音来源」输入设备")
        if out_idx is None:
            raise RuntimeError("找不到「播放到」输出设备")

        self.in_buf = np.zeros(0, dtype=np.float32)
        self.tail = np.zeros(0, dtype=np.float32)
        self.out_ring = Ring()
        self.out_pend = np.zeros(0, dtype=np.float32)
        self.stop_evt = threading.Event()
        self.level_in = 0.0
        self.level_out = 0.0
        self.infer_ms = 0.0

        self.in_stream, self.in_sr, self.in_ch = _open_input_any(in_idx, self._on_input, prefer_stereo=True)
        self.in_rs = None if self.in_sr == SR else _Resampler(self.in_sr, SR)
        self.out_stream, self.out_sr, self.out_ch = _open_output_any(out_idx, self._on_output)
        self.out_rs = None if self.out_sr == SR else _Resampler(SR, self.out_sr)
        self.in_stream.start()
        self.out_stream.start()

        self.running = True
        if not self.neutral:
            self.worker = threading.Thread(target=self._worker, daemon=True)
            self.worker.start()
        self.message = "对方变声运行中"

    def stop(self):
        VcSession.stop(self)
        try:
            if self.out_stream is not None:
                self.out_stream.stop()
                self.out_stream.close()
        except Exception:
            pass
        self.out_stream = None
        self.in_rs = None
        self.out_rs = None
        self.out_pend = np.zeros(0, dtype=np.float32)

    def _on_input(self, indata, frames, time_info, status):
        if self.stop_evt.is_set():
            return
        if indata.ndim == 1:
            mono = indata.copy()
        elif indata.shape[1] == 1:
            mono = indata[:, 0].copy()
        else:
            l = indata[:, 0].astype(np.float32)
            r = indata[:, 1].astype(np.float32)
            el = float(np.mean(l * l))
            er = float(np.mean(r * r))
            c = float(np.mean(l * r))
            den = float(np.sqrt(el * er)) + 1e-12
            if c / den < -0.5:
                # 左右反相：平均会互相抵消，改用能量大的那一路
                mono = l.copy() if el >= er else r.copy()
            else:
                mono = (l + r) * 0.5
        mono = np.asarray(mono, dtype=np.float32)
        if self.in_rs is not None:
            mono = self.in_rs.process(mono)
        if len(mono) == 0:
            return
        peak = float(np.abs(mono).max())
        self.level_in = max(self.level_in * 0.85, peak)
        if self.neutral:
            gain = float(self.cfg.get("gain", 1.0))
            self._push_output(np.tanh(mono * gain))
            return
        self.in_buf = np.concatenate([self.in_buf, mono])

    def _on_output(self, outdata, frames, time_info, status):
        if self.out_rs is None:
            data = self.out_ring.pull(frames)
        else:
            while len(self.out_pend) < frames:
                need_in = max(64, int(np.ceil((frames - len(self.out_pend)) * SR / float(self.out_sr))) + 2)
                src = self.out_ring.pull(need_in)
                out = self.out_rs.process(src)
                if len(out) == 0:
                    break
                self.out_pend = np.concatenate([self.out_pend, out])
            if len(self.out_pend) < frames:
                data = np.concatenate([self.out_pend, np.zeros(frames - len(self.out_pend), dtype=np.float32)])
                self.out_pend = np.zeros(0, dtype=np.float32)
            else:
                data = self.out_pend[:frames]
                self.out_pend = self.out_pend[frames:]
        if outdata.shape[1] > 1:
            for c in range(outdata.shape[1]):
                outdata[:, c] = data
        else:
            outdata[:, 0] = data
        self.level_out = max(self.level_out * 0.85, float(np.abs(data).max()) if len(data) else 0.0)


class MonitorSession(VcSession):
    """耳返测试通道：麦克风 →（干声直通 / DSP 转换）→ 耳返输出。

    独立于主变声与对方通道，仅用于平时快速试听本人嗓音或转换效果；
    source=raw 直通干声，source=convert 走与主通道相同的 DSP 偏差参数。
    """

    def __init__(self, engine):
        VcSession.__init__(self, engine)
        self.source = "convert"
        self.out_stream = None
        self.out_ring = None
        self.out_pend = np.zeros(0, dtype=np.float32)
        self.out_sr = SR
        self.out_ch = 1
        self.in_rs = None
        self.out_rs = None

    def _push_output(self, arr):
        if self.out_ring is not None:
            self.out_ring.push(arr)

    def _on_input(self, indata, frames, time_info, status):
        # 干声直通：输入块原样（仅软限幅）直接推到耳返输出，不分块、不攒缓冲、不走交叉淡化。
        if self.stop_evt.is_set():
            return
        if indata.ndim == 1:
            mono = indata.copy()
        elif indata.shape[1] == 1:
            mono = indata[:, 0].copy()
        else:
            l = indata[:, 0].astype(np.float32)
            r = indata[:, 1].astype(np.float32)
            el = float(np.mean(l * l)); er = float(np.mean(r * r))
            c = float(np.mean(l * r)); den = float(np.sqrt(el * er)) + 1e-12
            mono = (l.copy() if el >= er else r.copy()) if c / den < -0.5 else (l + r) * 0.5
        mono = np.asarray(mono, dtype=np.float32)
        if self.in_rs is not None:
            mono = self.in_rs.process(mono)
        if len(mono) == 0:
            return
        self.level_in = max(self.level_in * 0.85, float(np.abs(mono).max()))
        if self.source == "raw" or self.neutral:
            gain = float(self.cfg.get("gain", 1.0))
            self._push_output(np.tanh(mono * gain))
        else:
            self.in_buf = np.concatenate([self.in_buf, mono])

    def start(self, cfg):
        self.stop()
        self.cfg = cfg
        self.source = "raw" if str(cfg.get("source", "convert")).lower() == "raw" else "convert"

        # 转换模式按主通道同样口径挂偏差参数 / 参考录音；干声模式不参与引擎处理。
        if isinstance(self.engine, DspEngine):
            calib_path = cfg.get("calib_path", "")
            if calib_path and os.path.isfile(calib_path):
                self.engine.load_delta_file(calib_path)
            elif cfg.get("ref_path") and os.path.isfile(cfg["ref_path"]):
                self.engine.load_reference(cfg["ref_path"])
            else:
                self.engine.load_reference("")
            self.neutral = self.engine.is_neutral()
        else:
            self.neutral = False

        in_idx = self._find_device(cfg.get("input", ""), True)
        if in_idx is None:
            raise RuntimeError("找不到所选麦克风输入设备")
        out_idx = self._find_device(cfg.get("monitor", ""), False)
        if out_idx is None:
            raise RuntimeError("找不到所选耳返输出设备")

        self.in_buf = np.zeros(0, dtype=np.float32)
        self.tail = np.zeros(0, dtype=np.float32)
        self.out_ring = Ring()
        self.out_pend = np.zeros(0, dtype=np.float32)
        self.stop_evt = threading.Event()
        self.level_in = 0.0
        self.level_out = 0.0
        self.infer_ms = 0.0

        self.in_stream, self.in_sr, self.in_ch = _open_input_any(in_idx, self._on_input, prefer_stereo=False)
        self.in_rs = None if self.in_sr == SR else _Resampler(self.in_sr, SR)
        self.out_stream, self.out_sr, self.out_ch = _open_output_any(out_idx, self._on_output)
        self.out_rs = None if self.out_sr == SR else _Resampler(SR, self.out_sr)
        self.in_stream.start()
        self.out_stream.start()

        self.running = True
        # 干声/中性直通不需要工作线程；仅转换且有偏差时起分块处理线程。
        if self.source != "raw" and not self.neutral:
            self.worker = threading.Thread(target=self._worker, daemon=True)
            self.worker.start()
        self.message = "耳返测试中（干声）" if self.source == "raw" else "耳返测试中（转换音色）"

    def stop(self):
        VcSession.stop(self)
        try:
            if self.out_stream is not None:
                self.out_stream.stop()
                self.out_stream.close()
        except Exception:
            pass
        self.out_stream = None
        self.in_rs = None
        self.out_rs = None
        self.out_pend = np.zeros(0, dtype=np.float32)

    def _on_output(self, outdata, frames, time_info, status):
        if self.out_rs is None:
            data = self.out_ring.pull(frames)
        else:
            while len(self.out_pend) < frames:
                need_in = max(64, int(np.ceil((frames - len(self.out_pend)) * SR / float(self.out_sr))) + 2)
                src = self.out_ring.pull(need_in)
                out = self.out_rs.process(src)
                if len(out) == 0:
                    break
                self.out_pend = np.concatenate([self.out_pend, out])
            if len(self.out_pend) < frames:
                data = np.concatenate([self.out_pend, np.zeros(frames - len(self.out_pend), dtype=np.float32)])
                self.out_pend = np.zeros(0, dtype=np.float32)
            else:
                data = self.out_pend[:frames]
                self.out_pend = self.out_pend[frames:]
        if outdata.shape[1] > 1:
            for c in range(outdata.shape[1]):
                outdata[:, c] = data
        else:
            outdata[:, 0] = data
        self.level_out = max(self.level_out * 0.85, float(np.abs(data).max()) if len(data) else 0.0)

    def _worker(self):
        if self.source == "raw" or self.neutral:
            return
        try:
            import ctypes
            k32 = ctypes.windll.kernel32
            k32.SetThreadPriority(k32.GetCurrentThread(), 2)
        except Exception:
            pass
        cfg = self.cfg
        sr = SR
        tau = float(cfg.get("tau", 0.3))
        gain = float(cfg.get("gain", 1.0))
        chunk_n, overlap_n = _chunk_params(cfg, sr)
        hop_n = chunk_n - overlap_n
        self.chunk_ms = round(chunk_n * 1000.0 / sr, 1)
        self.overlap_ms = round(overlap_n * 1000.0 / sr, 1)
        fade_in = np.linspace(0.0, 1.0, overlap_n, dtype=np.float32) if overlap_n > 0 else np.zeros(0, dtype=np.float32)
        fade_out = 1.0 - fade_in
        max_buf = chunk_n * 4
        first_chunk = True
        while not self.stop_evt.is_set():
            if len(self.in_buf) > max_buf:
                self.in_buf = self.in_buf[-max_buf:]
            if len(self.in_buf) < chunk_n:
                time.sleep(0.005)
                continue
            chunk = self.in_buf[:chunk_n]
            # 与主通道同一修复：按 hop 前进、扣掉留给下一块的尾段；
            # 旧版这里每块只前移 overlap 却输出整块 → 耳返测试输出 4 倍长、听起来全是回音。
            self.in_buf = self.in_buf[hop_n:]

            t0 = time.time()
            if self.source == "raw":
                out_chunk = chunk
            else:
                out_chunk = self.engine.convert_array(chunk, tau=tau)
            self.infer_ms = (time.time() - t0) * 1000.0
            out_chunk = np.tanh(out_chunk * gain)

            if overlap_n <= 0:
                self._push_output(out_chunk)
            elif first_chunk:
                self._push_output(out_chunk[:hop_n])
                self.tail = out_chunk[hop_n:].copy()
                first_chunk = False
            else:
                head = out_chunk[:overlap_n]
                mixed = self.tail * fade_out + head * fade_in
                self._push_output(mixed)
                mid_end = chunk_n - overlap_n
                if mid_end > overlap_n:
                    self._push_output(out_chunk[overlap_n:mid_end])
                self.tail = out_chunk[mid_end:].copy()

    def status(self):
        st = VcSession.status(self)
        st["source"] = self.source
        return st


class MeanVC2Session(VcSession):
    """MeanVC2 实时零样本变声：模型装载器供模型，参考音频（音色）可热切换。"""

    def __init__(self):
        VcSession.__init__(self, None)
        self.kind = "meanvc2"
        self.stream = None
        self.model_dir = ""
        self.preset = "120ms"
        self.ref_path = ""
        self._loaded_key = ""
        self._stream_lock = threading.Lock()
        self._out_rs16 = None
        self._vc_sr = 16000
        self._vc_chunk = 2560
        self.spk_ms = 0.0
        self.in_api = ""
        self.out_api = ""
        self.in_lat_ms = 0.0
        self.out_lat_ms = 0.0
        self.xruns = 0
        self.est_ms = 0.0
        self.lease = None
        self.lease_note = ""
        self.lease_lost = ""

    def _on_lease_lost(self, reason):
        self.lease_lost = str(reason or "租约已失效")

    def _acquire_model_lease(self, cfg, prefer_dir):
        """按装载器控制面 /control/v1 约定租用 VC 模型（local-client 预留 + 心跳续租）。

        控制面不可用（装载器未运行/无 controlPort/无令牌/无 VC 模型）时降级直读模型目录；
        装载器明确拒绝（被其他调用方占用等）直接报错，不抢租约。
        """
        self.lease = None
        self.lease_note = ""
        self.lease_lost = ""
        loader_dir = _resolve_loader_dir(cfg.get("loader_dir", ""))
        try:
            import loader_control
        except Exception as e:
            self.lease_note = "未加载控制面客户端（%s），直读模型目录" % e
            return prefer_dir
        try:
            lease, note = loader_control.acquire_vc_lease(loader_dir, prefer_model_dir=prefer_dir)
        except Exception as e:
            raise RuntimeError("向模型装载器申请 VC 模型租约失败：%s" % e)
        self.lease_note = note or ""
        if lease is None:
            return prefer_dir
        lease.on_lost = self._on_lease_lost
        self.lease = lease
        mpath = str(getattr(lease, "model_path", "") or "")
        if mpath and os.path.isdir(mpath):
            return mpath
        if mpath:
            self.lease_note += "；租约返回的模型目录不存在，改用默认目录"
        return prefer_dir

    def _ensure_stream(self):
        if self.stream is not None and self._loaded_key == (self.model_dir, self.preset):
            return
        # onnxruntime-gpu 需要 CUDA/cuDNN DLL；本机 CUDA12 运行库在 torch\lib 里
        tl = os.path.join(_HERE, "py", "Lib", "site-packages", "torch", "lib")
        if os.path.isdir(tl):
            os.environ["PATH"] = tl + os.pathsep + os.environ.get("PATH", "")
            try:
                os.add_dll_directory(tl)
            except Exception:
                pass
        app = os.path.join(_HERE, "meanvc2_onnx")
        if app not in sys.path:
            sys.path.insert(0, app)
        import stream as mvc_stream
        self.stream = mvc_stream.MeanVC2Stream(self.model_dir, self.preset, "cuda", threads=4, steps=3)
        self._loaded_key = (self.model_dir, self.preset)

    def _read_ref16(self, path):
        import soundfile as sf
        import soxr
        wav, sr = sf.read(path, dtype="float32", always_2d=True)
        wav = wav.mean(axis=1).astype(np.float32)
        if sr != self._vc_sr:
            wav = soxr.resample(wav, sr, self._vc_sr, quality="HQ").astype(np.float32)
        # 用完整参考（最多 35 秒）提 speaker embedding：比只取前 12 秒更稳，净化版参考整段都参与
        return wav[: int(35 * self._vc_sr)]

    def start(self, cfg):
        self.stop()
        _ensure_com()
        self.cfg = cfg
        ref = str(cfg.get("ref_path", "") or "").strip()
        if not ref or not os.path.isfile(ref):
            raise RuntimeError("MeanVC2 需要参考音色 wav（3–10 秒干净人声）")
        self.ref_path = ref
        self.preset = "40ms" if str(cfg.get("vc_preset", "120ms")) == "40ms" else "120ms"
        prefer_dir = _meanvc2_model_dir(cfg)
        self.model_dir = self._acquire_model_lease(cfg, prefer_dir)
        self._ensure_stream()
        t0 = time.time()
        self.stream.set_reference(self._read_ref16(ref))
        self.stream.reset()
        self.spk_ms = (time.time() - t0) * 1000.0
        if self.lease is not None:
            try:
                self.lease.mark_running()
                self.lease.start_heartbeat()
            except Exception as e:
                raise RuntimeError("VC 模型已加载，但向模型装载器确认租约失败：%s" % e)

        in_idx = self._find_device(cfg.get("input", ""), True)
        if in_idx is None:
            raise RuntimeError("找不到所选麦克风输入设备")
        wanted = []
        if cfg.get("monitor_on", True):
            m_idx = self._find_device(cfg.get("monitor", ""), False)
            if m_idx is not None:
                wanted.append(("monitor", m_idx))
        if cfg.get("cable_on", True):
            c_idx = self._find_device(cfg.get("cable", ""), False)
            if c_idx is not None:
                wanted.append(("cable", c_idx))
        merged = []
        seen = {}
        for kind, idx in wanted:
            if idx in seen:
                continue
            seen[idx] = kind
            merged.append((kind, idx))
        if not merged:
            raise RuntimeError("耳返输出与虚拟麦克风至少选一个")

        self.in_buf = np.zeros(0, dtype=np.float32)
        self.stop_evt = threading.Event()
        self.level_in = 0.0
        self.level_out = 0.0
        self.infer_ms = 0.0
        self.out_specs = []
        self.in_stream, self.in_sr, self.in_ch = _open_input_any(in_idx, self._on_input, prefer_stereo=False)
        try:
            self.in_api = str(sd.query_hostapis()[int(sd.query_devices(in_idx).get("hostapi", 0))].get("name", ""))
            self.in_lat_ms = round(float(self.in_stream.latency) * 1000.0, 1)
        except Exception:
            pass
        self.in_rs = None if self.in_sr == self._vc_sr else _Resampler(self.in_sr, self._vc_sr)
        self._out_rs16 = _Resampler(self._vc_sr, SR)
        for kind, idx in merged:
            spec = {"kind": kind, "ring": Ring(), "pend": np.zeros(0, dtype=np.float32),
                    "rs": None, "out_sr": SR, "out_ch": 1, "stream": None}
            out_cb = self._make_output_cb(spec)
            st, out_sr, out_ch = _open_output_any(idx, out_cb)
            spec["out_sr"] = out_sr
            spec["out_ch"] = out_ch
            spec["rs"] = None if out_sr == SR else _Resampler(SR, out_sr)
            spec["stream"] = st
            try:
                spec["api"] = str(sd.query_hostapis()[int(sd.query_devices(idx).get("hostapi", 0))].get("name", ""))
                spec["lat_ms"] = round(float(st.latency) * 1000.0, 1)
            except Exception:
                spec["api"] = ""; spec["lat_ms"] = 0.0
            self.out_specs.append(spec)
        try:
            self.in_stream.start()
        except Exception as e:
            raise RuntimeError("输入音频流启动失败（%s sr=%s ch=%s 延迟%.0fms）：%s" % (self.in_api, self.in_sr, self.in_ch, self.in_lat_ms, e))
        for spec in self.out_specs:
            try:
                spec["stream"].start()
            except Exception as e:
                raise RuntimeError("输出音频流启动失败（%s sr=%s ch=%s 延迟%.0fms）：%s" % (spec.get("api", ""), spec.get("out_sr", 0), spec.get("out_ch", 0), spec.get("lat_ms", 0.0), e))
        self.running = True
        if self.out_specs:
            self.out_api = self.out_specs[0].get("api", "")
            self.out_lat_ms = max(float(sp.get("lat_ms", 0.0)) for sp in self.out_specs)
        self.chunk_ms = 160.0
        self.overlap_ms = 0.0
        self.worker = threading.Thread(target=self._worker, daemon=True)
        self.worker.start()
        self.message = "MeanVC2 实时变声运行中（%s，参考 %s）" % (self.preset, os.path.basename(ref))

    def stop(self):
        VcSession.stop(self)
        lease = self.lease
        self.lease = None
        if lease is not None:
            try:
                lease.close()
            except Exception:
                pass

    def _on_input(self, indata, frames, time_info, status):
        if self.stop_evt.is_set():
            return
        if status:
            self.xruns += 1
        if indata.ndim == 1:
            mono = indata.copy()
        elif indata.shape[1] == 1:
            mono = indata[:, 0].copy()
        else:
            l = indata[:, 0].astype(np.float32); r = indata[:, 1].astype(np.float32)
            el = float(np.mean(l * l)); er = float(np.mean(r * r)); c = float(np.mean(l * r))
            den = float(np.sqrt(el * er)) + 1e-12
            mono = (l.copy() if el >= er else r.copy()) if c / den < -0.5 else (l + r) * 0.5
        mono = np.asarray(mono, dtype=np.float32)
        if self.in_rs is not None:
            mono = self.in_rs.process(mono)
        if len(mono) == 0:
            return
        self.level_in = max(self.level_in * 0.85, float(np.abs(mono).max()))
        self.in_buf = np.concatenate([self.in_buf, mono])

    def _worker(self):
        try:
            import ctypes
            k32 = ctypes.windll.kernel32
            k32.SetThreadPriority(k32.GetCurrentThread(), 2)
        except Exception:
            pass
        gain = float(self.cfg.get("gain", 1.0))
        while not self.stop_evt.is_set():
            if len(self.in_buf) > self._vc_chunk * 4:
                self.in_buf = self.in_buf[-self._vc_chunk * 4:]
            if len(self.in_buf) < self._vc_chunk:
                time.sleep(0.004)
                continue
            ch = self.in_buf[:self._vc_chunk]
            self.in_buf = self.in_buf[self._vc_chunk:]
            t0 = time.time()
            try:
                with self._stream_lock:
                    y = self.stream.process_chunk(ch)
            except Exception as e:
                import traceback
                self.message = "MeanVC2 推理异常：" + str(e) + " | " + traceback.format_exc().splitlines()[-1]
                time.sleep(0.05)
                continue
            self.infer_ms = (time.time() - t0) * 1000.0
            if y is None or len(y) == 0:
                continue
            y = np.tanh(np.asarray(y, dtype=np.float32) * gain)
            y22 = self._out_rs16.process(y) if self._out_rs16 is not None else y
            if len(y22):
                self._push_output(y22)

    def switch_reference(self, ref_path):
        ref = str(ref_path or "").strip()
        if not ref or not os.path.isfile(ref):
            raise RuntimeError("参考音色文件不存在")
        t0 = time.time()
        with self._stream_lock:
            self.stream.set_reference(self._read_ref16(ref))
            self.stream.reset()
        self.ref_path = ref
        self.cfg["ref_path"] = ref
        self.spk_ms = (time.time() - t0) * 1000.0
        self.message = "MeanVC2 实时变声运行中（%s，参考 %s）" % (self.preset, os.path.basename(ref))
        return self.spk_ms

    def status(self):
        # 估算端到端：160ms 分块 + 推理 + 输入/输出设备缓冲（不含 VB-Cable/微信自身缓冲）
        try:
            self.est_ms = round(self.chunk_ms + max(0.0, self.infer_ms) + self.in_lat_ms + self.out_lat_ms + 8.0, 1)
        except Exception:
            self.est_ms = 0.0
        note = self.lease_note or ""
        if self.lease_lost:
            note = (note + "；" if note else "") + "装载器租约提示：" + self.lease_lost
        st = {"running": self.running, "engine": "meanvc2", "preset": self.preset,
                "ref_name": os.path.basename(self.ref_path) if self.ref_path else "",
                "level_in": round(self.level_in, 3), "level_out": round(self.level_out, 3),
                "infer_ms": round(self.infer_ms, 1), "chunk_ms": self.chunk_ms, "overlap_ms": self.overlap_ms,
                "spk_ms": round(self.spk_ms, 1), "message": self.message,
                "in_api": self.in_api, "out_api": self.out_api,
                "in_lat_ms": round(self.in_lat_ms, 1), "out_lat_ms": round(self.out_lat_ms, 1),
                "xruns": self.xruns, "est_ms": self.est_ms,
                "loader_mode": "lease" if self.lease is not None else "direct",
                "loader_note": note}
        return st


def _pick_channel(wav, sr=SR):
    """多声道录音里挑语音能量最大的声道（避开左右平均导致另一侧内容混入/反相抵消）。

    返回 (单声道 wav, 声道说明)。立体声比左右两路；5.1/7.1 只比 前左/前右/中置，不取低音声道。
    """
    wav = np.asarray(wav, dtype=np.float32)
    if wav.ndim == 1:
        return wav, "单声道"
    ch = wav.shape[1]
    if ch == 1:
        return wav[:, 0].copy(), "单声道"
    names = ["左声道", "右声道", "中置声道", "低音声道", "左后", "右后", "左环", "右环"]
    cand = list(range(min(ch, 3)))
    hop = max(1, int(0.02 * sr))
    nf = max(1, len(wav) // hop)
    scores = []
    for i in cand:
        x = wav[: nf * hop, i].reshape(nf, hop)
        rr = np.sqrt(np.mean(x * x, axis=1))
        mx = float(rr.max()) if len(rr) else 0.0
        thr = max(0.004, mx * 0.12)
        voiced = rr > thr
        if bool(np.any(voiced)):
            scores.append(float(np.sqrt(np.mean(rr[voiced] ** 2))))
        else:
            scores.append(float(np.sqrt(np.mean(rr * rr))))
    best = cand[int(np.argmax(scores))]
    desc = names[best] if best < len(names) else ("声道%d" % (best + 1))
    return wav[:, best].copy(), desc


def record_device(dev_name, seconds):
    """从指定输入设备录一段声音：立体声按两路录，再挑能量大的声道。返回 (wav, peak, rms, 声道)。"""
    idx = VcSession._find_device(dev_name, True)
    if idx is None:
        raise RuntimeError("找不到指定的录音输入设备：" + (dev_name or "（未选择）"))
    dev = sd.query_devices(idx)
    max_in = int(dev.get("max_input_channels", 1) or 1)
    chs = (2, 1) if max_in >= 2 else (1, 2)
    last = None
    stream = None
    sr = SR
    for ch in chs:
        for cand in _dev_sr_candidates(dev):
            try:
                stream = sd.InputStream(device=idx, samplerate=cand, channels=ch, dtype="float32")
                stream.start()
                sr = cand
                break
            except Exception as e:
                last = e
                stream = None
        if stream is not None:
            break
    if stream is None:
        raise RuntimeError("无法打开输入设备（%s）：%s" % (dev.get("name", ""), last))

    total = int(round(sr * seconds))
    chunks = []
    got = 0
    try:
        while got < total:
            data, _ = stream.read(min(4096, total - got))
            d2 = np.asarray(data, dtype=np.float32)
            if d2.ndim == 1:
                d2 = d2[:, None]
            chunks.append(d2.copy())
            got += len(d2)
    finally:
        try:
            stream.stop()
            stream.close()
        except Exception:
            pass

    wav_st = np.concatenate(chunks, axis=0) if chunks else np.zeros((0, 1), dtype=np.float32)
    if sr != SR and len(wav_st) > 0:
        target_n = total * SR // sr
        outs = []
        for c in range(wav_st.shape[1]):
            rs = _Resampler(sr, SR)
            out = rs.process(wav_st[:, c])
            while len(out) < target_n:
                extra = rs.process(np.zeros(64, dtype=np.float32))
                if len(extra) == 0:
                    break
                out = np.concatenate([out, extra])
            outs.append(out[:target_n])
        wav_st = np.stack(outs, axis=1)
    if len(wav_st) == 0:
        raise RuntimeError("没有录到声音")
    wav, ch_desc = _pick_channel(wav_st)
    peak = float(np.abs(wav).max()) if len(wav) else 0.0
    rms = float(np.sqrt(np.mean(wav * wav))) if len(wav) else 0.0
    if peak < 0.003:
        raise RuntimeError("抓取到的声音太小（峰值 %.4f），请确认对方声音来源有声音且音量足够" % peak)
    return wav, peak, rms, ch_desc


CALIB_USER_DIR = os.path.join(_ROOT, "数据", "校准")


def record_to_file(dev_name, seconds, save_dir=CALIB_USER_DIR):
    """校准用：从指定输入设备录一段本人标准文本并落盘。返回 (path, peak, rms)。"""
    wav, peak, rms, _ch = record_device(dev_name, seconds)
    os.makedirs(save_dir, exist_ok=True)
    path = os.path.join(save_dir, "本人录音_%s.wav" % time.strftime("%Y%m%d_%H%M%S"))
    _save_wav(path, wav)
    return path, peak, rms


def _save_wav(path, wav):
    """单声道 22050Hz 16bit wav 落盘，返回时长秒。"""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    pcm = (np.clip(np.asarray(wav, dtype=np.float32), -1.0, 1.0) * 32767.0).astype("<i2")
    import wave
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        wf.writeframes(pcm.tobytes())
    return float(len(pcm)) / SR


def _vad_segments(wav, sr=SR):
    """能量 VAD：按 350ms 静音断句，返回有声片段 [(start, end)] 样本下标，避开静音。"""
    n = len(wav)
    if n == 0:
        return []
    hop = int(0.02 * sr)
    nf = n // hop
    if nf < 3:
        return [(0, n)] if float(np.abs(wav).max()) >= 0.003 else []
    x = wav[:nf * hop].reshape(nf, hop)
    rms = np.sqrt(np.mean(x * x, axis=1))
    noise = float(np.percentile(rms, 20))
    peak_f = float(np.max(rms))
    thr = max(0.006, noise * 2.5, peak_f * 0.10)
    voiced = rms > thr
    # 60ms 多数表决平滑，压掉零星毛刺
    sm = voiced.copy()
    for i in range(1, nf - 1):
        sm[i] = (int(voiced[i - 1]) + int(voiced[i]) + int(voiced[i + 1])) >= 2
    segs = []
    i = 0
    gap_n = int(0.35 / 0.02)
    while i < nf:
        while i < nf and not sm[i]:
            i += 1
        if i >= nf:
            break
        start = i
        last = i
        j = i
        while j < nf:
            if sm[j]:
                last = j
            elif j - last >= gap_n:
                break
            j += 1
        s = start * hop
        e = min(n, (last + 1) * hop)
        if e - s >= int(0.40 * sr):
            segs.append((s, e))
        i = max(last + 1, j)

    # 长段切成 <= 1.6 秒，过短段并入前一段（短段可降低话轮交替/两人叠说混进同一段的概率）
    out = []
    max_len = int(1.6 * sr)
    for s, e in segs:
        L = e - s
        if L <= max_len:
            out.append((s, e))
        else:
            k = int(np.ceil(L / float(max_len)))
            step = L // k
            for t in range(k):
                a = s + t * step
                b = e if t == k - 1 else a + step
                out.append((a, b))
    merged = []
    for s, e in out:
        if merged and (e - s) < int(0.6 * sr) and (e - merged[-1][0]) <= max_len:
            merged[-1] = (merged[-1][0], e)
        else:
            merged.append((s, e))
    return merged


def _seg_embedding(engine, chunk):
    """用转换模型的参考编码器提取 1 秒级片段的音色嵌入（单位向量）。"""
    g = engine._se_from_array(np.asarray(chunk, dtype=np.float32)).reshape(-1)
    v = g.detach().float().cpu().numpy()
    nrm = float(np.linalg.norm(v))
    return v / nrm if nrm > 1e-9 else np.zeros_like(v)


def _cluster_embeddings(embs, durations, thr=0.52):
    """平均连接层次聚类（余弦相似度，按时长加权），返回各片段簇标签，0 为总时长最大的簇。"""
    k = len(embs)
    if k == 0:
        return []
    if k == 1:
        return [0]
    S = np.stack(embs)
    sim = S @ S.T
    w = np.asarray(durations, dtype=np.float64)
    clusters = [[i] for i in range(k)]

    def avg_sim(ca, cb):
        num = 0.0
        den = 0.0
        for a in ca:
            for b in cb:
                num += float(sim[a, b]) * w[a] * w[b]
                den += w[a] * w[b]
        return num / den if den > 0 else 0.0

    while len(clusters) > 1:
        best = -1.0
        bi, bj = 0, 1
        for i in range(len(clusters)):
            for j in range(i + 1, len(clusters)):
                s = avg_sim(clusters[i], clusters[j])
                if s > best:
                    best = s
                    bi, bj = i, j
        if best < thr:
            break
        clusters[bi] = clusters[bi] + clusters[bj]
        clusters.pop(bj)
    clusters.sort(key=lambda c: -sum(w[i] for i in c))
    labels = [0] * k
    for lab, c in enumerate(clusters):
        for i in c:
            labels[i] = lab
    return labels


def diarize_and_save(wav, engine, ts=None):
    """把整段抓取声音按说话人分开：只把同一个人的片段拼成一份 wav，多个说话人各存一份候选。

    返回按说话总时长降序的列表：[{idx,label,path,name,duration,speech,share}]，第 1 个为主说话人。
    """
    if ts is None:
        ts = time.strftime("%Y%m%d_%H%M%S")
    segs = _vad_segments(wav)
    if not segs:
        segs = [(0, len(wav))]
    embs, durs, valid = [], [], []
    for (s, e) in segs:
        try:
            v = _seg_embedding(engine, wav[s:e])
            if float(np.linalg.norm(v)) > 1e-6:
                embs.append(v)
                durs.append((e - s) / float(SR))
                valid.append((s, e))
        except Exception:
            continue
    if not valid:
        valid = segs
        labels = [0] * len(segs)
    else:
        labels = _cluster_embeddings(embs, durs)

    groups = {}
    for (s, e), lab in zip(valid, labels):
        groups.setdefault(lab, []).append((s, e))
    total_speech = float(sum((e - s) for (s, e) in valid)) / SR
    speakers = []
    fade = int(0.01 * SR)
    gap = np.zeros(int(0.12 * SR), dtype=np.float32)
    for lab, parts in groups.items():
        pieces = []
        for (s, e) in parts:
            c = np.asarray(wav[s:e], dtype=np.float32).copy()
            if len(c) > 2 * fade:
                c[:fade] *= np.linspace(0.0, 1.0, fade, dtype=np.float32)
                c[-fade:] *= np.linspace(1.0, 0.0, fade, dtype=np.float32)
            pieces.append(c)
            pieces.append(gap)
        one = np.concatenate(pieces[:-1]) if pieces else np.zeros(0, dtype=np.float32)
        if len(one) == 0:
            continue
        pk = float(np.abs(one).max())
        if pk > 1e-6:
            one = np.clip(one * (0.85 / pk), -1.0, 1.0)
        speech = sum((e - s) for (s, e) in parts) / float(SR)
        speakers.append({"wav": one, "speech": speech, "duration": float(len(one)) / SR})
    speakers.sort(key=lambda it: -it["speech"])

    os.makedirs(PEER_DIR, exist_ok=True)
    multi = len(speakers) > 1
    result = []
    for k, sp in enumerate(speakers):
        if multi:
            fname = "对方音色_%s_说话人%d.wav" % (ts, k + 1)
        else:
            fname = "对方音色_%s.wav" % ts
        path = os.path.join(PEER_DIR, fname)
        _save_wav(path, sp["wav"])
        result.append({
            "idx": k + 1,
            "label": "说话人%d" % (k + 1),
            "path": path,
            "name": fname,
            "duration": round(sp["duration"], 2),
            "speech": round(sp["speech"], 2),
            "share": round(sp["speech"] / total_speech, 3) if total_speech > 0 else 1.0,
        })
    return result


def capture_speaker(dev_name, seconds, engine):
    """抓取对方声音 → 按说话人分开 → 每个说话人单独存 wav，主说话人为第 1 个。"""
    wav, peak, rms, ch_desc = record_device(dev_name, seconds)
    speakers = diarize_and_save(wav, engine)
    if not speakers:
        raise RuntimeError("没有检测到有效人声")
    main_sp = speakers[0]
    return {
        "path": main_sp["path"], "name": main_sp["name"], "seconds": main_sp["duration"],
        "rms": round(rms, 4), "peak": round(peak, 4),
        "speakers_n": len(speakers), "speakers": speakers, "channel": ch_desc,
    }


def list_devices():
    inputs, outputs = [], []
    seen_in, seen_out = set(), set()
    for idx, d in enumerate(sd.query_devices()):
        name = _friendly_device_name(d["name"])
        if not name:
            continue
        item = {"idx": idx, "name": name}
        if d["max_input_channels"] > 0 and name not in seen_in:
            seen_in.add(name)
            inputs.append(item)
        if d["max_output_channels"] > 0 and name not in seen_out:
            seen_out.add(name)
            outputs.append(item)
    return inputs, outputs


def main():
    from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

    print("init dsp engine ...", flush=True)
    engine = DspEngine(_ROOT)
    print("dsp ready, device:", engine.device, flush=True)
    session = VcSession(engine)

    peer_holder = {"engine": None, "session": None, "captured": "", "captured_time": ""}
    peer_lock = threading.Lock()

    monitor_holder = {"engine": None, "session": None}
    monitor_lock = threading.Lock()

    def stop_monitor():
        with monitor_lock:
            old = monitor_holder.get("session")
            monitor_holder["session"] = None
        if old is not None:
            old.stop()

    def monitor_status():
        with monitor_lock:
            sess_m = monitor_holder.get("session")
        if sess_m is None:
            return {"running": False, "message": "", "source": "", "level_in": 0.0,
                    "level_out": 0.0, "infer_ms": ""}
        return sess_m.status()

    def peer_status():
        with peer_lock:
            sess_p = peer_holder.get("session")
            captured = peer_holder.get("captured", "")
            captured_time = peer_holder.get("captured_time", "")
        st = {"running": False, "message": "", "captured": captured,
              "captured_name": os.path.basename(captured) if captured else "",
              "captured_time": captured_time}
        if sess_p is not None:
            st.update(sess_p.status())
        return st

    class Handler(BaseHTTPRequestHandler):
        def log_message(self, *args):
            pass

        def _send(self, code, obj):
            body = json.dumps(obj, ensure_ascii=False).encode("utf-8")
            self.send_response(code)
            self.send_header("Content-Type", "application/json; charset=utf-8")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            self.wfile.write(body)

        def do_GET(self):
            if self.path.startswith("/health"):
                inputs, outputs = list_devices()
                self._send(200, {"ok": True, "sr": SR, "inputs": inputs, "outputs": outputs,
                                  "device": engine.device})
            elif self.path.startswith("/status"):
                self._send(200, session.status())
            elif self.path.startswith("/peer/status"):
                self._send(200, peer_status())
            elif self.path.startswith("/monitor/status"):
                self._send(200, monitor_status())
            elif self.path.startswith("/calibrate/list"):
                self._send(200, {"ok": True, "items": calibrate.list_delta(_ROOT)})
            else:
                self._send(404, {"ok": False})

        def do_POST(self):
            nonlocal session
            length = int(self.headers.get("Content-Length", 0) or 0)
            raw = self.rfile.read(length) if length else b"{}"
            try:
                cfg = json.loads(raw.decode("utf-8")) if raw else {}
            except Exception:
                cfg = {}
            if self.path.startswith("/refresh"):
                # 重新枚举音频设备（热插拔后新插的麦克风/耳机才能出现）；仅在未开流时由前端调用
                try:
                    sd._terminate()
                    sd._initialize()
                except Exception:
                    pass
                inputs, outputs = list_devices()
                self._send(200, {"ok": True, "inputs": inputs, "outputs": outputs})
            elif self.path.startswith("/peer/stop"):
                with peer_lock:
                    old = peer_holder.get("session")
                    peer_holder["session"] = None
                if old is not None:
                    old.stop()
                self._send(200, {"ok": True, "running": False})
            elif self.path.startswith("/monitor/stop"):
                stop_monitor()
                self._send(200, {"ok": True, "running": False})
            elif self.path.startswith("/monitor/start"):
                # 耳返测试与主变声/对方通道互斥：开启监听前先停掉另外两条通道
                try:
                    try:
                        session.stop()
                    except Exception:
                        pass
                    with peer_lock:
                        oldp = peer_holder.get("session")
                        peer_holder["session"] = None
                    if oldp is not None:
                        oldp.stop()
                    with monitor_lock:
                        if monitor_holder.get("engine") is None:
                            monitor_holder["engine"] = DspEngine(_ROOT)
                        sess_m = MonitorSession(monitor_holder["engine"])
                        sess_m.start(cfg)
                        monitor_holder["session"] = sess_m
                    self._send(200, {"ok": True, "running": True})
                except Exception as e:
                    stop_monitor()
                    self._send(500, {"ok": False, "message": str(e)})
            elif self.path.startswith("/calibrate/record"):
                try:
                    raw_sec = cfg.get("seconds", 6.0)
                    try:
                        seconds = float(raw_sec)
                    except Exception:
                        raise RuntimeError("录音时长无效，请输入 2–20 秒之间的数字")
                    if seconds < 2.0 or seconds > 20.0:
                        raise RuntimeError("录音时长需在 2–20 秒之间")
                    path, peak, rms = record_to_file(str(cfg.get("input", "")), seconds)
                    self._send(200, {"ok": True, "path": path, "peak": round(peak, 4),
                                     "rms": round(rms, 4)})
                except Exception as e:
                    self._send(500, {"ok": False, "message": str(e)})
            elif self.path.startswith("/calibrate/detect"):
                # 选定装载器文件夹后自动发现可用槽位（地址/模型/密钥本地推导，不手填）
                try:
                    import loader_discovery
                    d = loader_discovery.discover(_resolve_loader_dir(cfg.get("loader_dir", "")))
                    if d.get("target"):
                        d["target"].pop("api_key", None)
                    for c in d.get("candidates", []):
                        c.pop("api_key", None)
                    self._send(200, d)
                except Exception as e:
                    self._send(500, {"ok": False, "message": str(e)})
            elif self.path.startswith("/calibrate/info"):
                # 目标素材时长（秒），供界面自动把「朗读时长」设成与目标片段一致
                try:
                    target_path = str(cfg.get("target_path", ""))
                    if not target_path or not os.path.isfile(target_path):
                        raise RuntimeError("模版音色录音不存在")
                    wav = calibrate.read_audio(target_path)
                    self._send(200, {"ok": True, "duration": round(len(wav) / float(SR), 2)})
                except Exception as e:
                    self._send(500, {"ok": False, "message": str(e)})
            elif self.path.startswith("/calibrate/transcribe"):
                # 目标音色录音 → 中文稿：接同版本目录的模型装载器 ASR 槽位。
                # 目标说中文时结果即可直接作为朗读稿；界面允许手动修改。
                try:
                    target_path = str(cfg.get("target_path", ""))
                    if not target_path or not os.path.isfile(target_path):
                        raise RuntimeError("模版音色录音不存在")
                    loader_dir = _resolve_loader_dir(cfg.get("loader_dir", ""))
                    if not loader_dir or not os.path.isdir(loader_dir):
                        raise RuntimeError("未找到模型装载器目录（应位于软件同级的「模型装载器」文件夹）")
                    slot_idx = cfg.get("slot_idx", None)
                    clip_start = float(cfg.get("clip_start", 0) or 0)
                    clip_sec = float(cfg.get("clip_sec", 0) or 0)
                    wav = _read_clip(target_path, clip_start, clip_sec)
                    if not len(wav):
                        raise RuntimeError("目标片段为空，请检查片段秒数")
                    asr_path = target_path
                    tmp_path = None
                    if clip_start > 0 or clip_sec > 0:
                        tmp_path = _write_temp_wav(wav)
                        asr_path = tmp_path
                    try:
                        t = transcriber.Transcriber.from_loader_dir(loader_dir, slot_idx=slot_idx, timeout=40.0)
                        text = t.transcribe(asr_path)
                        err = t.last_error
                    finally:
                        if tmp_path:
                            try:
                                os.unlink(tmp_path)
                            except OSError:
                                pass
                    self._send(200, {"ok": True, "text": text, "error": err,
                                     "loader_dir": loader_dir,
                                     "duration": round(len(wav) / float(SR), 2),
                                     "clip_sec": round(clip_sec, 2)})
                except Exception as e:
                    self._send(500, {"ok": False, "message": str(e)})
            elif self.path.startswith("/calibrate/run"):
                try:
                    target_path = str(cfg.get("target_path", ""))
                    user_path = str(cfg.get("user_path", ""))
                    if not target_path or not os.path.isfile(target_path):
                        raise RuntimeError("模版音色录音不存在")
                    if not user_path or not os.path.isfile(user_path):
                        raise RuntimeError("本人录音不存在，请先录制标准文本")
                    # 中文稿：界面已生成/编辑时直接带入（同一篇稿子），不再重复跑 ASR；
                    # 没带稿子时才回落转写。转写失败不阻断偏差计算。
                    target_text = str(cfg.get("target_text", "") or cfg.get("script_text", "") or "")
                    user_text = str(cfg.get("user_text", "") or "")
                    clip_start = float(cfg.get("clip_start", 0) or 0)
                    clip_sec = float(cfg.get("clip_sec", 0) or 0)
                    loader_dir = _resolve_loader_dir(cfg.get("loader_dir", ""))
                    transcribe_error = ""
                    tgt_wav = _read_clip(target_path, clip_start, clip_sec)
                    if not len(tgt_wav):
                        raise RuntimeError("目标片段为空，请检查片段秒数")
                    user_wav = calibrate.read_audio(user_path)
                    if target_text:
                        if not user_text:
                            user_text = target_text
                    elif loader_dir and os.path.isdir(loader_dir):
                        slot_idx = cfg.get("slot_idx", None)
                        asr_path = target_path
                        tmp_path = None
                        if clip_start > 0 or clip_sec > 0:
                            tmp_path = _write_temp_wav(tgt_wav)
                            asr_path = tmp_path
                        try:
                            t = transcriber.Transcriber.from_loader_dir(loader_dir, slot_idx=slot_idx, timeout=40.0)
                            target_text = t.transcribe(asr_path)
                            user_text = t.transcribe(user_path)
                            transcribe_error = t.last_error
                        finally:
                            if tmp_path:
                                try:
                                    os.unlink(tmp_path)
                                except OSError:
                                    pass
                    else:
                        tr = cfg.get("transcriber", {}) or {}
                        t = transcriber.Transcriber(
                            base_url=tr.get("base_url", transcriber.DEFAULT_BASE),
                            model=tr.get("model", ""),
                            api_key=tr.get("api_key", ""))
                        target_text = t.transcribe(target_path)
                        user_text = t.transcribe(user_path)
                        transcribe_error = t.last_error
                    params = calibrate.compute_delta(
                        tgt_wav, user_wav,
                        target_name=os.path.basename(target_path),
                        user_name=os.path.basename(user_path),
                        target_text=target_text, user_text=user_text)
                    save_name = str(cfg.get("name", ""))
                    out_path = calibrate.save_delta(params, _ROOT, save_name)
                    ft = params["features"]["target"]
                    fu = params["features"]["user"]
                    warns = (params.get("quality") or {}).get("warnings") or []
                    self._send(200, {"ok": True, "path": out_path,
                                     "name": os.path.basename(out_path),
                                     "delta": params["delta"],
                                     "formant_map": params.get("formant_map"),
                                     "target_text": target_text,
                                     "user_text": user_text,
                                     "clip_sec": round(clip_sec, 2),
                                     "target_f0": round(float(ft.get("f0_hz", 0.0)), 1),
                                     "user_f0": round(float(fu.get("f0_hz", 0.0)), 1),
                                     "target_f1": round(float(ft.get("f1_hz", 0.0)), 1),
                                     "user_f1": round(float(fu.get("f1_hz", 0.0)), 1),
                                     "target_f2": round(float(ft.get("f2_hz", 0.0)), 1),
                                     "user_f2": round(float(fu.get("f2_hz", 0.0)), 1),
                                     "warning": str(warns[0]) if warns else "",
                                     "transcribe_error": transcribe_error})
                except Exception as e:
                    self._send(500, {"ok": False, "message": str(e)})
            elif self.path.startswith("/peer/capture"):
                try:
                    try:
                        seconds = float(cfg.get("seconds", 4.0))
                    except Exception:
                        seconds = 4.0
                    seconds = max(1.0, min(seconds, 15.0))
                    was_running = False
                    with peer_lock:
                        old = peer_holder.get("session")
                        if old is not None and old.running:
                            old.stop()
                            was_running = True
                    res = capture_speaker(str(cfg.get("input", "")), seconds, engine)
                    with peer_lock:
                        peer_holder["captured"] = res["path"]
                        peer_holder["captured_time"] = time.strftime("%Y-%m-%d %H:%M:%S")
                    self._send(200, {"ok": True, "path": res["path"], "name": res["name"],
                                     "seconds": round(res["seconds"], 2), "rms": res["rms"],
                                     "peak": res["peak"], "was_running": was_running,
                                     "speakers_n": res["speakers_n"], "speakers": res["speakers"],
                                     "channel": res.get("channel", "")})
                except Exception as e:
                    self._send(500, {"ok": False, "message": str(e)})
            elif self.path.startswith("/peer/start"):
                try:
                    stop_monitor()
                    with peer_lock:
                        old = peer_holder.get("session")
                        if old is not None:
                            old.stop()
                            peer_holder["session"] = None
                        if peer_holder.get("engine") is None:
                            peer_holder["engine"] = DspEngine(_ROOT)
                        sess_p = PeerSession(peer_holder["engine"])
                        sess_p.start(cfg)
                        peer_holder["session"] = sess_p
                    self._send(200, {"ok": True, "running": True})
                except Exception as e:
                    with peer_lock:
                        cur = peer_holder.get("session")
                    if cur is not None:
                        cur.stop()
                    self._send(500, {"ok": False, "message": str(e)})
            elif self.path.startswith("/shutdown"):
                # 停止所有通道并退出本进程；界面在虚拟声卡改名后用它重启引擎以重新枚举设备名
                try:
                    session.stop()
                except Exception:
                    pass
                try:
                    stop_monitor()
                except Exception:
                    pass
                try:
                    with peer_lock:
                        oldp = peer_holder.get("session")
                        peer_holder["session"] = None
                    if oldp is not None:
                        oldp.stop()
                except Exception:
                    pass
                self._send(200, {"ok": True, "message": "shutting down"})
                threading.Timer(0.3, lambda: os._exit(0)).start()
            elif self.path.startswith("/stop"):
                session.stop()
                self._send(200, {"ok": True, "running": False})
            elif self.path.startswith("/start"):
                try:
                    stop_monitor()
                    want = str(cfg.get("engine", "dsp") or "dsp").lower()
                    if want == "meanvc2":
                        if not isinstance(session, MeanVC2Session):
                            try:
                                session.stop()
                            except Exception:
                                pass
                            session = MeanVC2Session()
                    else:
                        if isinstance(session, MeanVC2Session):
                            try:
                                session.stop()
                            except Exception:
                                pass
                            session = VcSession(engine)
                    session.start(cfg)
                    self._send(200, {"ok": True, "running": True, "engine": want})
                except Exception as e:
                    session.stop()
                    self._send(500, {"ok": False, "message": str(e)})
            elif self.path.startswith("/reference"):
                try:
                    if not isinstance(session, MeanVC2Session):
                        raise RuntimeError("当前不是 MeanVC2 引擎")
                    if not session.running:
                        raise RuntimeError("MeanVC2 尚未运行")
                    ms = session.switch_reference(cfg.get("ref_path", ""))
                    self._send(200, {"ok": True, "spk_ms": round(ms, 1), "ref": os.path.basename(session.ref_path)})
                except Exception as e:
                    self._send(500, {"ok": False, "message": str(e)})
            else:
                self._send(404, {"ok": False})

    class _NoReuseServer(ThreadingHTTPServer):
        # 关闭端口复用，避免第二个实例在旧进程未释放时抢占同一 1240
        allow_reuse_address = False

    httpd = _NoReuseServer((HOST, PORT), Handler)
    print(f"vc server on http://{HOST}:{PORT}", flush=True)
    httpd.serve_forever()


if __name__ == "__main__":
    main()
