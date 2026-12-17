#ifndef MyAppVersion
#define MyAppVersion "1.0.0"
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
VersionInfoVersion=1.0.0.0
VersionInfoProductName=mouscroller
VersionInfoDescription=mouscroller 安装程序

[Languages]
Name: "chinesesimplified"; MessagesFile: "ChineseSimplified.isl"

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; GroupDescription: "附加图标:"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "*.pdb"

[Icons]
Name: "{autoprograms}\mouscroller"; Filename: "{app}\mouscroller.exe"; Comment: "用鼠标滚轮在选定窗口之间循环切换"
Name: "{autodesktop}\mouscroller"; Filename: "{app}\mouscroller.exe"; Comment: "用鼠标滚轮在选定窗口之间循环切换"; Tasks: desktopicon

[Run]
Filename: "{app}\mouscroller.exe"; Description: "立即启动 mouscroller"; Flags: nowait postinstall skipifsilent
