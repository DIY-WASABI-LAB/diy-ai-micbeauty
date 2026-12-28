# -*- coding: utf-8 -*-
"""
转写适配器：离线校准阶段把模版音色录音转成文字（预留对接 PC 模型装载器）。

分工（不改装载器本体）：
- 装载器只负责「声音 → 文字」；变声器这边按 OpenAI 兼容转写协议把 wav 发过去。
- 端点假设装载器已暴露：POST {base_url}/v1/audio/transcriptions（multipart，file 字段），
  返回 {"text": "..."}。若装载器尚未开放该端点、未配置或网络不通，适配器返回空文字，
  失败原因写入 last_error 供上层回传界面，校准流程继续走波形特征对齐兜底，不被转写卡死。

实时链路不调用本适配器；转写只在离线校准跑一次。
仅使用 Python 标准库，不依赖 requests。
"""
import os
import uuid
import urllib.request
import urllib.error
import mimetypes

import loader_discovery

# 默认指向装载器语音识别槽位（1234）；可由校准配置 / 手动选定槽位覆盖。
DEFAULT_BASE = "http://127.0.0.1:1234"
DEFAULT_MODEL = ""


class Transcriber:
    def __init__(self, base_url=DEFAULT_BASE, model=DEFAULT_MODEL, api_key="", timeout=30.0):
        self.base_url = (base_url or DEFAULT_BASE).rstrip("/")
        self.model = model
        self.api_key = api_key
        self.timeout = timeout
        self.last_error = ""
        self._discovery_error = ""

    @classmethod
    def from_slot(cls, slot):
        """直接用发现器给出的槽位 dict 构造适配器。"""
        return cls(base_url=slot.get("base_url", ""),
                   model=slot.get("model", ""),
                   api_key=slot.get("api_key", ""))

    @classmethod
    def from_loader_dir(cls, loader_dir, slot_idx=None, timeout=30.0):
        """选定装载器文件夹后发现地址 / 模型 / 密钥；slot_idx 为界面手动选定的槽位序号。"""
        disc = loader_discovery.discover(loader_dir, prefer_idx=slot_idx)
        t = disc.get("target")
        if t:
            obj = cls.from_slot(t)
            obj.timeout = timeout
            return obj
        # 发现失败：回落默认地址，last_error 保留原因，不阻断校准流程
        obj = cls(DEFAULT_BASE, DEFAULT_MODEL, "", timeout=timeout)
        obj._discovery_error = disc.get("message", "未发现可用槽位")
        obj.last_error = obj._discovery_error
        return obj

    def _build_multipart(self, wav_path, field_name="file"):
        """构造 multipart/form-data 请求体；返回 (body, boundary)。"""
        boundary = "----dspboundary" + uuid.uuid4().hex
        fname = os.path.basename(wav_path)
        ctype = mimetypes.guess_type(fname)[0] or "audio/wav"
        with open(wav_path, "rb") as f:
            wav_bytes = f.read()

        parts = []
        def add_field(name, value):
            parts.append(("--%s\r\n" % boundary).encode("utf-8"))
            parts.append(('Content-Disposition: form-data; name="%s"\r\n\r\n' % name).encode("utf-8"))
            parts.append(("%s\r\n" % value).encode("utf-8"))

        if self.model:
            add_field("model", self.model)
        parts.append(("--%s\r\n" % boundary).encode("utf-8"))
        parts.append(('Content-Disposition: form-data; name="%s"; filename="%s"\r\n'
                      % (field_name, fname)).encode("utf-8"))
        parts.append(("Content-Type: %s\r\n\r\n" % ctype).encode("utf-8"))
        parts.append(wav_bytes)
        parts.append(b"\r\n")
        parts.append(("--%s--\r\n" % boundary).encode("utf-8"))
        body = b"".join(parts)
        return body, boundary

    def transcribe(self, wav_path):
        """返回转写文字；失败/未配置返回空字符串。绝不抛异常打断校准。"""
        self.last_error = ""
        if self._discovery_error:
            # 发现阶段已确定没有可用 ASR 槽位：保留真实原因，不再误发到默认 1234 端口
            self.last_error = self._discovery_error
            return ""
        if not wav_path or not os.path.isfile(wav_path):
            self.last_error = "录音文件不存在"
            return ""

        url = self.base_url + "/v1/audio/transcriptions"
        try:
            body, boundary = self._build_multipart(wav_path)
            headers = {"Content-Type": "multipart/form-data; boundary=%s" % boundary}
            if self.api_key:
                headers["Authorization"] = "Bearer " + self.api_key
            req = urllib.request.Request(url, data=body, headers=headers, method="POST")
            with urllib.request.urlopen(req, timeout=self.timeout) as resp:
                status = resp.status
                raw = resp.read().decode("utf-8", errors="ignore")
            if status != 200:
                self.last_error = "HTTP %s" % status
                return ""
            import json
            try:
                obj = json.loads(raw)
            except Exception:
                self.last_error = "返回内容不是 JSON"
                return ""
            text = obj.get("text", "") if isinstance(obj, dict) else ""
            return str(text).strip()
        except urllib.error.HTTPError as e:
            self.last_error = "HTTP %s" % e.code
            return ""
        except Exception as e:
            self.last_error = str(e)
            return ""

    # 转写只在离线校准跑一次；可用性探测由调用方按需发一次短请求，这里不主动探活。
