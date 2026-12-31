; SongIsland setup. Build it with scripts\build-installer.ps1 (needs Inno Setup 6).
; Installs for the current user only, so it never asks for administrator rights.

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#define RunKey "Software\Microsoft\Windows\CurrentVersion\Run"

[Setup]
AppId={{7C1B6E52-3B0E-4C57-9C55-0F6B0B7E2A91}
AppName=SongIsland
AppVersion={#AppVersion}
AppVerName=SongIsland {#AppVersion}
AppPublisher=SongIsland contributors
AppPublisherURL=https://github.com/PhoenixGoDdev/songisland
AppSupportURL=https://github.com/PhoenixGoDdev/songisland/issues
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\SongIsland
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
LicenseFile=..\LICENSE
SetupIconFile=..\assets\icon.ico
UninstallDisplayIcon={app}\SongIsland.exe
OutputDir=..\artifacts\installer
OutputBaseFilename=SongIsland-Setup-{#AppVersion}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; the running app is closed in [Code] instead
CloseApplications=no

[Tasks]
Name: "startup"; Description: "Start SongIsland when I sign in to Windows"
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Files]
Source: "..\artifacts\app\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\SongIsland"; Filename: "{app}\SongIsland.exe"
Name: "{autodesktop}\SongIsland"; Filename: "{app}\SongIsland.exe"; Tasks: desktopicon

[Registry]
; The same value the "Start with Windows" switch in Settings reads and writes.
Root: HKCU; Subkey: "{#RunKey}"; ValueType: string; ValueName: "SongIsland"; ValueData: """{app}\SongIsland.exe"" --background"; Tasks: startup

[Run]
Filename: "{app}\SongIsland.exe"; Description: "Start SongIsland now"; Flags: nowait postinstall skipifsilent

[Code]
var
  StartupSynced: Boolean;

procedure CloseApp;
var
  Code: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM SongIsland.exe', '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

{ When updating, the checkbox shows what is set now (it may have been changed in Settings). }
procedure CurPageChanged(CurPageID: Integer);
begin
  if (CurPageID = wpSelectTasks) and not StartupSynced then
  begin
    StartupSynced := True;
    if FileExists(ExpandConstant('{app}\SongIsland.exe')) and (ExpandConstant('{param:TASKS|-}') = '-') then
    begin
      if RegValueExists(HKCU, '{#RunKey}', 'SongIsland') then
        WizardSelectTasks('startup')
      else
        WizardSelectTasks('!startup');
    end;
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  CloseApp;
  Result := '';
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if (CurStep = ssPostInstall) and not WizardIsTaskSelected('startup') then
    RegDeleteValue(HKCU, '{#RunKey}', 'SongIsland');
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    CloseApp;
    RegDeleteValue(HKCU, '{#RunKey}', 'SongIsland');
  end;
end;
