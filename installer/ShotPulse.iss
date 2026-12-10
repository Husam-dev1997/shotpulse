; ShotPulse per-user installer (no admin rights needed). Built in CI with Inno Setup 6:
;   ISCC.exe /DAppVersion=0.1.2 /DPayloadDir=..\out-setup installer\ShotPulse.iss
#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef PayloadDir
  #define PayloadDir "..\out-setup"
#endif

[Setup]
AppId={{B3C1D5E2-7A44-4F0B-9C6E-5A1E2D8F7C31}
AppName=ShotPulse
AppVersion={#AppVersion}
AppPublisher=Husam Al-Ali
AppPublisherURL=https://github.com/Husam-dev1997/shotpulse
AppSupportURL=https://github.com/Husam-dev1997/shotpulse/issues
DefaultDirName={localappdata}\Programs\ShotPulse
DefaultGroupName=ShotPulse
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
OutputDir=..\installer-out
OutputBaseFilename=ShotPulse-Setup-{#AppVersion}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.26100
UninstallDisplayIcon={app}\ShotPulse.exe
LicenseFile=..\LICENSE

[Tasks]
Name: "installcfg"; Description: "Set up the CS2 integration (copies one config file into your CS2 folder)"; GroupDescription: "CS2:"
Name: "startwithwindows"; Description: "Start ShotPulse with Windows (as a small always-on-top badge)"; GroupDescription: "Startup:"
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"; Flags: unchecked

[Files]
Source: "{#PayloadDir}\ShotPulse.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\gamestate_integration_haptics.cfg"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\ShotPulse"; Filename: "{app}\ShotPulse.exe"
Name: "{group}\Uninstall ShotPulse"; Filename: "{uninstallexe}"
Name: "{userdesktop}\ShotPulse"; Filename: "{app}\ShotPulse.exe"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "ShotPulse"; ValueData: """{app}\ShotPulse.exe"" --background"; Flags: uninsdeletevalue; Tasks: startwithwindows

[Run]
Filename: "{app}\ShotPulse.exe"; Description: "Launch ShotPulse now"; Flags: nowait postinstall skipifsilent

[Code]
var
  CfgDir: string;

// Close any running ShotPulse (also the old Cs2Haptics.exe name) so install, upgrade and uninstall never get stuck.
procedure StopApp;
var
  R: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM ShotPulse.exe', '', SW_HIDE, ewWaitUntilTerminated, R);
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/F /IM Cs2Haptics.exe', '', SW_HIDE, ewWaitUntilTerminated, R);
  Sleep(500);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  StopApp;
  Result := '';
end;

function InitializeUninstall: Boolean;
begin
  StopApp;
  Result := True;
end;

function TryLibrary(Lib: string): Boolean;
var
  Dir: string;
begin
  Dir := Lib + '\steamapps\common\Counter-Strike Global Offensive\game\csgo\cfg';
  Result := DirExists(Dir);
  if Result then CfgDir := Dir;
end;

// Find the CS2 cfg folder: the main Steam folder first, then every Steam library listed in libraryfolders.vdf.
function FindCs2Cfg: Boolean;
var
  Steam, Line, Path: string;
  Lines: TArrayOfString;
  I, P: Integer;
begin
  Result := False;
  if not RegQueryStringValue(HKCU, 'Software\Valve\Steam', 'SteamPath', Steam) then Exit;
  StringChangeEx(Steam, '/', '\', True);
  if TryLibrary(Steam) then begin Result := True; Exit; end;
  if LoadStringsFromFile(Steam + '\steamapps\libraryfolders.vdf', Lines) then
    for I := 0 to GetArrayLength(Lines) - 1 do
    begin
      Line := Lines[I];
      P := Pos('"path"', Line);
      if P > 0 then
      begin
        Line := Copy(Line, P + 6, Length(Line));
        P := Pos('"', Line);
        if P > 0 then
        begin
          Delete(Line, 1, P);
          P := Pos('"', Line);
          if P > 0 then
          begin
            Path := Copy(Line, 1, P - 1);
            StringChangeEx(Path, '\\', '\', True);
            if TryLibrary(Path) then begin Result := True; Exit; end;
          end;
        end;
      end;
    end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Src, Dst: string;
begin
  if (CurStep = ssPostInstall) and WizardIsTaskSelected('installcfg') then
  begin
    if FindCs2Cfg then
    begin
      Src := ExpandConstant('{app}\gamestate_integration_haptics.cfg');
      Dst := CfgDir + '\gamestate_integration_haptics.cfg';
      if FileCopy(Src, Dst, False) then
        RegWriteStringValue(HKCU, 'Software\ShotPulse', 'CfgPath', Dst)
      else
        SuppressibleMsgBox('Could not copy the CS2 config. Copy gamestate_integration_haptics.cfg from the install folder into your CS2 game\csgo\cfg folder yourself.', mbInformation, MB_OK, IDOK);
    end
    else
      SuppressibleMsgBox('Counter-Strike 2 was not found, so the CS2 config was not installed. Copy gamestate_integration_haptics.cfg from the install folder into your CS2 game\csgo\cfg folder, then restart CS2.', mbInformation, MB_OK, IDOK);
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Cfg: string;
begin
  if CurUninstallStep = usUninstall then
  begin
    if RegQueryStringValue(HKCU, 'Software\ShotPulse', 'CfgPath', Cfg) then
      DeleteFile(Cfg);
    RegDeleteKeyIncludingSubkeys(HKCU, 'Software\ShotPulse');
    DeleteFile(ExpandConstant('{userappdata}\ShotPulse\settings.json'));
    RemoveDir(ExpandConstant('{userappdata}\ShotPulse'));
  end;
end;
