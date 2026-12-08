#define AppName "Sentinel"
#define AppVersion "0.1.0-preview"
#define PublishDir "..\src\Sentinel.UI\bin\Release\net10.0-windows\win-x64\publish"
#define BrandIcon "..\src\Sentinel.UI\Assets\Sentinel.ico"

[Setup]
AppId={{A3ED23F5-6A6D-4D44-A274-48A847C89B17}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName=Sentinel Preview 0.1.0
AppPublisher=Sentinel
DefaultDirName={localappdata}\Programs\Sentinel
DefaultGroupName=Sentinel
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64
SetupIconFile={#BrandIcon}
UninstallDisplayIcon={app}\Sentinel.UI.exe
WizardImageFile=SentinelWizardImage.bmp
WizardSmallImageFile=SentinelWizardSmallImage.bmp
WizardImageBackColor=clWhite
WizardSmallImageBackColor=clWhite
WizardStyle=modern
OutputDir=..\artifacts\installer
OutputBaseFilename=Sentinel-Windows-Preview-Setup
Compression=lzma2
SolidCompression=yes
CloseApplications=yes

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; Description: "Créer un raccourci sur le Bureau"; GroupDescription: "Raccourcis :"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Sentinel Preview"; Filename: "{app}\Sentinel.UI.exe"; IconFilename: "{app}\Sentinel.UI.exe"
Name: "{autodesktop}\Sentinel Preview"; Filename: "{app}\Sentinel.UI.exe"; IconFilename: "{app}\Sentinel.UI.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\Sentinel.UI.exe"; Description: "Lancer Sentinel Preview"; Flags: postinstall nowait skipifsilent
