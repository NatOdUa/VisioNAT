; VisioNAT Windows per-user installer (Inno Setup 6).
#define MyAppName "VisioNAT"
#define MyAppVersion "2.5.0"
#define MyAppVersionMS 131076
#define MyAppVersionLS 131072
[Setup]
AppId={{2C498C64-BC73-48F3-B86B-53588671D4A7}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher=NAT (nertyog)
AppPublisherURL=https://visionat.nat.od.ua/
AppSupportURL=https://github.com/NatOdUa/VisioNAT/issues
DefaultDirName={localappdata}\VisioNAT\app
DefaultGroupName=VisioNAT
PrivilegesRequired=lowest
AppMutex=GameColorControl_Universal_Mutex_2026
CloseApplications=no
RestartApplications=no
OutputDir=..\..\artifacts
OutputBaseFilename=VisioNAT-2.5.0-windows-setup
SetupIconFile=..\..\app_icon.ico
LicenseFile=..\..\LICENSE
UninstallDisplayIcon={app}\VisioNAT.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
[Files]
Source: "..\..\rc_build\VisioNAT.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\app_icon.ico"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\tray_icon.ico"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\THIRD_PARTY_NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\CHANGELOG.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\README.ru.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\README.uk.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\SUPPORT.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\PRIVACY.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\app_icon.png"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\docs\USER_GUIDE.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "..\..\docs\USER_GUIDE.ru.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "..\..\docs\USER_GUIDE.uk.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "..\..\docs\INSTALL.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "..\..\docs\TROUBLESHOOTING.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "..\..\docs\UPDATES.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "..\..\docs\COMPATIBILITY.md"; DestDir: "{app}\docs"; Flags: ignoreversion
Source: "..\..\docs\images\*.png"; DestDir: "{app}\docs\images"; Flags: ignoreversion
[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Icons]
Name: "{group}\VisioNAT"; Filename: "{app}\VisioNAT.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\VisioNAT"; Filename: "{app}\VisioNAT.exe"; WorkingDir: "{app}"; Tasks: desktopicon
; No default desktop shortcut, autostart, post-install launch, unrelated registry deletion or user-config replacement.
[Code]
function PrepareToInstall(var NeedsRestart: Boolean): String;
var ExistingExe: String; MS, LS: Cardinal;
begin
  Result := '';
  ExistingExe := ExpandConstant('{app}\VisioNAT.exe');
  if FileExists(ExistingExe) then
  begin
    if not GetVersionNumbers(ExistingExe, MS, LS) then
      Result := 'Cannot verify existing VisioNAT version. Choose a separate folder.'
    else if (MS > {#MyAppVersionMS}) or ((MS = {#MyAppVersionMS}) and (LS > {#MyAppVersionLS})) then
      Result := 'A newer VisioNAT is installed. Downgrade refused. Choose a separate folder.';
  end;
end;

function InitializeSetup(): Boolean;
var Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release) and (Release >= 528040);
  if not Result then
    MsgBox('VisioNAT needs .NET Framework 4.8 or newer. Install it from Microsoft, then run setup again.', mbError, MB_OK);
end;


procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var Existing, Expected: String;
begin
  if CurUninstallStep = usUninstall then
  begin
    Expected := '"' + ExpandConstant('{app}\VisioNAT.exe') + '" -minimized';
    if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'GameColorControl', Existing) then
    begin
      if CompareText(Existing, Expected) = 0 then
      begin
        if not RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'GameColorControl') then
          Log('VisioNAT autostart cleanup failed; inspect HKCU Run.');
      end;
    end;
  end;
end;
