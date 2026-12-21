; Per-user installer for PulsePing (Inno Setup 6.3 or later, free: https://jrsoftware.org/isinfo.php).
; No admin rights: installs to %LOCALAPPDATA%\Programs\PulsePing for the current user only.
;
; Build it with build-installer.bat, or by hand:
;   iscc installer\PulsePing.iss
; Optional defines (iscc /D...):
;   /DSourceExe=<path>    the PulsePing.exe to package (default: ..\dist\PulsePing.exe)
;   /DAppVersion=<x.y.z>  version (default: the exe's product version)
;   /DSign                sign setup and uninstaller with the "pulseping" sign tool, which
;                         must be given as /Spulseping="<command with $f>" (see docs/signing.md)

#ifndef SourceExe
  #define SourceExe AddBackslash(SourcePath) + "..\dist\PulsePing.exe"
#endif

#if !FileExists(SourceExe)
  #error PulsePing.exe not found. Run build.bat first, or pass /DSourceExe=<path>.
#endif

#ifndef AppVersion
  #define AppVersion GetStringFileInfo(SourceExe, "ProductVersion")
#endif

#define AppName "PulsePing"
#define AppExe "PulsePing.exe"
#define AppUrl "https://github.com/Chathuranga97lj/pulseping"

[Setup]
; Never change AppId: Windows uses it to find an existing install for upgrades and uninstall.
AppId={{6B0E2C1A-6F3D-4F0B-9E57-5C2B7D4A1E90}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=PulsePing contributors
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
AppCopyright=Copyright (c) 2026 PulsePing contributors. MIT License.
VersionInfoVersion={#AppVersion}
VersionInfoProductVersion={#AppVersion}
VersionInfoDescription={#AppName} Setup

; Per user, no UAC prompt.
PrivilegesRequired=lowest
DefaultDirName={userpf}\{#AppName}
DisableDirPage=auto
DisableProgramGroupPage=yes
UsePreviousAppDir=yes

UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#AppExe}
SetupIconFile=..\src\PulsePing\Resources\app.ico
WizardStyle=modern
LicenseFile=..\LICENSE

; PulsePing runs in the tray; close it (via Restart Manager, forcibly if needed) before
; replacing or removing the exe, also during silent installs from winget.
CloseApplications=force
RestartApplications=no

MinVersion=10.0
ArchitecturesAllowed=x86compatible
OutputDir=..\dist
OutputBaseFilename={#AppName}-{#AppVersion}-setup
Compression=lzma2/max
SolidCompression=yes

#ifdef Sign
SignTool=pulseping
SignedUninstaller=yes
#endif

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceExe}"; DestDir: "{app}"; DestName: "{#AppExe}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"
Name: "{userdesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
; Stop PulsePing if it is still running from this folder (it may be hidden in the tray).
; A portable copy running from somewhere else is left alone. Win32_Process is used because
; this 32-bit uninstaller starts 32-bit PowerShell, which can't read a 64-bit process's Path.
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -NonInteractive -Command ""Get-CimInstance Win32_Process | Where-Object {{ $_.ExecutablePath -eq '{app}\{#AppExe}' } | ForEach-Object {{ Stop-Process -Id $_.ProcessId -Force }"""; Flags: runhidden waituntilterminated; RunOnceId: "StopPulsePing"

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  RunValue = 'PulsePing';

// Gets the exe path out of a Run-key command such as "C:\x\PulsePing.exe" --minimized
// (same rules as StartupHelper.ExePathFromCommand in the app).
function ExeFromCommand(Command: String): String;
var
  P: Integer;
begin
  Result := Trim(Command);
  if Result = '' then
    Exit;
  if Copy(Result, 1, 1) = '"' then
  begin
    Delete(Result, 1, 1);
    P := Pos('"', Result);
    if P > 0 then
      Result := Copy(Result, 1, P - 1);
  end
  else
  begin
    P := Pos(' ', Result);
    if P > 0 then
      Result := Copy(Result, 1, P - 1);
  end;
end;

// Removes "Start with Windows" if it points to this install, or to a copy that no longer
// exists. A portable copy elsewhere that still exists keeps its entry.
procedure RemoveRunEntry();
var
  Command, Exe: String;
begin
  if not RegQueryStringValue(HKCU, RunKey, RunValue, Command) then
    Exit;
  Exe := ExeFromCommand(Command);
  if (Exe = '') or (CompareText(Exe, ExpandConstant('{app}\{#AppExe}')) = 0) or not FileExists(Exe) then
    RegDeleteValue(HKCU, RunKey, RunValue);
end;

// Asks before deleting %APPDATA%\PulsePing\settings.ini. Silent uninstalls (winget) keep it.
procedure MaybeRemoveSettings();
var
  Dir: String;
begin
  Dir := ExpandConstant('{userappdata}\PulsePing');
  if not FileExists(Dir + '\settings.ini') then
    Exit;
  if UninstallSilent then
    Exit;
  if MsgBox('Do you also want to delete your PulsePing settings?' + #13#10#13#10 +
    Dir + '\settings.ini' + #13#10#13#10 +
    'Choose No to keep them for a later install or the portable PulsePing.exe.',
    mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
  begin
    DeleteFile(Dir + '\settings.ini');
    DeleteFile(Dir + '\error.log');
    RemoveDir(Dir);
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usPostUninstall then
  begin
    RemoveRunEntry();
    MaybeRemoveSettings();
  end;
end;
