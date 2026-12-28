# DIY-AI 麦克风美声（MicBeauty）

> Windows 实时麦克风音色转换：用参考录音克隆目标音色，耳返 + 虚拟麦克风输出，可接入本地模型装载器统一调度。

官网：https://jiemoai.work/

## 特性

- 实时音色转换（MeanVC2 / ONNX Runtime，NVIDIA GPU 加速）
- 保留本人语气、节奏与情绪
- 耳返监听 + 虚拟麦克风（需自备 VB-Cable）
- 参考录音音色提取、去背景人声分离
- 接入模型装载器自动定位模型与运行环境
- 版本：4.0 / 20261228

## 源码结构

- `src/engine/` —— 音色引擎与服务（vc_server.py、vc_engine.py、dsp_engine.py、dsp_features.py、calibrate.py、loader_control.py、loader_discovery.py、transcriber.py）
- `src/extract/` —— 音色提取（extract_voice.py、vocal_isolate.py）
- `src/desktop/MainForm.cs` —— 桌面主程序界面源码（由正式版 exe 反编译后整理，仅供学习参考；使用 Roslyn csc 编译为 WinForms 程序）
- `assets/icon.ico` —— 应用图标
- `使用说明.txt`、`第三方与许可.txt`

> 运行环境（Python runtime）、MeanVC2 模型权重与代码、VB-Cable 驱动、FFmpeg 与编译产物均不在仓库内，请从官方 Release 获取完整包或自行准备并遵守各自许可。

## 桌面程序编译（参考）

```
csc.exe /target:winexe /platform:anycpu /optimize+ /langversion:latest /nostdlib+ /win32icon:assets\icon.ico
  /r:mscorlib.dll /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll
  src\desktop\MainForm.cs
```

## 许可

有限源代码许可（源代码可见、非开源）：允许个人学习与本地非商业使用；禁止再分发、商用或修改后发布。详见 [LICENSE.txt](LICENSE.txt)。

使用本软件进行声音转换仅限本人或已获授权的声音，禁止用于冒充、诈骗等违法用途。第三方组件与 FFmpeg（GPLv3）适用各自许可。