; Inno Setup 6 Script for AnotherEverythingStart
#define MyAppName "AnotherEverythingStart"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "AnotherEverythingStart"
#define MyAppExeName "AnotherEverythingStart.exe"

[Setup]
AppId={{7A9E4C1B-5F82-4D3A-9E12-A8F4B2C9E101}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
LicenseFile=LICENSE
OutputDir=release
OutputBaseFilename=AnotherEverythingStart-Setup-{#MyAppVersion}
SetupIconFile=app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "autostart"; Description: "Start {#MyAppName} automatically when Windows starts"; GroupDescription: "Startup:"
Name: "everything"; Description: "Install Voidtools Everything via winget (required for instant file search, skips if already installed)"; GroupDescription: "Dependencies:"

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#MyAppName}"; ValueData: """{app}\{#MyAppExeName}"" --startup"; Flags: uninsdeletevalue; Tasks: autostart

[Run]
Filename: "schtasks.exe"; Parameters: "/Create /F /SC ONLOGON /TN ""{#MyAppName}"" /TR ""\""{app}\{#MyAppExeName}\"" --startup"""; Flags: runhidden; Tasks: autostart
Filename: "cmd.exe"; Parameters: "/c where winget >nul 2>&1 && (if not exist ""%ProgramFiles%\Everything\Everything.exe"" winget install --id voidtools.Everything --exact --accept-package-agreements --accept-source-agreements) && (if exist ""%ProgramFiles%\Everything\Everything.exe"" start """" ""%ProgramFiles%\Everything\Everything.exe"" -startup)"; StatusMsg: "Installing and starting Voidtools Everything..."; Flags: runhidden waituntilterminated; Tasks: everything
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "schtasks.exe"; Parameters: "/Delete /F /TN ""{#MyAppName}"""; Flags: runhidden; RunOnceId: "RemoveLogonTask"
