; Siamak installer (Inno Setup 6). Built by build/publish.ps1 — don't run by hand unless
; artifacts/publish/Siamak.exe already exists.
;
; Per-user install: no admin rights, goes to %LocalAppData%\Programs\Siamak.

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif

[Setup]
AppId={{6B6E1C5A-3F2E-4E7B-9A51-5A1A7C0D3E11}
AppName=Siamak
AppVerName=Siamak {#AppVersion}
AppVersion={#AppVersion}
AppPublisher=Siamak
AppPublisherURL=https://github.com/AmirMS2004/siamak-desktopcat
AppSupportURL=https://github.com/AmirMS2004/siamak-desktopcat/issues
DefaultDirName={localappdata}\Programs\Siamak
DisableDirPage=auto
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\artifacts\installer
OutputBaseFilename=Siamak-Setup-{#AppVersion}
SetupIconFile=..\assets\brand\siamak.ico
LicenseFile=..\LICENSE
UninstallDisplayIcon={app}\Siamak.exe
UninstallDisplayName=Siamak
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "startup"; Description: "Start Siamak when I sign in to Windows"; GroupDescription: "Options:"
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Options:"; Flags: unchecked

[Files]
Source: "..\artifacts\publish\Siamak.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\CHANGELOG.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Siamak"; Filename: "{app}\Siamak.exe"
Name: "{autoprograms}\Siamak settings"; Filename: "{app}\Siamak.exe"; Parameters: "--settings"
Name: "{autodesktop}\Siamak"; Filename: "{app}\Siamak.exe"; Tasks: desktopicon

[Registry]
; same value the app writes for "Start with Windows" in its settings
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Siamak"; ValueData: """{app}\Siamak.exe"""; Tasks: startup

[Run]
Filename: "{app}\Siamak.exe"; Description: "Start Siamak now"; Flags: postinstall nowait skipifsilent

[UninstallRun]
Filename: "{cmd}"; Parameters: "/C taskkill /IM Siamak.exe /F"; Flags: runhidden; RunOnceId: "StopSiamak"
Filename: "{cmd}"; Parameters: "/C reg delete HKCU\Software\Microsoft\Windows\CurrentVersion\Run /v Siamak /f"; Flags: runhidden; RunOnceId: "RemoveAutostart"
