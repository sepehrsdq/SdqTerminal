#define AppName "SdqTerminal"
#ifndef AppVersion
  #error AppVersion must be supplied by build-release.ps1 or the release workflow
#endif
#define AppPublisher "Sepehrsdq"
#define AppExeName "SdqTerminal.exe"
#define PublishDirectory "..\artifacts\publish\win-x64"

[Setup]
AppId={{A5BC0F01-F4CD-49C4-B85F-8B88ACDC4416}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={autopf}\Sepehrsdq\SdqTerminal
DefaultGroupName=SdqTerminal
UsePreviousAppDir=no
UsePreviousGroup=no
UninstallDisplayName=SdqTerminal
UninstallDisplayIcon={app}\{#AppExeName}
OutputDir=..\artifacts\release
OutputBaseFilename=SdqTerminal-Setup-{#AppVersion}-x64
SetupIconFile=..\src\SdqTerminal\Assets\SdqTerminal.ico
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
VersionInfoVersion={#AppVersion}.0
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
; Windows 10 1809 (build 17763) is the real floor: the ConPTY API exists only
; from that release, and the shipped Microsoft ConPTY host supports build 17763+.
MinVersion=10.0.17763
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

; Inno Setup's default wording does not name the requirement, and the same
; message is shown for both an unsupported Windows version and a non-64-bit system.
[Messages]
WindowsVersionNotSupported=SdqTerminal requires 64-bit Windows 10 version 1809 (build 17763) or newer.%n%nRun "winver" to check this computer's Windows version.

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"

[Files]
Source: "{#PublishDirectory}\{#AppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDirectory}\ConPty\*"; DestDir: "{app}\ConPty"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\SdqTerminal"; Filename: "{app}\{#AppExeName}"
Name: "{group}\Uninstall SdqTerminal"; Filename: "{uninstallexe}"
Name: "{autodesktop}\SdqTerminal"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "Launch SdqTerminal"; Flags: nowait postinstall skipifsilent

[InstallDelete]
Type: filesandordirs; Name: "{app}"

[UninstallDelete]
Type: filesandordirs; Name: "{app}"

[UninstallRun]
Filename: "{sys}\reg.exe"; Parameters: "delete ""HKCU\Software\Classes\Directory\shell\SdqTerminal"" /f"; Flags: runhidden; RunOnceId: "RemoveDirectoryShellMenu"
Filename: "{sys}\reg.exe"; Parameters: "delete ""HKCU\Software\Classes\Directory\Background\shell\SdqTerminal"" /f"; Flags: runhidden; RunOnceId: "RemoveBackgroundShellMenu"

[Code]
const
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{#SetupSetting("AppId")}_is1';

// A previous release may have registered this same AppId from a different
// folder. Ask the registry where it is instead of hard-coding any product
// name, then let its own uninstaller remove it so the upgrade stays clean.
function PreviousInstallLocation: String;
var
  Location: String;
begin
  Result := '';
  if RegQueryStringValue(HKLM64, UninstallKey, 'InstallLocation', Location) or
     RegQueryStringValue(HKLM, UninstallKey, 'InstallLocation', Location) or
     RegQueryStringValue(HKCU, UninstallKey, 'InstallLocation', Location) then
    Result := RemoveBackslashUnlessRoot(Location);
end;

procedure RemovePreviousInstall;
var
  PreviousDir, Uninstaller: String;
  ResultCode, Waited: Integer;
begin
  PreviousDir := PreviousInstallLocation;
  if (PreviousDir = '') or
     (CompareText(ExpandConstant('{app}'), PreviousDir) = 0) then
    Exit;
  Uninstaller := AddBackslash(PreviousDir) + 'unins000.exe';
  if not FileExists(Uninstaller) then
    Exit;
  if not Exec(Uninstaller, '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART', '',
       SW_HIDE, ewNoWait, ResultCode) then
    Exit;
  Waited := 0;
  while (Waited < 90000) and FileExists(Uninstaller) do
  begin
    Sleep(500);
    Waited := Waited + 500;
  end;
  { Let the previous uninstaller finish deleting its registry entry before
    this installation writes the shared uninstall key. }
  Sleep(3000);
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssInstall then
    RemovePreviousInstall;
end;
