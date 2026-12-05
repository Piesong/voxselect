; VoxSelect per-user installer.
; Build with Inno Setup 6.7+ (or 7) and no administrator rights. This script intentionally
; installs into %LOCALAPPDATA% and never requests elevation.

#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif

#define MyAppName "VoxSelect"
#define MyAppPublisher "VoxSelect contributors"
#define MyAppURL "https://github.com/YOUR_GITHUB_USERNAME/voxselect"
#define MyAppExeName "VoxSelect.exe"

[Setup]
AppId={{7D5E3C64-93E7-4A8D-AB54-6D8D0D7C3F21}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}/issues
AppUpdatesURL={#MyAppURL}/releases
DefaultDirName={localappdata}\Programs\VoxSelect
DefaultGroupName=VoxSelect
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\dist
OutputBaseFilename=VoxSelect-Setup-{#MyAppVersion}
SetupIconFile=..\src\VoxSelect\Assets\VoxSelect.ico
UninstallDisplayIcon={app}\VoxSelect.exe
UninstallDisplayName={#MyAppName}
LicenseFile=..\LICENSE
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
MinVersion=10.0.17763
CloseApplications=yes
RestartApplications=no
SetupLogging=yes
VersionInfoVersion={#MyAppVersion}.0
VersionInfoProductName={#MyAppName}
VersionInfoDescription={#MyAppName} per-user installer
VersionInfoCompany={#MyAppPublisher}

[Languages]
; Inno Setup 6 does not ship a Simplified Chinese translation; the setup wizard
; stays in English while the app itself supports 简体中文.
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\dist\VoxSelect-install\VoxSelect.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\VoxSelect-install\VoxSelect.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\VoxSelect-install\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\VoxSelect-install\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\dist\VoxSelect-install\THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\VoxSelect"; Filename: "{app}\VoxSelect.exe"; WorkingDir: "{app}"
Name: "{group}\Uninstall VoxSelect"; Filename: "{uninstallexe}"
Name: "{autodesktop}\VoxSelect"; Filename: "{app}\VoxSelect.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\VoxSelect.exe"; Description: "{cm:LaunchProgram,VoxSelect}"; Flags: nowait postinstall skipifsilent
