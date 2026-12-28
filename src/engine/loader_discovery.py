# -*- coding: utf-8 -*-
"""
装载器目录自动发现：只对接用户选定装载器文件夹内的固定 4 个槽位（模型1..4），
其他外部配置、线上 API 一律不碰。

数据源（全部只读，不改装载器本体）：
  - <装载器目录>\运行状态.json   槽位 / 类型 / 端口 / 主机 / 模型 / 别名 / 运行状态
  - <装载器目录>\槽位\模型N\槽位设置.ini  地址、别名、模型路径（状态文件缺字段时兜底）

对接范围：
  - 固定只认 idx ∈ {1, 2, 3, 4} 四个槽位；vc/tts/video/apihub/ocr/music/image 槽只展示、不参与转写对接。
  - 可用于转写对接的槽位：asr（语音识别，暴露 /v1/audio/transcriptions）；其余类型一律不可对接。
  - 2026-12-26 版 运行状态.json 起，槽位的实际用途写在 modality 字段（asr/vc/tts/video…），
    kind 字段可能只是能力分组（如 llm）；本发现器优先按 modality 判定槽位类型，
    缺 modality 时回退旧字段 kind。
  - 本地回环槽位不需要密钥；线上密钥不落盘，本发现器不越权读取。
"""
import os
import json
import re
import socket
from concurrent.futures import ThreadPoolExecutor

SLOT_IDS = [1, 2, 3, 4]
USABLE_KINDS = ("asr",)

KIND_LABEL = {
    "llm": "大模型",
    "asr": "语音识别",
    "vc": "实时变声",
    "tts": "语音合成",
    "video": "视频生成",
    "image": "图片生成",
    "ocr": "文字识别",
    "music": "音乐生成",
    "apihub": "API转发",
}

# 状态文件里监听在这些地址上的服务，本机只能经回环口访问；探测与发请求时归一到 127.0.0.1。
_BIND_ALL_HOSTS = ("0.0.0.0", "::", "::1", "")


def _connect_host(host):
    """把监听地址归一化成本机可连接的回环地址。"""
    h = (host or "").strip()
    if h in _BIND_ALL_HOSTS:
        return "127.0.0.1"
    return h


def _read_text(path):
    """读取文本文件：优先 UTF-8（含 BOM），解码失败再按 GBK(cp936) 兜底。"""
    if not os.path.isfile(path):
        return ""
    try:
        with open(path, "rb") as f:
            raw = f.read()
    except Exception:
        return ""
    for enc in ("utf-8-sig", "gbk"):
        try:
            return raw.decode(enc)
        except Exception:
            continue
    return raw.decode("utf-8", errors="ignore")


def _read_ini(path):
    """极简 ini 读取：返回 {键: 值}，忽略注释与空行。"""
    out = {}
    text = _read_text(path)
    for line in text.splitlines():
        line = line.strip()
        if not line or line.startswith("#") or line.startswith(";"):
            continue
        if "=" not in line:
            continue
        k, v = line.split("=", 1)
        out[k.strip()] = v.strip()
    return out


def _basename(path):
    if not path:
        return ""
    return os.path.splitext(os.path.basename(path))[0]


def _valid_port(port):
    try:
        p = int(port)
    except Exception:
        return 0
    if p <= 0 or p > 65535:
        return 0
    return p


def _reachable(host, port, timeout=1.0):
    if not port:
        return False
    target = _connect_host(host)
    try:
        with socket.create_connection((target, port), timeout=timeout):
            return True
    except Exception:
        return False


def _build_slot(loader_dir, idx, s, ini):
    """把状态文件槽位 + ini 兜底合并成一个槽位 dict。"""
    raw_kind = str(s.get("kind") or "").lower().strip()
    modality = str(s.get("modality") or "").lower().strip()
    if modality in ("", "unknown", "none"):
        modality = ""
    if modality:
        kind = modality  # 新版状态文件：modality 才是槽位实际用途
    else:
        kind = raw_kind if raw_kind else "unknown"
    name = str(s.get("name") or s.get("alias") or ("模型%s" % idx))
    label = str(s.get("label") or "")
    model = str(s.get("model") or "")
    alias = str(s.get("alias") or "")
    phase = str(s.get("phase") or "stop")

    # 主机 / 端口以状态文件为准；ini 地址0 只在状态文件缺值时兜底。
    host = str(s.get("host") or "").strip()
    port = _valid_port(s.get("port"))

    base_from_ini = ini.get("地址0", "")
    ini_host = ""
    if base_from_ini:
        m = re.match(r"https?://([^/:]+)", base_from_ini)
        if m:
            ini_host = m.group(1)
    if not host:
        host = ini_host or "127.0.0.1"
    if not alias:
        alias = ini.get("别名", "")
    if not model:
        model = ini.get("模型路径", "") or ini.get("模型路径·" + kind, "")

    # 模型名优先取模型路径的文件名；别名单独存字段，不当作模型名。
    model_name = _basename(model)
    connect_host = _connect_host(host)
    base_url = "http://%s:%d" % (connect_host, port) if port > 0 else ""

    usable = kind in USABLE_KINDS
    return {
        "idx": idx,
        "kind": kind,
        "raw_kind": raw_kind,
        "modality": modality,
        "adapter_id": str(s.get("adapterId") or ""),
        "kind_label": KIND_LABEL.get(kind, "未知"),
        "name": name,
        "label": label,
        "alias": alias,
        "model": model_name,
        "base_url": base_url,
        "api_key": "",
        "host": host,
        "connect_host": connect_host,
        "port": port,
        "phase": phase,
        "reachable": False,
        "usable": usable,
    }


def discover(loader_dir, prefer_idx=None):
    """解析装载器目录，只返回模型1..4四个槽位的状态。

    prefer_idx：界面手动选定的槽位序号；传入后优先把该槽位作为 target，
    未传（None）时按“运行优先 → 可达优先”自动挑一个可对接槽位。

    返回：
      {
        "ok": bool, "message": str,
        "loader_dir": str,
        "target": {对接槽位} | None,
        "candidates": [ 四个槽位（含不可用） ],
      }
    """
    result = {"ok": False, "message": "", "loader_dir": loader_dir,
              "target": None, "candidates": []}
    if not loader_dir or not os.path.isdir(loader_dir):
        result["message"] = "装载器目录不存在"
        return result

    status_path = os.path.join(loader_dir, "运行状态.json")
    if not os.path.isfile(status_path):
        result["message"] = "目录里没有 运行状态.json，不是有效的模型装载器目录"
        return result

    try:
        with open(status_path, encoding="utf-8-sig") as f:
            data = json.load(f)
    except Exception as e:
        result["message"] = "运行状态.json 解析失败：%s" % e
        return result

    slots = data.get("slots") if isinstance(data, dict) else data
    if not isinstance(slots, list):
        result["message"] = "运行状态.json 格式不符（缺少 slots）"
        return result

    by_idx = {}
    for s in slots:
        if not isinstance(s, dict) or s.get("idx") is None:
            continue
        try:
            i = int(s.get("idx"))
        except Exception:
            continue
        if i not in SLOT_IDS:
            continue
        if i in by_idx:
            continue  # 重复 idx：保留先出现的一条
        by_idx[i] = s

    all_slots = []
    for idx in SLOT_IDS:
        ini = _read_ini(os.path.join(loader_dir, "槽位", "模型%s" % idx, "槽位设置.ini"))
        s = by_idx.get(idx, {})
        all_slots.append(_build_slot(loader_dir, idx, s, ini))

    # 可达性并发探测：四个槽位同时各等一次超时，最坏约 1s，而不是串行 4s。
    def probe(c):
        c["reachable"] = _reachable(c["host"], c["port"])
        return c
    with ThreadPoolExecutor(max_workers=4) as pool:
        all_slots = list(pool.map(probe, all_slots))

    # 解析界面手动选定的槽位序号。
    chosen = None
    if prefer_idx is not None:
        try:
            pi = int(prefer_idx)
        except Exception:
            pi = None
        if pi in SLOT_IDS:
            chosen = next((c for c in all_slots if c["idx"] == pi), None)

    usable = [c for c in all_slots if c["usable"]]

    if chosen is not None:
        # 手动指定：以选定槽位为准；若它本身不可对接，ok 置否，由界面/调用方判断。
        target = chosen
        result["ok"] = bool(chosen["usable"])
    elif usable:
        # 排序：在运行优先 → 可达优先；同档保持槽位序号。
        def rank(c):
            phase_score = 0 if c["phase"] == "run" else 1
            reach_score = 0 if c["reachable"] else 1
            return (phase_score, reach_score, c["idx"])

        usable.sort(key=rank)
        target = usable[0]
        result["ok"] = True
    else:
        result["candidates"] = all_slots
        result["message"] = "四个槽位里没有可用于转写的语音识别槽位（ASR）"
        return result

    result["candidates"] = all_slots
    result["target"] = target

    # 多行汇总：首行给选中项，随后逐槽位一行状态。
    lines = ["当前对接槽位：%s（%s:%d）" % (target["name"], target["connect_host"], target["port"])]
    for c in all_slots:
        state = "运行中" if c["phase"] == "run" else "未运行"
        if c["reachable"]:
            state += "·可达"
        tag = "可对接" if c["usable"] else "不可对接（%s）" % c["kind_label"]
        model = (" · " + c["model"]) if c["model"] else ""
        lines.append("%s [%s] %s%s —— %s" % (c["name"], c["kind_label"], state, model, tag))
    result["message"] = "\n".join(lines)
    return result
