# -*- coding: utf-8 -*-
"""
实时 DSP 引擎（纯 numpy，无 VC / 神经转换模型）。

低延迟版本：
  - 与 vc_server 的小分块（默认 0.10s、重叠 0.02s）配合；
  - 每块内部用短帧 STFT 处理，不再攒 1 秒大块；
  - 套用离线校准存下的全局差值（f0_ratio / f1_ratio / f2_ratio /
    sc_delta_hz / tilt_delta / gain_db）：
      增益补偿 → 音高(基频)移位 → 共振峰包络(F1/F2 残差)校正
      → 频谱亮度/倾斜 EQ → 软限幅
  - 保留本人节奏、语气与情绪；不在线转文字、不跑转换模型。

关于共振峰：
  音高用重采样式移位，会连带把共振峰按 f0_ratio 一起移动；
  因此这里施加的是「残差」= f1_ratio / f0_ratio、f2_ratio / f0_ratio，
  只把共振峰拉回校准目标值，避免二次过度移动。F1/F2 用倒谱平滑估计
  谱包络后做分频段映射（800Hz 以下按 F1，1800Hz 以上按 F2，中间平滑过渡）。
"""
import os
import numpy as np

import calibrate

SR = 22050
NFFT = 1024
HOP = 128

# 音高/共振峰限幅（校准 delta 已限幅，这里再兜底一次）
F0_MIN, F0_MAX = 0.55, 2.00
FORMANT_MIN, FORMANT_MAX = 0.70, 1.45
FORMANT_DEADBAND = 0.02
CEPS_LIFTER = 48


def _stft(x, nfft=NFFT, hop=HOP):
    """居中 STFT：两端反射补 NFFT/2，保证输出与输入等长、块边缘不丢样本。"""
    win = np.hanning(nfft).astype(np.float32)
    x = np.asarray(x, dtype=np.float32)
    n = len(x)
    pad = nfft // 2
    if n > pad:
        xp = np.pad(x, (pad, pad), mode="reflect")
    else:
        xp = np.pad(x, (pad, pad), mode="constant")
    if len(xp) < nfft:
        xp = np.pad(xp, (0, nfft - len(xp)))
    nf = 1 + (len(xp) - nfft) // hop
    frames = np.empty((nf, nfft), dtype=np.float32)
    for i in range(nf):
        frames[i] = xp[i * hop:i * hop + nfft] * win
    spec = np.fft.rfft(frames, nfft)
    return spec, win, pad


def _istft(spec, win, hop=HOP, n=None, pad=0):
    frames = np.fft.irfft(spec, NFFT)
    n_frames = frames.shape[0]
    out_len = (n_frames - 1) * hop + NFFT
    out = np.zeros(out_len, dtype=np.float32)
    wsum = np.zeros(out_len, dtype=np.float32)
    for i in range(n_frames):
        out[i * hop:i * hop + NFFT] += frames[i] * win
        wsum[i * hop:i * hop + NFFT] += win * win
    wsum[wsum < 1e-9] = 1.0
    out = out / wsum
    if n is not None:
        out = out[pad:pad + n]
        if len(out) < n:
            out = np.concatenate([out, np.zeros(n - len(out), dtype=np.float32)])
    return out


def _princarg(x):
    return (x + np.pi) % (2.0 * np.pi) - np.pi


def _pitch_shift(x, ratio, nfft=1024, hop=256):
    """相位声码器变调：先按 ratio 做时间拉伸（保音高），再重采样回原长（音高 ×ratio）。

    旧“颗粒 OLA”在 0.10s 分块下实测把 130Hz 的 1.8 倍变调只做到约 200Hz，
    个别比例甚至反向；相位声码器对 130Hz 正弦 0.7–2.0 倍实测基本线性。
    """
    x = np.asarray(x, dtype=np.float32)
    n = len(x)
    if abs(ratio - 1.0) < 1e-3 or n == 0:
        return x.copy()
    win = np.hanning(nfft).astype(np.float32)
    pad = nfft // 2
    xp = np.pad(x, (pad, pad), mode="reflect") if n > pad else np.pad(x, (pad, pad), mode="constant")
    if len(xp) < nfft:
        xp = np.pad(xp, (0, nfft - len(xp)))
    nf = 1 + (len(xp) - nfft) // hop
    syn_hop = max(1, int(round(hop * ratio)))
    out = np.zeros((nf - 1) * syn_hop + nfft, dtype=np.float32)
    wsum = np.zeros_like(out)
    prev = None
    fi = np.arange(nfft // 2 + 1)
    expected = 2.0 * np.pi * hop * fi / nfft
    for i in range(nf):
        fr = xp[i * hop:i * hop + nfft] * win
        spec = np.fft.rfft(fr, nfft)
        mag = np.abs(spec)
        ph = np.angle(spec)
        if prev is None:
            sp = ph.copy()
        else:
            delta = _princarg(ph - prev - expected)
            sp = sp + (expected + delta) * ratio
        prev = ph
        syn = np.fft.irfft(mag * np.exp(1j * sp), nfft).astype(np.float32)
        pos = i * syn_hop
        if pos + nfft > len(out):
            break
        out[pos:pos + nfft] += syn * win
        wsum[pos:pos + nfft] += win * win
    mask = wsum > 1e-6
    out[mask] /= wsum[mask]
    trim = nfft // 2
    core = out[trim:len(out) - trim] if len(out) > 2 * trim else out
    if len(core) < 2:
        return np.resize(x, n).astype(np.float32)
    idx = np.linspace(0.0, len(core) - 1.0, n)
    y = np.interp(idx, np.arange(len(core)), core).astype(np.float32)
    if len(y) < n:
        y = np.concatenate([y, np.zeros(n - len(y), dtype=np.float32)])
    return y[:n]


def _warp_formant_envelope(mag, r1, r2, freqs, fm=None):
    """估计谱包络并按 F1/F2 残差比例做分频段映射；只改幅度谱，保留相位。"""
    if abs(r1 - 1.0) < 1e-3 and abs(r2 - 1.0) < 1e-3:
        return mag
    nbins = mag.shape[1]
    logmag = np.log(mag + 1e-7)
    # 倒谱平滑：保留低倒频率（谱包络），去掉高倒频率（谐波细节）
    cep = np.fft.irfft(logmag, n=NFFT, axis=1)
    if CEPS_LIFTER * 2 < NFFT:
        cep[:, CEPS_LIFTER:NFFT - CEPS_LIFTER + 1] = 0.0
    env = np.exp(np.fft.rfft(cep, axis=1).real).astype(np.float32)
    env = np.maximum(env, 1e-6)

    nyq = SR / 2.0
    if fm is not None:
        # 有校准锚点：新位置 dst1/dst2 处取旧包络 src1/src2；
        # 0→0、Nyquist→Nyquist 之间分段线性，保证峰位准确。
        xp = [0.0, fm["dst_f1"], fm["dst_f2"], nyq]
        fp = [0.0, fm["src_f1"], fm["src_f2"], nyq]
        src_freq = np.interp(freqs, xp, fp)
    else:
        # 无锚点兜底：按 r1/r2 比值分段映射，800–1800Hz 平滑过渡
        ratio = r1 + (r2 - r1) * np.clip((freqs - 800.0) / 1000.0, 0.0, 1.0)
        src_freq = freqs / np.maximum(ratio, 0.2)
    src_bin = np.clip(src_freq / (SR / 2.0) * (NFFT // 2), 0.0, nbins - 1.0)
    xp = np.arange(nbins, dtype=np.float32)
    warped = np.empty_like(env)
    for i in range(env.shape[0]):
        warped[i] = np.interp(src_bin, xp, env[i], left=env[i, 0], right=env[i, -1])
    gain = np.clip(warped / env, 0.18, 5.5)
    # 频轴轻平滑，避免逐 bin 增益毛刺
    if nbins >= 5:
        kernel = np.array([1.0, 2.0, 3.0, 2.0, 1.0], dtype=np.float32) / 9.0
        gain = np.apply_along_axis(lambda g: np.convolve(g, kernel, mode="same"), 1, gain)
        gain = np.clip(gain, 0.18, 5.5)
    return mag * gain


def _clamp(v, lo, hi):
    try:
        v = float(v)
    except Exception:
        return lo if lo > 0 else 0.0
    if not np.isfinite(v):
        return lo if lo > 0 else 0.0
    return float(min(hi, max(lo, v)))


def _dsp_params(d, has_formant=True, formant_map=None):
    """从 delta 里算出实际要套用的参数；共振峰用「残差」避免与音高移位重复。"""
    f0 = _clamp(d.get("f0_ratio", 1.0), F0_MIN, F0_MAX)
    sc = _clamp(d.get("sc_delta_hz", 0.0), -800.0, 800.0)
    tilt = _clamp(d.get("tilt_delta", 0.0), -2.0, 2.0)
    gain = _clamp(d.get("gain_db", 0.0), -6.0, 6.0)
    r1 = r2 = 1.0
    if has_formant:
        f1 = _clamp(d.get("f1_ratio", 1.0), 0.70, 1.40)
        f2 = _clamp(d.get("f2_ratio", 1.0), 0.70, 1.40)
        r1 = _clamp(f1 / f0, FORMANT_MIN, FORMANT_MAX)
        r2 = _clamp(f2 / f0, FORMANT_MIN, FORMANT_MAX)
        if abs(r1 - 1.0) < FORMANT_DEADBAND:
            r1 = 1.0
        if abs(r2 - 1.0) < FORMANT_DEADBAND:
            r2 = 1.0
    fm = None
    if has_formant and isinstance(formant_map, dict):
        try:
            s1, d1 = float(formant_map.get("src_f1_hz")), float(formant_map.get("dst_f1_hz"))
            s2, d2 = float(formant_map.get("src_f2_hz")), float(formant_map.get("dst_f2_hz"))
            if (np.isfinite(s1) and np.isfinite(s2) and np.isfinite(d1) and np.isfinite(d2)
                    and 120.0 <= d1 < d2 <= 3600.0 and 120.0 <= s1 < s2 <= 3800.0):
                fm = {"src_f1": s1, "dst_f1": d1, "src_f2": s2, "dst_f2": d2}
        except Exception:
            fm = None
    return {"f0": f0, "r1": r1, "r2": r2, "sc": sc, "tilt": tilt, "gain": gain, "fm": fm}


class DspEngine:
    """与旧 VcEngine 同构接口：load_reference / convert_array。"""

    def __init__(self, calib_root):
        self.calib_root = calib_root
        self.delta = calibrate.load_delta("")  # 中性参数
        self._formant_map = None
        self._ref_name = ""
        self.device = "dsp-numpy"

    @staticmethod
    def _read_formant_map(path):
        if not path or not os.path.isfile(path) or not path.lower().endswith(".json"):
            return None
        try:
            import json
            with open(path, "r", encoding="utf-8") as f:
                obj = json.load(f)
            fm = obj.get("formant_map") if isinstance(obj, dict) else None
            return fm if isinstance(fm, dict) else None
        except Exception:
            return None

    def load_reference(self, path):
        """兼容旧调用：path 为偏差参数 JSON 时加载偏差；为 wav 时忽略（实时不读模版声波）。"""
        if not path:
            self.delta = calibrate.load_delta("")
            self._formant_map = None
            self._ref_name = ""
            return self._ref_name
        if path.lower().endswith(".json"):
            self.delta = calibrate.load_delta(path)
            self._formant_map = self._read_formant_map(path)
            self._ref_name = os.path.basename(path)
        else:
            # 仅选了模版 wav、尚未校准：中性直通，等挂偏差参数后再套用
            self.delta = calibrate.load_delta("")
            self._formant_map = None
            self._ref_name = os.path.basename(path)
        return self._ref_name

    def load_delta_file(self, path):
        self.delta = calibrate.load_delta(path)
        self._formant_map = self._read_formant_map(path)
        self._ref_name = os.path.basename(path) if path else ""

    def is_neutral(self):
        """未校准 / 差值全中性时返回 True，调用方可走直通并跳过分块 DSP。"""
        p = _dsp_params(self.delta, formant_map=self._formant_map)
        return (abs(p["f0"] - 1.0) < 1e-6
                and abs(p["r1"] - 1.0) < 1e-6
                and abs(p["r2"] - 1.0) < 1e-6
                and abs(p["sc"]) < 1e-6
                and abs(p["tilt"]) < 1e-6
                and abs(p["gain"]) < 1e-6)

    def convert_array(self, src, tau=0.3):
        src = np.asarray(src, dtype=np.float32)
        if src.ndim > 1:
            # 立体声/多声道：通道数更少的那一维视为声道，按声道平均下混为单声道
            ch_axis = 0 if src.shape[0] < src.shape[1] else 1
            src = src.mean(axis=ch_axis)
        src = np.asarray(src, dtype=np.float32)
        if src.size:
            bad = ~np.isfinite(src)
            if np.any(bad):
                src = src.copy()
                src[bad] = 0.0
        if len(src) == 0:
            return src

        # 中性参数：直通，跳过音高移位与 STFT，避免无谓处理与损伤。
        if self.is_neutral():
            return np.clip(src, -1.0, 1.0).astype(np.float32)

        p = _dsp_params(self.delta, formant_map=self._formant_map)

        # 1) 音高移位（基频比例）
        y = _pitch_shift(src, p["f0"])
        if len(y) < len(src):
            y = np.concatenate([y, np.zeros(len(src) - len(y), dtype=np.float32)])
        elif len(y) > len(src):
            y = y[:len(src)]

        # 2) STFT：共振峰残差校正 + 频谱亮度/倾斜 EQ
        spec, win, pad = _stft(y)
        mag = np.abs(spec)
        phase = np.angle(spec)
        freqs = np.fft.rfftfreq(NFFT, 1.0 / SR)

        if abs(p["r1"] - 1.0) >= 1e-6 or abs(p["r2"] - 1.0) >= 1e-6:
            mag = _warp_formant_envelope(mag, p["r1"], p["r2"], freqs, p.get("fm"))

        shelf_db = np.clip(p["sc"] / 250.0, -3.0, 3.0)
        tilt_db = np.clip(p["tilt"] * 400.0, -3.0, 3.0)
        # 高频 shelf 从 2kHz 起平滑抬升；tilt 沿频率线性倾斜
        high = np.clip((freqs - 2000.0) / 3000.0, 0.0, 1.0)
        tilt_f = (freqs / (SR / 2.0)) - 0.5
        db = shelf_db * high + tilt_db * tilt_f
        gain_curve = 10.0 ** (db / 20.0)
        # 沿频轴平滑，避免逐 bin 峰谷失真
        kernel = np.ones(5) / 5.0
        gain_curve = np.convolve(gain_curve, kernel, mode="same")
        mag = mag * gain_curve[None, :]

        spec = mag * np.exp(1j * phase)
        y = _istft(spec, win, HOP, n=len(src), pad=pad)
        # 尾部兜底对齐
        if len(y) < len(src):
            y = np.concatenate([y, np.zeros(len(src) - len(y), dtype=np.float32)])
        elif len(y) > len(src):
            y = y[:len(src)]

        # 3) 增益补偿（目标与本人音量差）
        lin = 10.0 ** (p["gain"] / 20.0)
        y = y * lin

        # 4) 软限幅；兜底清洗 NaN/Inf，避免坏样本透传到输出
        y = np.tanh(y)
        if not np.all(np.isfinite(y)):
            y = np.zeros_like(y)
        return np.clip(y, -1.0, 1.0).astype(np.float32)
