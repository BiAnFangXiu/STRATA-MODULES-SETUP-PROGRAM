# 重新打包 STRATA大语言模型启动器 安装包（Inno Setup 7）
# 用法: powershell -ExecutionPolicy Bypass -File build-installer.ps1 [-Publish]
param([switch]$Publish)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$launcher = Join-Path (Split-Path $here -Parent) 'Launcher'

# 1. 从 Launcher\dist 同步程序到 stage（源码改了先跑 Launcher\build.ps1）
Copy-Item (Join-Path $launcher 'dist\StrataModel.exe') (Join-Path $here 'stage\StrataModel.exe') -Force
Copy-Item (Join-Path $launcher 'dist\Strata启动模型.exe') (Join-Path $here 'stage\app\Strata启动模型.exe') -Force
Copy-Item (Join-Path $launcher 'dist\Strata卸载模型.exe') (Join-Path $here 'stage\app\Strata卸载模型.exe') -Force
Copy-Item (Join-Path $launcher 'src\StrataModel\icon.ico') (Join-Path $here 'stage\icon.ico') -Force

# 2. 调 Inno Setup 7 编译
$iscc = 'C:\Program Files\Inno Setup 7\ISCC.exe'
if (-not (Test-Path $iscc)) { throw "找不到 Inno Setup 7: $iscc" }
Push-Location $here
try {
    & $iscc 'setup.iss'
    if ($LASTEXITCODE -ne 0) { throw "ISCC 失败，退出码 $LASTEXITCODE" }
} finally { Pop-Location }

$setup = Join-Path $here 'dist\STRATA大语言模型启动器_v1.0.4_Setup.exe'
$hash = (Get-FileHash $setup -Algorithm SHA256).Hash
Write-Host "build ok: $setup"
Write-Host "sha256 $hash"

if ($Publish) {
    # 只发布到存在的目录（旧机器上的 E: 盘副本已经不存在）
    foreach ($dir in @(
        'C:\Users\Administrator\Desktop',
        'E:\STB 1 DEEPSEEK WORKPLACE',
        'E:\STB 1 DEEPSEEK WORKPLACE\_strata_gui_build\installer\dist'
    )) {
        if (-not (Test-Path -LiteralPath $dir)) { continue }
        $dst = Join-Path $dir (Split-Path $setup -Leaf)
        Copy-Item -LiteralPath $setup -Destination $dst -Force
        Write-Host "published: $dst"
    }
}
