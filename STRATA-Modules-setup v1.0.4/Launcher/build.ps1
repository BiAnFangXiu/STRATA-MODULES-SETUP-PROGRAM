# 构建 STRATA 启动器（需要 .NET Framework 4.8 引用程序集 + .NET SDK）
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$projects = @(
    (Join-Path $root 'src\StrataModel\StrataModel.csproj'),
    (Join-Path $root 'src\helpers\StartModel\StartModel.csproj'),
    (Join-Path $root 'src\helpers\UninstallModel\UninstallModel.csproj')
)
foreach ($p in $projects) {
    Write-Host "== build $p"
    dotnet build $p -c Release --nologo
    if ($LASTEXITCODE -ne 0) { throw "build failed: $p" }
}

# 把产物复制到 dist（Installer\build-installer.ps1 从这里取）
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null
Copy-Item (Join-Path $root 'src\StrataModel\bin\Release\net48\StrataModel.exe') (Join-Path $dist 'StrataModel.exe') -Force
foreach ($h in @('StartModel', 'UninstallModel')) {
    $out = Get-ChildItem (Join-Path $root "src\helpers\$h\bin\Release\net48") -Filter '*.exe' | Select-Object -First 1
    if ($out) { Copy-Item $out.FullName (Join-Path $dist $out.Name) -Force }
}
Write-Host 'build ok'
