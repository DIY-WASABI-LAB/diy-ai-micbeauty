# -*- coding: utf-8 -*-
"""
离线校准模块（一次性，不进实时链路）。

流程：
  1. 模版音色录音（target）与本人录音（user）各自提取 voiced 帧声学特征；
  2. 只计算「target − user」的全局均值偏差（标量，不做逐字偏移表）；
  3. 偏差限幅后存成一组 DSP 参数 JSON，供实时 DSP 引擎读取套用。

转写文字仅作记录/未来逐字对齐用，不参与偏差计算；转写适配器不可用时不阻断校准。
"""
import os
import json
import time
import tempfile
import subprocess

import numpy as np

import dsp_features

SR = 22050
CALIB_DIR = os.path.join("数据", "校准")
_TMP_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "数据", "临时")


def _temp_wav():
    """临时 wav 只落在本软件自己的 数据\\临时 目录内，不写到系统 TEMP。"""
    try:
        os.makedirs(_TMP_DIR, exist_ok=True)
    except Exception:
        pass
    return tempfile.NamedTemporaryFile(suffix=".wav", delete=False,
                                       dir=_TMP_DIR if os.path.isdir(_TMP_DIR) else None)

# 偏差限幅。男→女/女→男需要约 1.6–2.0 倍基频，不能再用 0.7–1.4 的窄范围；
# 音高与共振峰分开限幅，避免把 F1/F2 也一起卡死在 1.4。
F0_RATIO_MIN, F0_RATIO_MAX = 0.55, 2.00
FORMANT_RATIO_MIN, FORMANT_RATIO_MAX = 0.60, 1.80
GAIN_DB_MIN, GAIN_DB_MAX = -6.0, 6.0
SC_DELTA_MAX = 800.0
RATIO_MIN, RATIO_MAX = F0_RATIO_MIN, F0_RATIO_MAX  # 兼容旧调用


def _sanitize(wav):
    """把 NaN / Inf 清成 0，避免污染特征提取与后续代数运算。"""
    wav = np.asarray(wav, dtype=np.float32)
    if wav.size:
        bad = ~np.isfinite(wav)
        if np.any(bad):
            wav = wav.copy()
            wav[bad] = 0.0
    return wav


def read_audio(path, sr=SR):
    """解码 wav/mp3 到单声道 sr 采样；解码失败抛友好中文提示，不回传绝对路径。"""
    import soundfile as sf
    ext = os.path.splitext(path)[1].lower()
    try:
        if ext == ".wav":
            w, s = sf.read(path, dtype="float32")
        else:
            import imageio_ffmpeg
            tmp = _temp_wav()
            tmp.close()
            exe = imageio_ffmpeg.get_ffmpeg_exe()
            subprocess.run([exe, "-y", "-i", path, "-ar", str(sr), "-ac", "1", tmp.name],
                           check=True, capture_output=True,
                           creationflags=subprocess.CREATE_NO_WINDOW)
            try:
                w, s = sf.read(tmp.name, dtype="float32")
            finally:
                try:
                    os.unlink(tmp.name)
                except OSError:
                    pass
    except Exception:
        raise RuntimeError("音频无法解码：格式不支持或文件已损坏，请换一段干净的 wav/mp3")
    if w.ndim > 1:
        w = w.mean(axis=1)
    if s != sr:
        ratio = sr / s
        n_out = max(1, int(round(len(w) * ratio)))
        src = np.arange(n_out) / ratio
        i0 = np.floor(src).astype(int)
        i1 = np.minimum(i0 + 1, len(w) - 1)
        frac = (src - i0).astype(np.float32)
        w = (w[i0] * (1 - frac) + w[i1] * frac).astype(np.float32)
    return _sanitize(np.asarray(w, dtype=np.float32))


def _ratio(tgt, user, lo=None, hi=None):
    if not np.isfinite(tgt) or not np.isfinite(user) or user <= 1e-6:
        return 1.0
    r = tgt / user
    lo = RATIO_MIN if lo is None else lo
    hi = RATIO_MAX if hi is None else hi
    return float(min(hi, max(lo, r)))


def _delta(tgt, user):
    if not np.isfinite(tgt) or not np.isfinite(user):
        return 0.0
    return float(tgt - user)


def compute_delta(target_wav, user_wav, target_name="", user_name="",
                  target_text="", user_text=""):
    """两段波形 → 偏差参数 dict（已限幅）。"""
    ft = dsp_features.extract_features(target_wav, SR)
    fu = dsp_features.extract_features(user_wav, SR)

    delta = {
        "f0_ratio": _ratio(ft["f0_hz"], fu["f0_hz"], F0_RATIO_MIN, F0_RATIO_MAX),
        "f1_ratio": _ratio(ft["f1_hz"], fu["f1_hz"], FORMANT_RATIO_MIN, FORMANT_RATIO_MAX),
        "f2_ratio": _ratio(ft["f2_hz"], fu["f2_hz"], FORMANT_RATIO_MIN, FORMANT_RATIO_MAX),
        "sc_delta_hz": float(max(-SC_DELTA_MAX, min(SC_DELTA_MAX, _delta(ft["centroid_hz"], fu["centroid_hz"])))),
        "tilt_delta": _delta(ft["tilt"], fu["tilt"]),
        "gain_db": float(max(GAIN_DB_MIN, min(GAIN_DB_MAX, _delta(ft["rms_db"], fu["rms_db"])))),
    }

    # 共振峰锚点：音高移位后旧共振峰位于 user_f * f0_ratio，
    # 新位置应为 target_f；DSP 用这组锚点做谱包络分频段映射，
    # 比只用比值更准（尤其 F1 低频段）。
    formant_map = None
    try:
        f0r = float(delta["f0_ratio"])
        uf1, uf2 = float(fu["f1_hz"]), float(fu["f2_hz"])
        tf1, tf2 = float(ft["f1_hz"]), float(ft["f2_hz"])
        if (np.isfinite(uf1) and np.isfinite(uf2) and np.isfinite(tf1) and np.isfinite(tf2)
                and 120.0 <= uf1 < uf2 <= 3600.0 and 120.0 <= tf1 < tf2 <= 3600.0):
            src1, src2 = uf1 * f0r, uf2 * f0r
            if 120.0 <= src1 < src2 <= 3800.0:
                formant_map = {
                    "src_f1_hz": round(src1, 2), "dst_f1_hz": round(tf1, 2),
                    "src_f2_hz": round(src2, 2), "dst_f2_hz": round(tf2, 2),
                    "note": "音高移位后的旧共振峰位置(src) 与目标位置(dst)",
                }
    except Exception:
        formant_map = None

    warnings = []
    try:
        uv = int(fu.get("voiced_frames", 0) or 0)
        tv = int(ft.get("voiced_frames", 0) or 0)
        if uv < 40:
            warnings.append("朗读录音有效基频帧偏少（%d 帧）：请靠近麦克风、按稿读完整个片段后重录" % uv)
        if tv < 40:
            warnings.append("目标素材有效基频帧偏少（%d 帧）：请换一段干净、连续的人声" % tv)
        if float(fu.get("rms_db", 0.0)) < -42.0:
            warnings.append("朗读录音音量偏小（%.1f dB）：请靠近麦克风或提高输入音量" % float(fu.get("rms_db", 0.0)))
        if abs(float(delta["f0_ratio"]) - 1.0) > 0.9:
            warnings.append("目标与本人音高差接近一个八度（×%.2f）：DSP 变调幅度很大，容易出现不自然感" % float(delta["f0_ratio"]))
    except Exception:
        warnings = []
    out = {
        "version": 3,
        "created": time.strftime("%Y-%m-%d %H:%M:%S"),
        "sr": SR,
        "target_name": target_name,
        "user_name": user_name,
        "target_text": target_text,
        "user_text": user_text,
        "features": {"target": ft, "user": fu},
        "delta": delta,
        "formant_map": formant_map,
        "quality": {"warnings": warnings, "user_voiced": int(fu.get("voiced_frames", 0) or 0),
                    "target_voiced": int(ft.get("voiced_frames", 0) or 0)},
        "note": "全局均值偏差 + F1/F2 共振峰锚点；实时 DSP 套用全局标量，不做逐字查表。",
    }
    return out


def save_delta(params, calib_root, name=""):
    """落盘偏差 JSON，返回路径；文件名带毫秒后缀，避免同秒多次校准互相覆盖。"""
    out_dir = os.path.join(calib_root, CALIB_DIR)
    os.makedirs(out_dir, exist_ok=True)
    ts = time.strftime("%Y%m%d_%H%M%S")
    ts += "_" + "%03d" % int(round((time.time() % 1) * 1000))
    base = name or ("偏差_" + ts)
    base = "".join(ch for ch in base if ch not in '\\/:*?"<>|')
    path = os.path.join(out_dir, base + ".json")
    with open(path, "w", encoding="utf-8") as f:
        json.dump(params, f, ensure_ascii=False, indent=2)
    return path


def list_delta(calib_root):
    """列出已存偏差参数，按时间倒序。"""
    out_dir = os.path.join(calib_root, CALIB_DIR)
    if not os.path.isdir(out_dir):
        return []
    items = []
    for fn in os.listdir(out_dir):
        if not fn.lower().endswith(".json"):
            continue
        p = os.path.join(out_dir, fn)
        try:
            with open(p, "r", encoding="utf-8") as f:
                obj = json.load(f)
            d = obj.get("delta", {})
            items.append({
                "path": p,
                "name": fn,
                "created": obj.get("created", ""),
                "target_name": obj.get("target_name", ""),
                "user_name": obj.get("user_name", ""),
                "f0_ratio": round(d.get("f0_ratio", 1.0), 3),
                "gain_db": round(d.get("gain_db", 0.0), 2),
            })
        except Exception:
            continue
    items.sort(key=lambda x: x["created"], reverse=True)
    return items


def load_delta(path):
    """读取偏差参数 JSON → delta dict；缺字段回落到中性（不改动声音）。"""
    neutral = {
        "f0_ratio": 1.0, "f1_ratio": 1.0, "f2_ratio": 1.0,
        "sc_delta_hz": 0.0, "tilt_delta": 0.0, "gain_db": 0.0,
    }
    if not path or not os.path.isfile(path):
        return neutral
    try:
        with open(path, "r", encoding="utf-8") as f:
            obj = json.load(f)
        d = obj.get("delta", {})
        for k in neutral:
            if k in d and np.isfinite(d[k]):
                neutral[k] = float(d[k])
    except Exception:
        pass
    return neutral
