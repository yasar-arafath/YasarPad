; YasarPad Inno Setup script
#define MyAppName "YasarPad"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "You"
#define MyAppExeName "YasarPad.exe"

[Setup]
AppId={{CB69BD7E-83D0-44BB-9573-513E016318E6}}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputBaseFilename=YasarPad-Setup
Compression=lzma
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64
SetupIconFile=Assets\yasar.ico

[Files]
; Point this to your published build output (see build steps below)
Source: "publish\YasarPad\YasarPad.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "Assets\yasar.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\YasarPad"; Filename: "{app}\YasarPad.exe"; IconFilename: "{app}\yasar.ico"
Name: "{commondesktop}\YasarPad"; Filename: "{app}\YasarPad.exe"; Tasks: desktopicon; IconFilename: "{app}\yasar.ico"

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Additional icons:"; Flags: unchecked

[Registry]
; Register .yasar ProgID and icon under HKCU (no admin needed). For all users, use HKLM but requires elevation.
Root: HKCU; Subkey: "Software\Classes\.yasar"; ValueType: string; ValueName: ""; ValueData: "YasarPad.yasar"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\YasarPad.yasar"; ValueType: string; ValueName: ""; ValueData: "Yasar file"
Root: HKCU; Subkey: "Software\Classes\YasarPad.yasar\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\yasar.ico"""
Root: HKCU; Subkey: "Software\Classes\YasarPad.yasar\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\YasarPad.exe"" ""%1"""

; Optional: add "Edit" verb
Root: HKCU; Subkey: "Software\Classes\YasarPad.yasar\shell\edit\command"; ValueType: string; ValueName: ""; ValueData: """{app}\YasarPad.exe"" ""%1"""

; Add to "Open with" for safety
Root: HKCU; Subkey: "Software\Classes\Applications\YasarPad.exe\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\YasarPad.exe"" ""%1"""

[Run]
Filename: "{app}\YasarPad.exe"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent
