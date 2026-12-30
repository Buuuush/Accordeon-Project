; Installation pour l'utilisateur courant, sans droits administrateur.
[Setup]
AppId={{7C1E5C0A-3B7D-4E57-9C55-ACC0DE000001}
AppName=Accordéo
AppVersion=1.0.0
DefaultDirName={localappdata}\Programs\Accordeo
DefaultGroupName=Accordéo
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=installateur
OutputBaseFilename=Accordeo-Installation
Compression=lzma2
SolidCompression=yes
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\Accordeon_Project.App.exe

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "bureau"; Description: "Créer un raccourci sur le Bureau"

[Files]
Source: "publication\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\Accordéo"; Filename: "{app}\Accordeon_Project.App.exe"
Name: "{userdesktop}\Accordéo"; Filename: "{app}\Accordeon_Project.App.exe"; Tasks: bureau

[Run]
Filename: "{app}\Accordeon_Project.App.exe"; Description: "Lancer Accordéo"; Flags: nowait postinstall skipifsilent
