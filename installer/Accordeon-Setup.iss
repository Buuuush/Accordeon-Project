; Installation pour l'utilisateur courant, sans droits administrateur.
; Prérequis : exécuter publish.ps1 (ou « dotnet publish src/Accordeon_Project.App -c Release -o publish »)
; avant de compiler ce script avec Inno Setup 6.
[Setup]
AppId={{7C1E5C0A-3B7D-4E57-9C55-ACC0DE000002}
AppName=Accordéo
AppVersion=1.0.0
DefaultDirName={localappdata}\Programs\Accordeo
DefaultGroupName=Accordéo
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=Output
OutputBaseFilename=Accordeo-Setup
Compression=lzma2
SolidCompression=yes
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\Accordeon_Project.App.exe
; Décommenter dès qu'un fichier installer\icon.ico existe :
; SetupIconFile=icon.ico

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "bureau"; Description: "Créer un raccourci sur le Bureau"

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\Accordéo"; Filename: "{app}\Accordeon_Project.App.exe"
Name: "{userdesktop}\Accordéo"; Filename: "{app}\Accordeon_Project.App.exe"; Tasks: bureau

[Run]
Filename: "{app}\Accordeon_Project.App.exe"; Description: "Lancer Accordéo"; Flags: nowait postinstall skipifsilent