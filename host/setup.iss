[Setup]
AppId=BVRemoteDesktop.Host.Alpha
AppName=BV Host
AppVersion=0.2.0-alpha
AppPublisher=BV Remote Desktop
AppSupportURL=https://github.com/jos3bv/BV-Remote-Desktop
DefaultDirName={localappdata}\Programs\BV Host
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
MinVersion=10.0.17763
AppMutex=Local\BVHostAlpha
SetupIconFile=..\work\display.ico
UninstallDisplayIcon={app}\BVHost.exe
OutputDir=..\out
OutputBaseFilename=BV-Host-0.2.0-alpha-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
LicenseFile=..\LICENSE

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Files]
Source: "..\work\stage\*"; DestDir: "{app}"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{userprograms}\BV Host"; Filename: "{app}\BVHost.exe"; WorkingDir: "{app}"

[Run]
Filename: "{app}\BVHost.exe"; Description: "Abrir BV Host"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}\Sunshine\config\credentials"
Type: files; Name: "{app}\Sunshine\config\sunshine_state.json"
Type: files; Name: "{app}\Sunshine\config\bv-admin.json"
Type: files; Name: "{app}\Sunshine\config\sunshine.log"
Type: dirifempty; Name: "{app}\Sunshine\config"
