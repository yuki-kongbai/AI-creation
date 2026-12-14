#ifndef AppVersion
#define AppVersion "1.0.1"
#endif
#ifndef PayloadPath
#define PayloadPath "..\dist\app-1.0.1"
#endif
[Setup]
#ifdef TestInstall
AppId={{A067219A-503F-46DE-9E52-0E47051261BE}
AppName=大肥鱼安装测试
#else
AppId={{CB6CA913-C675-47C1-A826-7E4B612D077A}
AppName=大肥鱼
#endif
AppVersion={#AppVersion}
AppPublisher=大肥鱼
DefaultDirName={localappdata}\Programs\Dafeiyu
DefaultGroupName=大肥鱼
PrivilegesRequired=lowest
#ifdef TestInstall
OutputDir=..\tools\installer-test
#else
OutputDir=..\dist
#endif
OutputBaseFilename=Dafeiyu-Setup-{#AppVersion}-x64
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\Dafeiyu.exe
SetupIconFile=..\assets\fix-sit-blink\pet.ico
CloseApplications=yes
RestartApplications=no
[Languages]
Name: "chinesesimp"; MessagesFile: "ChineseSimplified.isl"
[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; Flags: checkedonce
[Files]
Source: "{#PayloadPath}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{group}\大肥鱼"; Filename: "{app}\Dafeiyu.exe"
Name: "{autodesktop}\大肥鱼"; Filename: "{app}\Dafeiyu.exe"; Tasks: desktopicon
[Registry]
#ifndef TestInstall
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Dafeiyu"; Flags: uninsdeletevalue
#endif
[Run]
Filename: "{app}\Dafeiyu.exe"; Description: "启动大肥鱼"; Flags: nowait postinstall skipifsilent
