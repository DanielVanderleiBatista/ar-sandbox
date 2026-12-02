; Instalador da AR Sandbox (Inno Setup 6)
; Gera ArSandbox-Setup.exe com atalho na área de trabalho e desinstalador.

#define AppName "AR Sandbox"
#define AppVersion "0.3.1"
#define AppExe "ArSandbox.exe"
#define BuildDir "..\ArSandbox\bin\Release\net48"

[Setup]
AppId={{8C1B7E2A-5F43-4D8B-9C61-3E2A7D9B4F10}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Daniel Vanderlei Batista
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
UninstallDisplayIcon={app}\{#AppExe}
SetupIconFile=..\ArSandbox\Assets\app.ico
OutputDir=output
OutputBaseFilename=ArSandbox-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin

[Languages]
Name: "ptbr"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "Criar atalho na área de trabalho"; GroupDescription: "Atalhos:"

[Files]
Source: "{#BuildDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs; Excludes: "*.pdb"

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\Desinstalar {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "https://www.microsoft.com/en-us/download/details.aspx?id=40277"; Description: "Abrir a página do driver do Kinect (só para quem vai usar o sensor)"; Flags: postinstall shellexec unchecked skipifsilent
Filename: "{app}\{#AppExe}"; Description: "Abrir a AR Sandbox agora"; Flags: postinstall nowait skipifsilent
