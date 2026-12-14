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
├─ dist\                 构建产物：STRATA大语言模型启动器_v1.0.3_Setup.exe（当前版本）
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

版本号、文件名在 `setup.iss` 顶部的 `MyAppVersion` / `MyAppVersionNum` 宏里；当前仍为 **v1.0.3**（只更新了包内程序，含适配后的 `StrataModel.exe`）。
当前 `dist\` 中产物的 SHA-256：`D0814C462BCB5A237ABBF981030921BFCDB11D00E5E9068637AD84C81F4A5371`（已 -Publish 到桌面与 E 盘旧工程副本；内含修复了「运行中重命名无效」的 StrataModel.exe，哈希 `6F6C7BB588FF302E27756330DD344E20C22762718B67E67E117129C4D599F4FE`）。
脚本会先 `taskkill` 正在运行的 StrataModel.exe 等，升级时自动覆盖旧版。

## 与外部旧工程的关系

安装包原先的构建工程还在 `E:\STB 1 DEEPSEEK WORKPLACE\_strata_gui_build\installer\`（桌面安装包与那里的 dist 副本已同步为本次构建）。
本目录的 `stage\` 是从 `Launcher\src`/`dist` 重新打包的一份，可以独立编译；两者产出的内容一致。
