# -*- coding: utf-8 -*-
"""
OpenVoice V2 实时音色转换内核（纯声波转换，不做语音识别、不转文字）。
- 输入：本人说话的声波采样（22050Hz 单声道 float）
- 处理：只把音色换成参考录音的目标音色，保留原说话人的节奏、语气与情绪
- 输出：转换后的声波采样
"""
import os
import sys
import tempfile
import subprocess

import numpy as np
import torch

# 允许直接脚本运行时定位包目录
_HERE = os.path.dirname(os.path.abspath(__file__))
_ROOT = os.path.dirname(_HERE)
_TMP_DIR = os.path.join(_ROOT, "数据", "临时")
if _HERE not in sys.path:
    sys.path.insert(0, _HERE)


def _temp_wav():
    """临时 wav 只落在本软件自己的 数据\\临时 目录内，不写到系统 TEMP。"""
    try:
        os.makedirs(_TMP_DIR, exist_ok=True)
    except Exception:
        pass
    return tempfile.NamedTemporaryFile(suffix=".wav", delete=False,
                                       dir=_TMP_DIR if os.path.isdir(_TMP_DIR) else None)

from openvoice import utils
from openvoice.models import SynthesizerTrn
from openvoice.mel_processing import spectrogram_torch


class VcEngine:
    def __init__(self, converter_dir, device=None):
        torch.set_num_threads(2)
        self.converter_dir = converter_dir
        self.device = device or ("cuda:0" if torch.cuda.is_available() else "cpu")
        self.hps = utils.get_hparams_from_file(os.path.join(converter_dir, "config.json"))
        self.model = SynthesizerTrn(
            len(getattr(self.hps, "symbols", [])),
            self.hps.data.filter_length // 2 + 1,
            n_speakers=self.hps.data.n_speakers,
            **self.hps.model,
        ).to(self.device)
        self.model.eval()
        ckpt = torch.load(os.path.join(converter_dir, "checkpoint.pth"), map_location=self.device)
        miss, unexp = self.model.load_state_dict(ckpt["model"], strict=False)
        self.missing = list(miss)
        self.unexpected = list(unexp)
        self.sr = self.hps.data.sampling_rate
        self._tgt_se = None
        self._ref_name = ""

    # ---------- 参考音色 ----------
    def load_reference(self, audio_path):
        """从参考录音提取目标音色嵌入；支持 wav / mp3。"""
        wav = self._decode_audio(audio_path, self.sr)
        g = self._se_from_array(wav)
        self._tgt_se = g
        self._ref_name = os.path.basename(audio_path)
        return self._ref_name

    def _se_from_array(self, wav):
        y = torch.FloatTensor(wav).to(self.device).unsqueeze(0)
        spec = spectrogram_torch(
            y, self.hps.data.filter_length, self.hps.data.sampling_rate,
            self.hps.data.hop_length, self.hps.data.win_length, center=False,
        ).to(self.device)
        return self._se_from_spec(spec)

    def _se_from_spec(self, spec):
        with torch.no_grad():
            g = self.model.ref_enc(spec.transpose(1, 2)).unsqueeze(-1)
        return g.detach()

    # ---------- 转换 ----------
    def convert_array(self, src, tau=0.3):
        """src: 1D float32 数组（22050Hz）；返回 1D float32 数组（22050Hz）。"""
        if self._tgt_se is None:
            raise RuntimeError("尚未载入参考音色")
        src = np.asarray(src, dtype=np.float32)
        y = torch.FloatTensor(src).to(self.device).unsqueeze(0)
        spec = spectrogram_torch(
            y, self.hps.data.filter_length, self.hps.data.sampling_rate,
            self.hps.data.hop_length, self.hps.data.win_length, center=False,
        ).to(self.device)
        spec_lengths = torch.LongTensor([spec.size(-1)]).to(self.device)
        # 源侧说话人嵌入必须从当前输入声波提取（sid_src）；目标音色嵌入用参考录音（sid_tgt），
        # 不能把目标嵌入同时塞给源侧，否则编码器/归一化流条件错乱，输出音色会偏离目标。
        src_se = self._se_from_spec(spec)
        with torch.inference_mode():
            out = self.model.voice_conversion(
                spec, spec_lengths, sid_src=src_se, sid_tgt=self._tgt_se, tau=tau,
            )[0][0, 0].data.cpu().float().numpy()
        return np.clip(out, -1.0, 1.0).astype(np.float32)

    # ---------- 音频解码 ----------
    @staticmethod
    def _decode_audio(path, sr):
        ext = os.path.splitext(path)[1].lower()
        if ext == ".wav":
            return VcEngine._read_wav(path, sr)
        # mp3 / 其他压缩格式：用内置 ffmpeg 解码到临时 wav
        import soundfile as sf
        import imageio_ffmpeg
        tmp = _temp_wav()
        tmp.close()
        exe = imageio_ffmpeg.get_ffmpeg_exe()
        subprocess.run(
            [exe, "-y", "-i", path, "-ar", str(sr), "-ac", "1", tmp.name],
            check=True, capture_output=True,
            creationflags=subprocess.CREATE_NO_WINDOW,
        )
        try:
            return VcEngine._read_wav(tmp.name, sr)
        finally:
            try:
                os.unlink(tmp.name)
            except OSError:
                pass

    @staticmethod
    def _resample_linear(w, orig_sr, target_sr):
        if orig_sr == target_sr:
            return w
        ratio = target_sr / orig_sr
        n_out = max(1, int(round(len(w) * ratio)))
        src_pos = np.arange(n_out) / ratio
        i0 = np.floor(src_pos).astype(int)
        i1 = np.minimum(i0 + 1, len(w) - 1)
        frac = (src_pos - i0).astype(np.float32)
        return (w[i0] * (1 - frac) + w[i1] * frac).astype(np.float32)

    @staticmethod
    def _read_wav(path, sr):
        import soundfile as sf
        w, s = sf.read(path, dtype="float32")
        if w.ndim > 1:
            w = w.mean(axis=1)
        return VcEngine._resample_linear(w, s, sr)
