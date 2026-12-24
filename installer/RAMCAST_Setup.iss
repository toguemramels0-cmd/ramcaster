; ============================================================================
;  RAMCAST - Script Inno Setup
;  Génère RAMCAST_Setup.exe à partir des binaires publiés (dotnet publish).
;  Compilation : ouvrez ce fichier avec Inno Setup Compiler puis Build > Compile
;  (ou en ligne de commande : ISCC.exe RAMCAST_Setup.iss)
; ============================================================================

#define MyAppName "RAMCAST"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "RAMCAST"
#define MyAppExeName "RAMCAST.exe"
; Dossier contenant le résultat de : dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
#define PublishDir "..\RAMCAST\bin\Release\net8.0-windows10.0.19041.0\win-x64\publish"

[Setup]
AppId={{8A6F0B2E-1D3C-4E5A-9F0B-2C3D4E5F6A7B}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=..\output
OutputBaseFilename=RAMCAST_Setup
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
; 64 bits uniquement, Windows 10 1809+ et Windows 11
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
PrivilegesRequired=admin
UninstallDisplayIcon={app}\{#MyAppExeName}
SetupIconFile=..\RAMCAST\Assets\ramcast.ico

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; Description: "Créer une icône sur le Bureau"; GroupDescription: "Icônes supplémentaires :"; Flags: unchecked

[Files]
; Copie TOUT le contenu publié (exe autonome .NET + dossier engines\ avec
; adb.exe, scrcpy.exe, ffmpeg.exe, uxplay.exe) — rien d'autre à installer
; sur la machine cible.
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\Désinstaller {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Lancer {#MyAppName}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}"

; Détection Windows 10/11 : le MinVersion ci-dessus bloque déjà toute
; installation sur un OS antérieur. Message clair si l'utilisateur essaie :
[Code]
function InitializeSetup(): Boolean;
begin
  if not IsWin64 then
  begin
    MsgBox('RAMCAST nécessite une version 64 bits de Windows 10 ou Windows 11.', mbCriticalError, MB_OK);
    Result := False;
  end
  else
    Result := True;
end;
