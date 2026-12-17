#ifndef MyAppVersion
#define MyAppVersion "1.1.1"
#endif
#ifndef PublishDir
#define PublishDir "..\publish\win-x64"
#endif

[Setup]
AppId={{B4E8C1D2-7A55-4F03-9C6E-1D2A8B0F4E77}
AppName=mouscroller
AppVersion={#MyAppVersion}
AppVerName=mouscroller {#MyAppVersion}
DefaultDirName={localappdata}\Programs\mouscroller
DefaultGroupName=mouscroller
DisableProgramGroupPage=yes
UsePreviousAppDir=no
OutputDir=..\dist
OutputBaseFilename=mouscroller-{#MyAppVersion}
SetupIconFile=..\assets\app.ico
UninstallDisplayIcon={app}\mouscroller.exe
UninstallDisplayName=mouscroller
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
AppMutex=Local\mouscroller.Tray.v1
CloseApplications=yes
RestartApplications=no
VersionInfoVersion={#MyAppVersion}.0
VersionInfoProductName=mouscroller
VersionInfoDescription=mouscroller

[Languages]
Name: "chinesesimplified"; MessagesFile: "ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
chinesesimplified.DesktopIcon=创建桌面快捷方式
chinesesimplified.DesktopIconGroup=附加图标:
chinesesimplified.Launch=立即启动 mouscroller
chinesesimplified.AppComment=用鼠标滚轮在选定窗口之间循环切换
english.DesktopIcon=Create a desktop shortcut
english.DesktopIconGroup=Additional icons:
english.Launch=Launch mouscroller
english.AppComment=Switch between selected windows with the mouse wheel

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; GroupDescription: "{cm:DesktopIconGroup}"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "*.pdb"

[Icons]
Name: "{autoprograms}\mouscroller"; Filename: "{app}\mouscroller.exe"; Comment: "{cm:AppComment}"
Name: "{autodesktop}\mouscroller"; Filename: "{app}\mouscroller.exe"; Comment: "{cm:AppComment}"; Tasks: desktopicon

[Run]
Filename: "{app}\mouscroller.exe"; Description: "{cm:Launch}"; Flags: nowait postinstall skipifsilent
