# STRATA 大语言模型启动器 · 安装包（独立目录）

从 `Launcher\` 中独立出来的安装包相关文件；Launcher 目录只保留源码与构建，不再含打包文件。

## 目录

```
STRATA-Modules-setup\Installer\
├─ build-installer.ps1   一键打包：同步 Launcher\dist 到 stage → ISCC 编译 → dist\
├─ setup.iss             Inno Setup 7 脚本（应用目录 C:\Program Files\STRATA，快捷方式在公共桌面）
├─ stage\                打包输入
│  ├─ StrataModel.exe    主启动器（来自 Launcher\dist）
│  ├─ icon.ico
│  └─ app\               Strata启动模型.exe、Strata卸载模型.exe
├─ dist\                 构建产物：STRATA大语言模型启动器_v1.0.4_Setup.exe（当前版本）
└─ backup\               替换前的原安装包与原 stage\StrataModel.exe
```

## 打包

环境：Inno Setup 7（`C:\Program Files\Inno Setup 7\ISCC.exe`）。

```powershell
# 如源码有改动，先构建启动器：
powershell -ExecutionPolicy Bypass -File ..\Launcher\build.ps1
# 再打包：
powershell -ExecutionPolicy Bypass -File build-installer.ps1
# 需要同时发布到桌面与 E:\STB 1 DEEPSEEK WORKPLACE\：
powershell -ExecutionPolicy Bypass -File build-installer.ps1 -Publish
```

版本号、文件名在 `setup.iss` 顶部的 `MyAppVersion` / `MyAppVersionNum` 宏里；当前为 **v1.0.4**。

v1.0.4 包内的 `StrataModel.exe` 变化：适配多 GPU 监控数据（`/metrics` 的 `hardware.gpus` + 本地 nvidia-smi 全部行），
并在监控面板列出排队请求（`/metrics` 的 `live.queue`，含 IP、接口、模型、优先级、等待秒数）；服务端没有
`live.queue` 明细时显示等待数量。页面默认尺寸改为 1200×860（最小 900×720），监控面板为多 GPU / 排队列表留出空间。
所有窗口（主窗口、模型扫描结果、重命名、监控接口）均可自由调整大小并自适应布局。
主窗口新增四向可拖动分栏条：左栏内部上下两条、左/右栏之间、控制台/日志监控之间、日志/监控之间，拖动后保存到 layout.txt。
排队信息显示时「排队中」标签与当前状态标签同时点亮；排队列表上方新增蓝色「运行中 … 已运行 Ns」信息（来自 `/metrics` 的 `live.current`）。
程序集版本为 `1.0.4.0`，安装包版本为 `v1.0.4`。

当前 `dist\STRATA大语言模型启动器_v1.0.4_Setup.exe` 的 SHA-256：
`3F3D27BB1C8F2EFF6A8D3E5DF00D21582D3696E8CA4118E08FC7313EE1291C97`
（包内 `stage\StrataModel.exe` 的 SHA-256：`12333282B78FF7F12C5BBFFC7268988DBB87DC1503691113FF31CAFD2DC0FF0C`）。
已用 `-Publish` 复制到桌面；`-Publish` 只复制到存在的目录（桌面和本机仍存在的 E 盘副本目录），E 盘不存在时自动跳过。
脚本会先 `taskkill` 正在运行的 StrataModel.exe 等，升级时自动覆盖旧版。

## 与外部旧工程的关系

安装包原先的构建工程在旧机器上的 `E:\STB 1 DEEPSEEK WORKPLACE\_strata_gui_build\installer\`（当前机器 E 盘不存在，`-Publish` 会自动跳过）。
本目录的 `stage\` 是从 `Launcher\src`/`dist` 重新打包的一份，可以独立编译。
