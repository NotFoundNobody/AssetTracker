; AssetTracker installer. Version comes from the workflow.
#ifndef MyVersion
  #define MyVersion "1.0.0"
#endif

[Setup]
AppId={{8F3A2B41-7C6D-4E2A-9B1F-AssetTracker}}
AppName=AssetTracker
AppVersion={#MyVersion}
AppPublisher=NotFoundNobody
DefaultDirName={autopf}\AssetTracker
DefaultGroupName=AssetTracker
DisableProgramGroupPage=yes
OutputDir=..\release
OutputBaseFilename=AssetTracker-v{#MyVersion}-setup
SetupIconFile=..\UI\AssetTracker.ico
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\AssetTracker"; Filename: "{app}\AssetTracker.exe"
Name: "{autodesktop}\AssetTracker"; Filename: "{app}\AssetTracker.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\AssetTracker.exe"; Description: "Launch AssetTracker"; Flags: nowait postinstall skipifsilent
