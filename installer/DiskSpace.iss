; Inno Setup 6 script for DiskSpace.
; Build with:  installer\build-installer.ps1   (or:  ISCC.exe installer\DiskSpace.iss)
;
; Produces a per-user Windows installer (no admin rights required):
;   dist\DiskSpace-0.0.1-Setup.exe

#define AppName        "DiskSpace"
#define AppExeName     "DiskSpace.exe"
#define AppPublisher   "DiskSpace"
; Installer window/setup icon, resolved relative to this script (installer/).
#define AppIconFile    "..\Assets\App.ico"

#ifndef AppVersion
  #define AppVersion "0.0.1"
#endif
#ifndef SourceDir
  #define SourceDir "..\artifacts\publish"
#endif
#ifndef OutputDir
  #define OutputDir "..\dist"
#endif
#ifndef OutputBaseFilename
  #define OutputBaseFilename "DiskSpace-0.0.1-Setup"
#endif

[Setup]
; Unique, stable app id so upgrades/uninstall find the same product.
AppId={{d72df0fa-f588-4618-9810-ebd33f53cfd5}}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={localappdata}\Programs\{#AppName}
DefaultGroupName={#AppName}
; Per-user install; no elevation needed.
PrivilegesRequired=lowest
; 64-bit Windows app (self-contained win-x64 publish).
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#AppExeName}
OutputDir={#OutputDir}
OutputBaseFilename={#OutputBaseFilename}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupIconFile={#AppIconFile}
; Keep any user data; only remove what we installed.
CloseApplications=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
; Everything produced by `dotnet publish` (app + self-contained runtime).
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"; IconFilename: "{app}\{#AppExeName}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{userdesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; IconFilename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent
