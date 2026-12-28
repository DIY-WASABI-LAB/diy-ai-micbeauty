# -*- coding: utf-8 -*-
"""
纯 numpy 声学特征提取（校准与实时 DSP 共用，不依赖 VC / 神经转换模型）。

所有输入为 22050Hz 单声道 float32 波形；特征只取「全局均值/中位」这类标量，
不做逐字偏移表。
"""
import numpy as np

SR = 22050


def frame_signal(wav, sr=SR, frame_ms=30.0, hop_ms=10.0):
    """分帧加 Hann 窗。返回 (frames[帧, 帧长], 帧长, 帧移)。"""
    wav = np.asarray(wav, dtype=np.float32)
    if len(wav) == 0:
        return np.zeros((0, 0), dtype=np.float32), 0, 0
    fl = max(1, int(round(sr * frame_ms / 1000.0)))
    hl = max(1, int(round(sr * hop_ms / 1000.0)))
    win = np.hanning(fl).astype(np.float32)
    if len(wav) < fl:
        pad = np.zeros(fl - len(wav), dtype=np.float32)
        wav = np.concatenate([wav, pad])
    n = 1 + (len(wav) - fl) // hl
    frames = np.empty((n, fl), dtype=np.float32)
    for i in range(n):
        frames[i] = wav[i * hl:i * hl + fl] * win
    return frames, fl, hl


def f0_autocorr(frame, sr=SR, fmin=70.0, fmax=420.0):
    """基频估计：归一化自相关 + 倍周期(低八度)校正。

    旧版直接取 [55..275] lag 的最大峰；很多帧会把 2x/3x 谐波当成基频
    （用户男声 128Hz 被读成 400Hz），导致校准把音高往反方向拉。
    现在只取真正的局部峰，并优先选「加长 2x/3x 后仍接近最强峰」的 lag。
    返回 (f0_hz, 置信度)；清音/不可信时 f0=0。
    """
    seg = np.asarray(frame, dtype=np.float64)
    seg = seg - seg.mean()
    ac = np.correlate(seg, seg, mode="full")[len(seg) - 1:]
    if ac[0] <= 1e-9:
        return 0.0, 0.0
    ac = ac / ac[0]
    lo = max(2, int(round(sr / fmax)))
    hi = min(int(round(sr / fmin)), len(ac) - 2)
    if lo >= hi:
        return 0.0, 0.0
    peaks = []
    for lag in range(lo, hi + 1):
        if ac[lag] > ac[lag - 1] and ac[lag] >= ac[lag + 1] and ac[lag] > 0.30:
            peaks.append((lag, float(ac[lag])))
    if not peaks:
        return 0.0, 0.0
    best = max(peaks, key=lambda x: x[1])
    lag, conf = best
    # 低八度校正：真基频在 2x/3x lag 处也会有接近最强峰的相关峰
    for mult in (2, 3):
        l2 = lag * mult
        if l2 > hi:
            break
        vals = [ac[t] for t in range(max(lo, l2 - 2), min(hi, l2 + 2) + 1)]
        if vals and max(vals) >= 0.78 * conf:
            lag = l2
            conf = float(max(vals))
    return float(sr / lag), float(conf)


def _lpc_order(sr):
    return min(20, max(6, int(2 + sr / 1000.0)))


def lpc_coeffs(signal, order):
    """Levinson-Durbin 解 LPC 系数 a[0..p]，a[0]=1。"""
    x = np.asarray(signal, dtype=np.float64)
    n = len(x)
    if n <= order:
        order = max(1, n - 1)
    r = np.correlate(x, x, "full")[n - 1:]
    r = r[:order + 1]
    if r[0] <= 1e-12:
        return np.array([1.0] + [0.0] * order)
    # 标准 Levinson-Durbin；旧实现符号与累加方向不对，导致 k>1、e 变负，
    # 从第 4 阶起系数全 0，np.roots 全是 0，F1/F2 几乎永远拿不到（校准共振峰因此失真）。
    a = np.zeros(order + 1)
    a[0] = 1.0
    e = r[0]
    for i in range(1, order + 1):
        acc = r[i]
        for j in range(1, i):
            acc += a[j] * r[i - j]
        if e <= 1e-12:
            k = 0.0
        else:
            k = -acc / e
        if abs(k) >= 0.999:
            k = 0.999 if k > 0 else -0.999
        a_new = a.copy()
        for j in range(1, i):
            a_new[j] = a[j] + k * a[i - j]
        a_new[i] = k
        a = a_new
        e *= (1.0 - k * k)
    return a


def formants_from_lpc(frame, sr=SR):
    """LPC 包络峰取 F1/F2；比“求根+带宽过滤”稳（老实现求根几乎全失效）。

    Levinson 系数修复后，用 1/|A(e^jw)| 的包络找峰：
      F1 取 200–1100Hz 最大峰；F2 取 F1+250Hz 以上、900–3300Hz 的最大峰。
    返回 (f1_hz, f2_hz)；失败返回 (nan, nan)。
    """
    seg = np.asarray(frame, dtype=np.float64)
    seg = seg - seg.mean()
    if len(seg) > 1:
        seg = np.concatenate([[seg[0]], seg[1:] - 0.97 * seg[:-1]])
    order = _lpc_order(sr)
    a = lpc_coeffs(seg, order)
    nfft = 1024
    w = np.linspace(0.0, np.pi, nfft // 2 + 1)
    A = np.zeros(len(w), dtype=np.complex128)
    for k, c in enumerate(a):
        A += c * np.exp(-1j * k * w)
    env = 1.0 / (np.abs(A) + 1e-6)
    k = 9
    env = np.convolve(env, np.ones(k) / k, mode="same")
    freqs = w * sr / (2.0 * np.pi)

    def peak(lo, hi):
        idx = np.where((freqs >= lo) & (freqs <= hi))[0]
        if len(idx) == 0:
            return float("nan")
        return float(freqs[idx[np.argmax(env[idx])]])

    f1 = peak(200.0, 1100.0)
    if not np.isfinite(f1):
        return float("nan"), float("nan")
    # F2 上限 2400：再高会把高频噪声/齿音当 F2（实测用户 F2 曾被读成 3014Hz）
    f2 = peak(max(f1 + 250.0, 900.0), 2400.0)
    return f1, f2


def frame_spectrum(frame, sr=SR, nfft=1024):
    """返回 (幅度谱, 频率轴)。"""
    seg = np.asarray(frame, dtype=np.float64)
    if len(seg) < nfft:
        seg = np.concatenate([seg, np.zeros(nfft - len(seg))])
    win = np.hanning(len(seg))
    win = win / (np.sum(win) + 1e-12)
    mag = np.abs(np.fft.rfft(seg * win, nfft))
    freqs = np.fft.rfftfreq(nfft, 1.0 / sr)
    return mag, freqs


def spectral_centroid(mag, freqs):
    den = float(mag.sum())
    if den <= 1e-12:
        return float("nan")
    return float((freqs * mag).sum() / den)


def spectral_tilt(mag, freqs):
    """幅度谱对频率做线性回归的斜率（dB/Hz 量级近似）。"""
    den = mag.sum()
    if den <= 1e-12:
        return float("nan")
    m = mag / den
    x = freqs
    xm = x.mean()
    ym = m.mean()
    cov = float(((x - xm) * (m - ym)).sum())
    var = float(((x - xm) ** 2).sum())
    if var <= 1e-12:
        return float("nan")
    return cov / var


def frame_rms_db(frame):
    x = np.asarray(frame, dtype=np.float64)
    rms = float(np.sqrt(np.mean(x * x)))
    if rms <= 1e-6:
        return -120.0
    return float(20.0 * np.log10(rms))


def extract_features(wav, sr=SR, voiced_only=True):
    """整段波形 → 各特征的 voiced 帧统计。

    改进（v3.8.2）：
      - 先用能量门限选「说话帧」（默认取能量前 30%），避免把房间噪声/静音帧的
        400Hz 伪峰算进基频中位数；
      - F0 用带低八度校正的自相关；F1/F2/亮度等用说话帧统计；
      - 返回 voiced_frames = 有效基频帧数（用于校准质量提示）。
    """
    wav = np.asarray(wav, dtype=np.float32)
    if wav.size:
        bad = ~np.isfinite(wav)
        if np.any(bad):
            wav = wav.copy()
            wav[bad] = 0.0
    frames, fl, hl = frame_signal(wav, sr)
    total = len(frames)
    recs = []
    for fr in frames:
        f0, conf = f0_autocorr(fr, sr)
        rms_db = frame_rms_db(fr)
        mag, freqs = frame_spectrum(fr, sr)
        sc = spectral_centroid(mag, freqs)
        tilt = spectral_tilt(mag, freqs)
        f1, f2 = formants_from_lpc(fr, sr)
        recs.append({"f0": f0, "conf": conf, "rms": rms_db, "f1": f1, "f2": f2,
                     "sc": sc, "tilt": tilt})

    def pick(thr, conf_min):
        return [r for r in recs if r["rms"] >= thr and r["f0"] > 0 and r["conf"] >= conf_min]

    rms_all = [r["rms"] for r in recs if np.isfinite(r["rms"])]
    thr = max(-45.0, float(np.percentile(rms_all, 70))) if rms_all else -45.0
    speech = [r for r in recs if r["rms"] >= thr]
    if len(speech) < 8 and rms_all:
        thr = max(-50.0, float(np.percentile(rms_all, 50)))
        speech = [r for r in recs if r["rms"] >= thr]
    f0recs = pick(thr, 0.40)
    if len(f0recs) < 5:
        f0recs = pick(thr, 0.30)
    if len(f0recs) < 3:
        f0recs = [r for r in recs if r["f0"] > 0 and r["conf"] >= 0.30 and r["rms"] > -48.0]

    def med(vals):
        v = [float(x) for x in vals if x is not None and np.isfinite(x)]
        return float(np.median(v)) if v else float("nan")

    def mean(vals):
        v = [float(x) for x in vals if x is not None and np.isfinite(x)]
        return float(np.mean(v)) if v else float("nan")

    f0s = [r["f0"] for r in f0recs]
    f1s = [r["f1"] for r in speech]
    f2s = [r["f2"] for r in speech]
    scs = [r["sc"] for r in speech]
    tilts = [r["tilt"] for r in speech]
    rmsdbs = [r["rms"] for r in speech]
    return {
        "f0_hz": med(f0s),
        "f1_hz": med(f1s),
        "f2_hz": med(f2s),
        "centroid_hz": mean(scs),
        "tilt": mean(tilts),
        "rms_db": mean(rmsdbs),
        "voiced_frames": len(f0recs),
        "speech_frames": len(speech),
        "total_frames": total,
    }


