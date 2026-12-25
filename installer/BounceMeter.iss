; Compile from the same executable as the portable edition.
#define AppExe "BounceMeter.exe"
#define AppVersion GetStringFileInfo("..\" + AppExe, "ProductVersion")
#if AppVersion == ""
  #error Build BounceMeter.exe before compiling the installer.
#endif

[Setup]
; Keep this ID unchanged so future versions update the same per-user installation.
AppId={{A18E3172-27A2-46F0-A451-A0584D3E172B}
AppName=BounceMeter
AppVersion={#AppVersion}
AppPublisher=LisianLily
AppPublisherURL=https://github.com/LisianLily/BounceMeter
AppUpdatesURL=https://github.com/LisianLily/BounceMeter/releases
AppSupportURL=https://github.com/LisianLily/BounceMeter/issues
VersionInfoVersion={#AppVersion}.0
VersionInfoProductVersion={#AppVersion}.0
VersionInfoProductTextVersion={#AppVersion}
VersionInfoTextVersion={#AppVersion}
VersionInfoDescription=BounceMeter Setup
DefaultDirName={localappdata}\Programs\BounceMeter
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
DisableDirPage=yes
DisableReadyPage=no
UsePreviousTasks=yes
WizardStyle=modern
ShowLanguageDialog=no
LanguageDetectionMethod=uilanguage
UsePreviousLanguage=no
MinVersion=10.0.22000
SetupIconFile=..\assets\icon\BounceMeter.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName=BounceMeter
OutputDir=..
OutputBaseFilename=BounceMeter-Setup
Compression=lzma2
SolidCompression=yes
RestartApplications=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "zh"; MessagesFile: "compiler:Default.isl,ChineseSimplified.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "..\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\BounceMeter"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"
Name: "{userdesktop}\BounceMeter"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,BounceMeter}"; Flags: postinstall nowait skipifsilent
