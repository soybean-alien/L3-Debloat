; L3 Debloat by soybean_alien
; GPL-3.0 License
;
; Build with installer\build.ps1, which publishes the app first.
; Lian Li's artwork is left out. /DPrivate keeps it, for a PC that already has it: never publish that one.

#define AppName "L3 Debloat"
#define AppExe "L3Debloat.exe"
#ifndef AppVersion
  #error Build this with build.ps1
#endif

[Setup]
AppId={{0C0F6B55-6E0E-4B0B-9E5A-3B8D7A2C41F3}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=soybean_alien
AppPublisherURL=https://github.com/soybean-alien
AppComments=Unofficial. Not affiliated with Lian Li.
DefaultDirName={autopf}\{#AppName}
DisableDirPage=yes
DisableProgramGroupPage=yes
LicenseFile=..\LICENSE
SetupIconFile=..\assets\L3Debloat.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
VersionInfoVersion={#AppVersion}
VersionInfoCompany=soybean_alien
VersionInfoDescription={#AppName} installer
VersionInfoProductName={#AppName}
; Setup asks for the app to be closed and never forces it: stopping it in the middle of a picture can jam the screen.
AppMutex=L3Debloat.SingleInstance
CloseApplications=no
#ifdef Private
OutputBaseFilename=L3-Debloat-Setup-{#AppVersion}-private
OutputDir=..\artifacts\private
#else
OutputBaseFilename=L3-Debloat-Setup-{#AppVersion}
OutputDir=..\artifacts\installer
#endif

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "autostart"; Description: "Start L3 Debloat with Windows, in the tray"
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"

[Files]
#ifdef Private
Source: "..\artifacts\publish\*"; DestDir: "{app}"; Excludes: "settings.json"; Flags: ignoreversion recursesubdirs createallsubdirs
#else
Source: "..\artifacts\publish\*"; DestDir: "{app}"; Excludes: "settings.json,\themes\88006,\themes\88006-inverted"; Flags: ignoreversion recursesubdirs createallsubdirs
#endif
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
#ifdef Private
; Moves an earlier copy's settings over. Settings already installed always win.
Source: "{src}\settings.json"; DestDir: "{app}"; Flags: external skipifsourcedoesntexist onlyifdoesntexist
#endif

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\drivers\PawnIO_setup.exe"; StatusMsg: "Installing the sensor driver (PawnIO)..."; Check: NoSensorDriver; Flags: waituntilterminated skipifsilent
Filename: "{app}\{#AppExe}"; Parameters: "--autostart-on"; Tasks: autostart; Flags: runhidden waituntilterminated; StatusMsg: "Setting up start with Windows..."
Filename: "{app}\{#AppExe}"; Description: "Start {#AppName} now"; Flags: postinstall nowait skipifsilent runascurrentuser

[UninstallRun]
Filename: "{sys}\schtasks.exe"; Parameters: "/Delete /TN ""{#AppName}"" /F"; RunOnceId: "Autostart"; Flags: runhidden waituntilterminated

[UninstallDelete]
Type: files; Name: "{app}\settings.json"

[Code]
function NoSensorDriver: Boolean;
begin
  Result := not RegKeyExists(HKLM64, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO');
end;
