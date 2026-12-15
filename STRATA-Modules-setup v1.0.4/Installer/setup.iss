; STRATA大语言模型启动器 - Inno Setup 脚本
; 重新编译: "C:\Program Files\Inno Setup 7\ISCC.exe" setup.iss

#define MyAppName "STRATA大语言模型启动器"
#define MyAppVersion "v1.0.4"
#define MyAppVersionNum "1.0.4"
#define MyAppPublisher "Strata"
#define MyAppExeName "StrataModel.exe"
#define MyAppId "{{2C7A9B4E-5D1F-4A6E-9C21-8B3D7E5F1A02}"

[Setup]
AppId={#MyAppId}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppComments=STRATA 本地大模型 · 启停与实时日志控制台
DefaultDirName={commonpf}\STRATA
DefaultGroupName=STRATA
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=dist
OutputBaseFilename=STRATA大语言模型启动器_{#MyAppVersion}_Setup
SetupIconFile=stage\icon.ico
UninstallDisplayIcon={app}\icon.ico
UninstallDisplayName={#MyAppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
AllowNoIcons=yes
VersionInfoVersion={#MyAppVersionNum}
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppName} 安装程序
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion={#MyAppVersionNum}

[Languages]
Name: "chs"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: checkedonce

[Files]
Source: "stage\StrataModel.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "stage\icon.ico"; DestDir: "{app}"; Flags: ignoreversion
Source: "stage\app\Strata启动模型.exe"; DestDir: "{app}\app"; Flags: ignoreversion
Source: "stage\app\Strata卸载模型.exe"; DestDir: "{app}\app"; Flags: ignoreversion

[InstallDelete]
; v1.0.1 自带的自解压卸载器，改由 Inno 的卸载器接管，升级时顺手清掉
Type: files; Name: "{app}\Uninstall.exe"

[Icons]
Name: "{commondesktop}\STRATA大语言模型启动器"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; IconFilename: "{app}\icon.ico"; Comment: "{#MyAppName}"; Tasks: desktopicon

[Run]
; v1.0.1 的自定义卸载登记（指向 Uninstall.exe），删掉，避免「应用和功能」里出现两条
Filename: "{cmd}"; Parameters: "/c reg delete ""HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\STRATA"" /f >nul 2>&1"; Flags: runhidden; StatusMsg: "清理旧版本的卸载登记..."
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent

[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  R: Integer;
begin
  { 升级时先关掉正在运行的界面 / 启动器，避免文件被占用 }
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM StrataModel.exe', '', SW_HIDE, ewWaitUntilTerminated, R);
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM Strata启动模型.exe', '', SW_HIDE, ewWaitUntilTerminated, R);
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM Strata卸载模型.exe', '', SW_HIDE, ewWaitUntilTerminated, R);
  Result := '';
end;
