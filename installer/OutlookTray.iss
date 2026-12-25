#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef PublishDir
  #define PublishDir "..\src\OutlookTray\bin\Release\net10.0-windows\win-x64\publish"
#endif
#define AppExe "OutlookTray.exe"

[Setup]
AppId=NickGuo.OutlookTray
AppName=OutlookTray
AppVersion={#AppVersion}
AppPublisher=Nick Guo
AppPublisherURL=https://github.com/nkguo/outlooktray
DefaultDirName={localappdata}\Programs\OutlookTray
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.17763
DisableProgramGroupPage=yes
WizardStyle=modern
SetupIconFile=..\src\OutlookTray\Assets\OutlookTray.ico
UninstallDisplayIcon={app}\{#AppExe}
OutputDir={#PublishDir}
OutputBaseFilename=OutlookTray-{#AppVersion}-Setup-x64
Compression=lzma2
SolidCompression=yes
CloseApplications=no
RestartApplications=no

LanguageDetectionMethod=uilanguage
UsePreviousLanguage=no
ShowLanguageDialog=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "zh"; MessagesFile: "Languages\ChineseSimplified.isl"

[CustomMessages]
en.StartTask=Start OutlookTray when I sign in to Windows
zh.StartTask=登录 Windows 时自动运行 OutlookTray
en.Shortcut=OutlookTray Settings
zh.Shortcut=OutlookTray 设置
en.LaunchSettings=Open OutlookTray settings
zh.LaunchSettings=打开 OutlookTray 设置
en.Platform=A desktop version of Windows that supports the new Outlook is required.
zh.Platform=需要支持新版 Outlook 的 Windows 桌面环境。
en.RuntimePage=Install the desktop runtime
zh.RuntimePage=安装运行环境
en.RuntimeDownload=Downloading .NET 10 Desktop Runtime (x64) from Microsoft…
zh.RuntimeDownload=正在从 Microsoft 下载 .NET 10 桌面运行时 (x64)…
en.RuntimeConfirm=Setup needs to download and install Microsoft .NET 10 Desktop Runtime (x64). Windows may ask for administrator permission. Continue?
zh.RuntimeConfirm=需要在线下载并安装 Microsoft .NET 10 桌面运行时 (x64)。系统可能请求管理员权限。是否继续？
en.RuntimeMissing=The required .NET 10 Desktop Runtime is missing.
zh.RuntimeMissing=未安装必需的 .NET 10 桌面运行时。
en.RuntimeInvalid=The runtime download or verification failed.
zh.RuntimeInvalid=运行时下载或校验失败。
en.RuntimeLaunch=Could not start the runtime installer.
zh.RuntimeLaunch=运行时安装未能启动。
en.RuntimeRestart=Restart Windows and run Setup again.
zh.RuntimeRestart=请重启 Windows 后再次运行安装程序。
en.RuntimeFailed=The runtime installation could not be verified. Exit code
zh.RuntimeFailed=运行时安装未完成或未通过检测，退出码
en.CloseApp=Exit OutlookTray and try again.
zh.CloseApp=请先退出 OutlookTray 后重试。

[Tasks]
Name: "autostart"; Description: "{cm:StartTask}"

[Files]
Source: "{#PublishDir}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"

[Icons]
Name: "{userprograms}\{cm:Shortcut}"; Filename: "{app}\{#AppExe}"; Parameters: "--settings"; WorkingDir: "{app}"

[Run]
Filename: "{app}\{#AppExe}"; Parameters: "--settings"; Flags: nowait; Check: IsUpdate
Filename: "{app}\{#AppExe}"; Parameters: "--stop"; Flags: runhidden waituntilterminated; Check: not IsUpdate
Filename: "{app}\{#AppExe}"; Parameters: "--settings"; Description: "{cm:LaunchSettings}"; Flags: nowait postinstall skipifsilent

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  RuntimeUrl = 'https://builds.dotnet.microsoft.com/dotnet/WindowsDesktop/10.0.16/windowsdesktop-runtime-10.0.16-win-x64.exe';
  RuntimeHash = 'cb64d47d25e65b95d9a33acacabc8742bf432db2cc687e0642765566fc3a3fd3';

var
  Download: TDownloadWizardPage;

function IsUpdate: Boolean;
begin
  Result := ExpandConstant('{param:OUTLOOKTRAYUPDATE|0}') = '1';
end;

function HasDesktopRuntime: Boolean;
var
  Base, Path: String;
  Find: TFindRec;
begin
  Result := False;
  if not RegQueryStringValue(HKLM32, 'SOFTWARE\dotnet\Setup\InstalledVersions\x64', 'InstallLocation', Base) then
    Base := ExpandConstant('{commonpf64}\dotnet');
  Base := AddBackslash(Base);
  if not FileExists(Base + 'dotnet.exe') then exit;
  Path := Base + 'shared\Microsoft.WindowsDesktop.App\';
  if FindFirst(Path + '10.0.*', Find) then
  try
    repeat
      if (StrToIntDef(Copy(Find.Name, 6, 12), -1) >= 0) and
         FileExists(Path + Find.Name + '\PresentationFramework.dll') and
         FileExists(Path + Find.Name + '\System.Windows.Forms.dll') and
         FileExists(Base + 'shared\Microsoft.NETCore.App\' + Find.Name + '\coreclr.dll') then
      begin
        Result := True;
        exit;
      end;
    until not FindNext(Find);
  finally
    FindClose(Find);
  end;
end;

function InitializeSetup: Boolean;
var
  Version: TWindowsVersion;
begin
  GetWindowsVersionEx(Version);
  Result := (Version.ProductType = 1) and FileExists(ExpandConstant('{win}\explorer.exe'));
  if not Result then
    MsgBox(CustomMessage('Platform'), mbError, MB_OK);
end;

procedure InitializeWizard;
begin
  Download := CreateDownloadPage(CustomMessage('RuntimePage'), CustomMessage('RuntimeDownload'), nil);
end;

function StartupCommand: String;
begin
  Result := '"' + ExpandConstant('{app}\{#AppExe}') + '" --startup';
end;

procedure RemoveStartup;
var
  Value: String;
begin
  if RegQueryStringValue(HKCU, RunKey, 'OutlookTray', Value) and
     (CompareText(Value, StartupCommand) = 0) then
    RegDeleteValue(HKCU, RunKey, 'OutlookTray');
end;

function StopRunning: Boolean;
var
  Code: Integer;
  Exe: String;
begin
  Exe := ExpandConstant('{app}\{#AppExe}');
  Result := True;
  if FileExists(Exe) and HasDesktopRuntime then
  begin
    Result := Exec(Exe, '--stop', '', SW_HIDE, ewWaitUntilTerminated, Code) and (Code = 0);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
begin
  Result := '';
  if not HasDesktopRuntime then
  begin
    if SuppressibleMsgBox(CustomMessage('RuntimeConfirm'),
      mbConfirmation, MB_YESNO, IDYES) <> IDYES then
    begin
      Result := CustomMessage('RuntimeMissing');
      exit;
    end;
    Download.Clear;
    Download.Add(RuntimeUrl, 'desktop-runtime.exe', RuntimeHash);
    Download.Show;
    try
      try
        Download.Download;
      except
        Result := CustomMessage('RuntimeInvalid') + #13#10 + GetExceptionMessage;
        exit;
      end;
    finally
      Download.Hide;
    end;
    if not Exec(ExpandConstant('{tmp}\desktop-runtime.exe'), '/install /passive /norestart',
      '', SW_SHOW, ewWaitUntilTerminated, Code) then
    begin
      Result := CustomMessage('RuntimeLaunch') + SysErrorMessage(Code);
      exit;
    end;
    if Code = 3010 then
    begin
      NeedsRestart := True;
      Result := CustomMessage('RuntimeRestart');
      exit;
    end;
    if ((Code <> 0) and (Code <> 1638)) or not HasDesktopRuntime then
    begin
      Result := CustomMessage('RuntimeFailed') + ' ' + IntToStr(Code);
      exit;
    end;
  end;
  if not StopRunning then Result := CustomMessage('CloseApp');
end;

procedure CurStepChanged(Step: TSetupStep);
begin
  if Step = ssPostInstall then
  begin
    if WizardIsTaskSelected('autostart') then
      RegWriteStringValue(HKCU, RunKey, 'OutlookTray', StartupCommand)
    else RemoveStartup;
  end;
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
var
  Code: Integer;
begin
  if Step = usUninstall then
  begin
    StopRunning;
    if HasDesktopRuntime then
      Exec(ExpandConstant('{app}\{#AppExe}'), '--remove-notifications', '', SW_HIDE, ewWaitUntilTerminated, Code);
    RemoveStartup;
  end;
end;
