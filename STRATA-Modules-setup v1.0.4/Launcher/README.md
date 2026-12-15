# STRATA 大语言模型启动器 · 源代码

这是已安装的 `C:\Program Files\STRATA\` 启动器套件的 C# 源代码（.NET Framework 4.8 / WinForms）。
`StrataModel.exe`、`app\Strata启动模型.exe`、`app\Strata卸载模型.exe` 三个程序都由 ilspycmd 反编译得到，
其中 `StrataModel.exe`（桌面快捷方式 `STRATA大语言模型启动器.lnk` 的目标）已按 Qwen4 模型适配、增加了自由命名功能，
并在 **v1.0.4** 中适配了多 GPU 监控数据和排队请求列表。

> 当前版本：**v1.0.4**（程序集版本 1.0.4.0）。发布目录为 `STRATA-Modules-setup v1.0.4\`，v1.0.3 目录原样保留作备份。

## 目录结构

```
STRATA-Modules-setup\Launcher\          （本目录）
├─ README.md                              本说明
├─ build.ps1                              一键构建（dotnet build，三个项目）
├─ src/
│  ├─ StrataModel/                        主启动器（WinExe，net48）
│  │  ├─ StrataModel.cs                   反编译 + 适配后的完整源码（单文件）
│  │  ├─ StrataModel.csproj
│  │  ├─ app.manifest                     原 exe 的清单（asInvoker）
│  │  └─ icon.ico                         原图标
│  └─ helpers/                            辅助控制台程序（原样反编译，未修改）
│     ├─ StartModel/                      对应 app\Strata启动模型.exe
│     │  ├─ Program.cs
│     │  └─ StartModel.csproj
│     └─ UninstallModel/                  对应 app\Strata卸载模型.exe
│        ├─ Program.cs
│        └─ UninstallModel.csproj
├─ reference/                             未修改的反编译原版，供比对
│  ├─ StrataModel.original-decompiled.cs
│  ├─ StartModel.original-decompiled.cs
│  └─ UninstallModel.original-decompiled.cs
├─ patches/
│  └─ StrataModel-abliterated.patch       原版 → 适配版 的 unified diff
├─ tests/
│  └─ TestRunner.cs                       配置生成 / display_name / 列表显示 自测程序
├─ scripts/
│  └─ edit_qwen4_config.py                给 qwen4 配置写 display_name/aliases、修 mmproj 的脚本
└─ dist/                                  本目录源码构建出的三个 exe
```

安装包相关文件已独立到同级目录 `..\Installer\`（setup.iss、stage、dist、backup、build-installer.ps1），见 `..\Installer\README.md`。

## 原始三个文件夹的整理说明

整理前工作区里有三个内容重叠的目录，现合并到本目录，原目录已删除：

- `STRATA-Launcher/` —— 规范化的源码工程（csproj + 源码 + 构建脚本 + reference/patches/dist），整体搬到这里。
- `launcher-src/` —— ilspycmd 反编译出来的原始 `.cs` 以及手改的 `StrataModel.patched.cs`。
  与这里的 `reference/`、`src/StrataModel/StrataModel.cs` 逐字节相同（已用 SHA-256 核对后删除）。
- `launcher-build/` —— 早期手工用 Roslyn `csc.dll` + `.rsp` 构建的临时目录（含 `.work.cs`、`test.exe`、rsp 等中间产物）。
  唯一保留下来的是测试程序 `tests/TestRunner.cs` 和配置修改脚本 `scripts/edit_qwen4_config.py`；其余为重复的源码/构建中间文件，已删除。

## 构建

环境：.NET SDK（用本机已有的 9.x/10.x 均可）+ .NET Framework 4.8 引用程序集
（`C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8`）。

```powershell
powershell -ExecutionPolicy Bypass -File STRATA-Modules-setup\Launcher\build.ps1
```

产物在 `src\StrataModel\bin\Release\net48\StrataModel.exe` 等位置，`dist\` 下也放了一份已构建好的。
`tests\TestRunner.cs` 可作为一个独立 `-main:TestRunner` 控制台入口与 `StrataModel.cs` 一起编译，用来验证配置生成和 `display_name` 读取。

部署（替换正在安装的启动器，先备份）：

```powershell
Copy-Item 'C:\Program Files\STRATA\StrataModel.exe' 'C:\Program Files\STRATA\StrataModel.exe.bak-before-copy'
Copy-Item 'dist\StrataModel.exe' 'C:\Program Files\STRATA\StrataModel.exe' -Force
```

## 安装包

安装包相关文件（`setup.iss`、`stage\`、`dist\`、`backup\`、`build-installer.ps1`）已独立到
`STRATA-Modules-setup\Installer\`，用法见那里面的 README。本目录只负责启动器源码与构建；
`build.ps1` 产出的 `dist\` 会被 `Installer\build-installer.ps1` 取用。

## 对 StrataModel.exe 的修改摘要

1. **自动生成配置支持 Qwen4 家族（arch `qwen4exp`）**
   - `GgufInfo` 增加 `HasPle`；`ReadGguf` 读完 KV 后继续扫描 tensor 表，识别含 `per_layer_token_embd.weight` 的分片。
   - 新增 `ConfigGen.FindDataRoot` / `FindPack` / `FindPleShard` / `HasTensorName`：
     从 GGUF 目录回溯 `<root>\models\…` 得到数据根目录（或读 `%APPDATA%\Strata\settings.json` 的 `data_dir`），
     在 `<root>\packs\*` 的 `native_experts.txt / compat-bf16.json / conversions.json / index.txt` 中查找引用该分片名的 pack（取最新）。
   - `ConfigGen.Generate`：对 `qwen4*` 架构生成完整 Qwen4 参数：
     `--pack <pack> --native <shard1> --ple-gguf <PLE 分片> --ple-io direct --max-context <N> --kv q4_0 --kv-resident 32768
      --conversation-cache-mib 8192 --conversation-spill-mib 0 --prefill auto --expert-profile[-save]
      --expert-cache auto --spec 4 --spec-min-p 0.5 --vision`；
     引擎/视觉程序用 `engine-qwen4-v173\strata.exe` 和 `strata-vision.exe`，tokenizer 取 pack 里的 `tokenizer\`，
     `mmproj` 取模型目录里的 `mmproj*.gguf`。非 Qwen4 架构保持原逻辑。

2. **自由命名**
   - 配置 JSON 新增 `display_name` 字段（也写 `aliases`）。`EnvScan.ScanConfigs` / `ModelSupport.Find` 会读取它，
     模型列表显示 `display_name` 原文（不再 Prettify）；没有该字段的旧配置保持原行为。
   - 「选择地址」扫描并选中模型后，弹出 `NameDialog` 让用户自由输入名称；自动生成的配置文件名用 `Slug(名字)`，
     重名且不是同一模型时自动加 `-2`、`-3` 后缀，不会覆盖别的模型配置。
   - 模型列表上方新增「重命名」按钮（`OnRenameModel`）：调用 `ConfigGen.SetDisplayName` 修改该配置的 `display_name`（自动备份 `.bak-时间戳`），
     已加入列表的模型同步更新 `models.txt`。重命名在任何时候都可用（包括模型正在运行时——原版曾错误地套用「启动/停止中」的忙碌判断导致点了没反应）。

3. **其他**
   - 为了让反编译代码可编译，删除了 `[module: RefSafetyRules(11)]`（Roslyn 保留特性）这行。
   - `Strata.Prettify` 由 private 改为 public，供 `MainForm` 使用。

4. **多 GPU 数据适配（v1.0.4）**
   - `Snapshot` 新增 `Gpus`（`List<GpuReading>`），每张卡保存 `Index / Name / Util / MemUsed / MemTotal / Temp / Power / Fan`。
   - 本地采样 `Monitor.Gpu()` 改为解析 **nvidia-smi 的全部行**（以前只看第一行），因此 V100 x2 等配置会列出每一张卡。
   - 服务端采样 `Monitor.ApplyHardware()` 解析 `/metrics` 返回的
     `hardware.gpus`（服务端 telemetry 在多卡时逐卡给出，单位：util %、内存字节、温度 °C、功耗 W）和
     `hardware_static.gpu_name`（`"A + B"` 形式）。没有 `gpus` 数组（单卡/旧服务端）时回退到 `/v1/status` 的
     `machine.gpu` 单卡读数。
   - 多卡聚合口径与服务端 telemetry 一致：利用率取均值、显存与功耗求和、温度取最高、风扇取有读数卡片的平均。
     监控面板图表标题相应显示「GPU 均值」「显存 合计」，下方逐行显示每张卡的 `GPU 0/1 ...` 读数和风扇（本地采样时）。
   - `EnvScan` 额外保留 `GpuNames` 列表，作为服务端未给出名字时的逐卡名称回退。

5. **排队进程列表与正在运行信息（v1.0.4）**
   - `Snapshot` 新增 `Queue`（`List<QueueItem>`）与 `Current`（`RunningInfo`），
     字段分别为 `Ip / Path / Model / Priority / WaitSeconds / Stream` 和 `Ip / Path / Model / Priority / ElapsedSeconds / Stream`。
   - `Monitor.ApplyQueue()` 解析 `/metrics` 的 `live.queue`，监控面板在状态行下方列出排队中的请求/进程：
     `排队 <客户端IP> <接口> 等待 <N>s <模型> P<优先级> 流式`；空间不足时截断并标注「另有 N 个排队」。
   - `Monitor.ApplyCurrent()` 解析 `/metrics` 的 `live.current`，在排队列表上方用**蓝色**显示当前正在运行的请求及运行时间：
     `运行中 <客户端IP> <接口> 已运行 <N>s <模型> P<优先级> 流式`；服务端未提供 `live.current` 但状态为
     reading/prefill/generating/answer 时，用 `live.elapsed_s` 回退显示「运行中 <模型> 已运行 Ns」。
   - 有排队信息时（`live.queue` 非空或 `live.queued > 0`），即使当前正在生成/读取，「排队中」标签也会保持点亮
     （与当前状态标签同时高亮），不再只在状态本身为 queue 时才亮。
   - 若服务端（旧版）只给出 `live.queued` 计数而没有 `live.queue` 明细，面板显示
     「排队中 · N 个请求等待（服务端未提供明细）」，不会假装列表为空。
   - 服务端对应字段由 `serve/server.py` 的 `PriorityLock.waiters()` 与 `PriorityLock.current()` 生成
     （见该文件 `net_priority` 调度部分），请在启动器版本升级时确保服务端也已更新到带 `live.queue` / `live.current` 的版本。
   - 窗口默认尺寸从 1200×820 调整为 1200×860（最小 900×720），控制台高度占比 0.47 → 0.36，给监控面板的
     多 GPU / 排队列表留出空间；列表行数仍按实际面板高度自适应。

6. **所有窗口可自由调整大小（v1.0.4）**
   - `NameDialog`（重命名/命名）和 `MonitorSettingsDialog`（监控接口）从 `FixedDialog` 改为 `Sizable`，
     允许最大化/最小化；输入框、单选行、标签随窗口宽度伸缩，按钮固定在右下角并随窗口高度移动。
   - `ScanDialog`（模型扫描结果）保持可调整大小并显式启用最大化；最小尺寸从 640×400 放宽到 520×340。
   - 主窗口 `MainForm` 最小宽度从 1060 放宽到 900（最小高度保持 720，避免左侧卡片重叠），
     右侧控制台/日志/监控面板继续按比例自适应；监控面板内的 GPU/排队列表按实际高度自动截断并标注。
   - 所有自定义窗口的按钮/输入框位置都在 `Resize` 事件中重新计算，不依赖固定坐标。

7. **四向可拖动分栏条（v1.0.4）**
   - 左栏内部两条横向分栏条：模式选择/模型选择（`_sp1`，上下拖动交换高度）、模型选择/提示（`_sp2`，上下拖动调节模型列表高度）。
   - 左栏与右栏之间的竖向分栏条（`_spCol`）：左右拖动调节左栏宽度，左栏默认/最小 360（最大 640），
     同时保证右栏至少 420 宽；左栏卡片内的按钮、模型列表、文字都随左栏宽度伸缩。
   - 控制台与下方日志/监控之间的横向分栏条（`_spConsole`）：上下拖动调节控制台高度（最小 160，底部至少保留 334）。
   - 日志与监控之间的竖向分栏条（`_spLogMon`）：左右拖动调节日志/监控宽度（日志至少 200、监控至少 220）。
   - 分栏条样式与原底部滑块一致（30×2 小横条/竖条，悬停变亮、拖动变主题色）；横向条光标为 `SizeNS`，竖向条为 `SizeWE`。
   - 拖动结束把 `mode / model / left / console / log` 写入 `%LOCALAPPDATA%\StrataModel\layout.txt`，下次启动保持；
     窗口缩放时按新尺寸重新计算并自动夹紧到允许范围。

8. **版本**
   - `StrataModel.cs` 的程序集版本改为 `1.0.4.0`（`AssemblyVersion / AssemblyFileVersion / InformationalVersion`），
     窗口副标题显示 `· v1.0.4`；安装包版本同步为 `v1.0.4`。

## 与当前模型相关的配置文件（不在本目录，运行时数据）

- `C:\Strata\strata-qwen4-iq4xs.json`：本模型的运行配置。
  `display_name` / `aliases` = `Qwen 4 35BA3B Abliterated-UD-IQ4XS`，`vision.mmproj` 指向
  `I:\Strata-data\models\Qwen4-35B-A3B-IQ4_XS\mmproj-BF16.gguf`。
- `C:\Users\Administrator\AppData\Local\StrataModel\`：启动器自身状态（`models.txt` 新增模型列表、
  `hidden.txt` 隐藏项、`root.txt` 模型根目录、`layout.txt` 分栏高度）。
- `C:\Program Files\STRATA\StrataModel.exe.bak-20261214-abliterated`：替换前的原启动器。
- 说明：`app\Strata启动模型.exe` 与 `app\Strata卸载模型.exe` 的源码是原样反编译（其中硬编码的模型列表未改），
  桌面快捷方式用的是 `StrataModel.exe`。
