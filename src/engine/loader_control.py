# -*- coding: utf-8 -*-
"""模型装载器本机控制面 /control/v1 客户端（仅 VC 模型租用链）。

对接约定见 <装载器目录>\\控制面接口.md（2026-12-26 版）：
  1. 控制面端口每次启动随机：运行时读 <装载器目录>\\运行状态.json 的 controlPort，
     令牌读 <装载器目录>\\运行状态.token，请求头带 X-Control-Token；两者都不写死。
  2. VC 模型走「local-client」模式：装载器本身不启动引擎，只把模型所在槽位预留出来。
     GET  /control/v1/models?kind=vc  → 选模型（modelId / modelPath）
     POST /control/v1/load            → 可能先返 loading（带 leaseId / loadId）
     GET  /control/v1/loads/{loadId}?wait=20 → 轮询到非 loading（ready / error）
     POST /control/v1/leases/{leaseId}/heartbeat → 每 TTL/3 续租；本机模型加载完成后
          心跳带 state:"running"，装载器据此把该次加载记为 ready。
     DELETE /control/v1/leases/{leaseId} → 停止变声时释放租约（槽位恢复原状）。

降级：装载器目录不存在、运行状态.json 里没有 controlPort、令牌文件缺失、控制面连不上
（装载器未运行）或目录里没有 VC 模型时，返回 (None, 说明) 由调用方回退到直读模型目录，
不抛异常；只有装载器明确拒绝（402/403/404/409、slot_busy、stale 等）才抛
LoaderControlError，避免抢用其它调用方的租约。
仅使用 Python 标准库。
"""
import json
import os
import threading
import time
import urllib.error
import urllib.request
import uuid

CLIENT_ID = "micbeauty"
DEFAULT_TTL = 60


class LoaderControlError(RuntimeError):
    """装载器控制面明确拒绝（非网络不可用）时抛出。"""


class LeaseLost(RuntimeError):
    """心跳发现租约已被释放/过期。"""


def _read_json_file(path):
    for enc in ("utf-8-sig", "utf-8", "gbk"):
        try:
            with open(path, "r", encoding=enc) as f:
                return json.load(f)
        except Exception:
            continue
    return None


def _read_text_file(path):
    if not path or not os.path.isfile(path):
        return ""
    with open(path, "rb") as f:
        raw = f.read()
    for enc in ("utf-8-sig", "utf-8", "gbk"):
        try:
            return raw.decode(enc).strip()
        except Exception:
            continue
    return ""


def read_control_endpoint(loader_dir):
    """读取控制面 (port, token)。读不到返回 (0, "")，不抛异常。"""
    if not loader_dir or not os.path.isdir(loader_dir):
        return 0, ""
    st = _read_json_file(os.path.join(loader_dir, "运行状态.json"))
    port = 0
    if isinstance(st, dict):
        try:
            port = int(st.get("controlPort") or 0)
        except Exception:
            port = 0
    if port <= 0 or port > 65535:
        return 0, ""
    token = _read_text_file(os.path.join(loader_dir, "运行状态.token"))
    return port, token


def _http(port, token, method, path, body=None, timeout=6.0):
    """发请求并解析 JSON；HTTP 4xx/5xx 也返回 (status, obj) 交给上层判定。"""
    url = "http://127.0.0.1:%d%s" % (port, path)
    data = None
    if body is not None:
        data = json.dumps(body, ensure_ascii=False).encode("utf-8")
    headers = {"Accept": "application/json"}
    if token:
        headers["X-Control-Token"] = token
    if data is not None:
        headers["Content-Type"] = "application/json; charset=utf-8"
    req = urllib.request.Request(url, data=data, headers=headers, method=method)
    try:
        with urllib.request.urlopen(req, timeout=timeout) as r:
            raw = r.read().decode("utf-8", "replace")
            return r.status, (json.loads(raw) if raw.strip() else {})
    except urllib.error.HTTPError as e:
        raw = ""
        try:
            raw = e.read().decode("utf-8", "replace")
        except Exception:
            pass
        try:
            obj = json.loads(raw) if raw.strip() else {}
        except Exception:
            obj = {}
        if not isinstance(obj, dict):
            obj = {}
        obj.setdefault("result", "error")
        obj.setdefault("code", "http_%s" % e.code)
        obj.setdefault("message", raw[:200])
        return e.code, obj


def _err_text(obj):
    if not isinstance(obj, dict):
        return str(obj)
    return "%s：%s" % (obj.get("code", "error"), obj.get("message", "未知错误"))


def _norm(path):
    try:
        return os.path.normcase(os.path.abspath(str(path)))
    except Exception:
        return ""


def _pick_model(items, prefer_model_dir):
    """从 /models?kind=vc 的条目里选目标模型：优先 modelPath 与本地期望目录一致。"""
    if not items:
        return None
    want = _norm(prefer_model_dir) if prefer_model_dir else ""
    if want:
        for it in items:
            if _norm(it.get("modelPath", "")) == want:
                return it
    for it in items:
        blob = ((str(it.get("name") or "")) + " " + (str(it.get("modelPath") or ""))).lower()
        if "meanvc2" in blob:
            return it
    if len(items) == 1:
        return items[0]
    return None


class VcLease(object):
    """一次 VC 模型租用；close() 时停心跳并释放租约。"""

    def __init__(self, port, token, lease_id, load_id, model_id, model_path, ttl_sec,
                 result="loading", client_id=CLIENT_ID):
        self.port = port
        self.token = token
        self.lease_id = str(lease_id or "")
        self.load_id = str(load_id or "")
        self.model_id = str(model_id or "")
        self.model_path = str(model_path or "")
        self.ttl_sec = int(ttl_sec or DEFAULT_TTL)
        self.result = str(result or "")
        self.client_id = client_id
        self.lost_reason = ""
        self.on_lost = None
        self._closed = False
        self._stop_evt = threading.Event()
        self._thread = None
        self._lock = threading.Lock()

    def heartbeat(self, state=None, timeout=4.0):
        body = {"clientId": self.client_id}
        if state:
            body["state"] = state
        st, obj = _http(self.port, self.token, "POST",
                        "/control/v1/leases/%s/heartbeat" % self.lease_id,
                        body=body, timeout=timeout)
        if st >= 400 or (isinstance(obj, dict) and obj.get("result") == "error"):
            code = obj.get("code", "http_%s" % st) if isinstance(obj, dict) else "http_%s" % st
            raise LeaseLost("租约 %s 续租失败（%s）" % (self.lease_id, _err_text(obj)
                                                   if isinstance(obj, dict) else code))
        if isinstance(obj, dict) and obj.get("ttlSec"):
            try:
                self.ttl_sec = int(obj["ttlSec"])
            except Exception:
                pass
        return obj

    def poll_load(self, wait_sec=20, timeout=10.0):
        """GET /loads/{loadId}?wait=N 取当前加载结果。"""
        if not self.load_id:
            return {"result": self.result}
        q = "/control/v1/loads/%s" % self.load_id
        if wait_sec:
            q += "?wait=%d" % int(max(0, min(20, wait_sec)))
        st, obj = _http(self.port, self.token, "GET", q, timeout=timeout + (wait_sec or 0))
        return obj if isinstance(obj, dict) else {"result": "error", "code": "bad_response"}

    def mark_running(self):
        """本机模型已加载完成：心跳上报 running，并轮询确认装载器侧 ready。"""
        obj = self.heartbeat(state="running")
        self.result = "ready"
        if self.load_id:
            try:
                r = self.poll_load(wait_sec=2, timeout=6.0)
                if r.get("result") in ("ready", "loading"):
                    self.result = str(r.get("result"))
                if self._closed:
                    return
            except Exception:
                pass
        return obj

    def start_heartbeat(self):
        if not self.lease_id or self._thread is not None:
            return
        self._stop_evt.clear()

        def loop():
            interval = max(5.0, min(20.0, float(self.ttl_sec) / 3.0))
            while not self._stop_evt.wait(interval):
                if self._closed:
                    return
                try:
                    with self._lock:
                        if self._closed:
                            return
                        self.heartbeat(state="running")
                except Exception as e:
                    self.lost_reason = str(e)
                    try:
                        if self.on_lost:
                            self.on_lost(self.lost_reason)
                    except Exception:
                        pass
                    # 租约失效后不再续；下次 /start 会重新申请
                    return

        self._thread = threading.Thread(target=loop, daemon=True, name="vc-lease-heartbeat")
        self._thread.start()

    def close(self, timeout=2.0):
        if self._closed:
            return
        self._closed = True
        self._stop_evt.set()
        if self._thread is not None and self._thread is not threading.current_thread():
            try:
                self._thread.join(timeout=timeout)
            except Exception:
                pass
        self._thread = None
        if self.lease_id:
            try:
                with self._lock:
                    _http(self.port, self.token, "DELETE",
                          "/control/v1/leases/%s" % self.lease_id, timeout=3.0)
            except Exception:
                pass


def acquire_vc_lease(loader_dir, prefer_model_dir="", client_id=CLIENT_ID,
                     total_timeout=300.0):
    """向装载器申请 VC 模型租约。

    返回 (VcLease | None, note)：
      - 拿到租约： (VcLease, "已向模型装载器租用 VC 模型：<name>（槽位 N）")
      - 需降级直读：(None, "原因，改直读模型目录")
    装载器明确拒绝时抛 LoaderControlError。
    """
    port, token = read_control_endpoint(loader_dir)
    if port <= 0:
        return None, "装载器运行状态.json 未提供有效 controlPort，改直读模型目录"
    if not token:
        return None, "装载器目录缺少 运行状态.token，无法调用控制面，改直读模型目录"

    try:
        st, obj = _http(port, token, "GET", "/control/v1/models?kind=vc", timeout=4.0)
    except Exception as e:
        return None, "装载器控制面 127.0.0.1:%d 未运行（%s），改直读模型目录" % (port, e)
    if st >= 400 or not isinstance(obj, dict) or obj.get("result") == "error":
        return None, "控制面 models 查询失败（%s），改直读模型目录" % _err_text(obj)
    if obj.get("result") == "no_type_models":
        return None, "装载器未找到 VC 模型，改直读模型目录"
    items = obj.get("items") or []
    model = _pick_model(items, prefer_model_dir)
    if model is None:
        return None, "装载器 VC 模型清单（%d 个）与本机期望目录不匹配，改直读模型目录" % len(items)
    model_id = str(model.get("modelId") or "")
    if not model_id:
        return None, "装载器返回的 VC 模型缺少 modelId，改直读模型目录"

    request_id = "r-" + uuid.uuid4().hex
    body = {"kind": "vc", "modelId": model_id, "clientId": client_id, "requestId": request_id}
    try:
        st, res = _http(port, token, "POST", "/control/v1/load", body=body, timeout=30.0)
    except Exception as e:
        return None, "装载器控制面 /load 连接失败（%s），改直读模型目录" % e
    if not isinstance(res, dict):
        res = {}
    if st >= 400 or res.get("result") == "error":
        raise LoaderControlError("模型装载器拒绝 VC 模型租用（%s）" % _err_text(res))
    result = str(res.get("result") or "")
    if result in ("slot_busy", "slots_full", "stale", "model_not_found", "no_type_models"):
        raise LoaderControlError("模型装载器拒绝 VC 模型租用（%s：%s）" % (
            result, res.get("message") or res.get("hint") or ""))
    if result not in ("loading", "ready"):
        raise LoaderControlError("模型装载器返回了未预期的 VC 加载结果：%s" % (res or result))

    lease_id = str(res.get("leaseId") or "")
    load_id = str(res.get("loadId") or "")
    ttl = res.get("leaseTtlSec") or DEFAULT_TTL
    mpath = str(res.get("modelPath") or model.get("modelPath") or "")

    # 通用加载语义兜底：若响应没有直接给 leaseId，按 loadId 轮询到非 loading。
    deadline = time.time() + float(total_timeout)
    while result == "loading" and not lease_id and load_id and time.time() < deadline:
        r = _http(port, token, "GET", "/control/v1/loads/%s?wait=20" % load_id, timeout=30.0)[1]
        r = r if isinstance(r, dict) else {}
        result = str(r.get("result") or "loading")
        lease_id = str(r.get("leaseId") or "")
        ttl = r.get("leaseTtlSec") or ttl
        mpath = str(r.get("modelPath") or mpath)
        if result == "error":
            raise LoaderControlError("模型装载器加载 VC 模型失败（%s）" % _err_text(r))

    if not lease_id:
        raise LoaderControlError("模型装载器未返回 leaseId，无法确认 VC 模型租用")

    slot = res.get("slot")
    name = ""
    try:
        name = str((res.get("model") or {}).get("name") or model.get("name") or "")
    except Exception:
        name = str(model.get("name") or "")
    note = "已向模型装载器租用 VC 模型：%s%s" % (name or model_id, ("（槽位 %s）" % slot) if slot else "")
    return VcLease(port, token, lease_id, load_id, model_id, mpath, ttl, result, client_id), note