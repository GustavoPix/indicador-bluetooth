; Instalador do Indicador Bluetooth (Inno Setup 6).
; O workflow 💥prod💥 compila este script passando a versão e a pasta publicada:
;   ISCC.exe /DAppVersion=1.0.0 /DSourceDir=C:\caminho\publish installer\IndicadorBluetooth.iss

#define AppName "Indicador Bluetooth"
#define AppExe "IndicadorBluetooth.exe"

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish"
#endif

[Setup]
AppId={{6B0E2F4C-7A1D-4C5E-9B3A-2F8D1E6C4A70}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Gustavo
AppPublisherURL=https://gustavo-carvalho.com
AppSupportURL=https://github.com/GustavoPix/indicador-bluetooth
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
; Instala só para o usuário atual, sem pedir administrador.
PrivilegesRequired=lowest
OutputDir=..\dist
OutputBaseFilename=IndicadorBluetooth-Setup-{#AppVersion}
SetupIconFile=..\src\IndicadorBluetooth\Assets\app.ico
UninstallDisplayIcon={app}\{#AppExe}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
; Fecha o app aberto antes de atualizar ou desinstalar.
AppMutex=Local\IndicadorBluetooth.Instance
CloseApplications=yes

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Registry]
; Remove o "iniciar com o Windows" ao desinstalar.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueName: "IndicadorBluetooth"; ValueType: none; Flags: uninsdeletevalue

[Run]
Filename: "{app}\{#AppExe}"; Description: "Abrir o {#AppName}"; Flags: nowait postinstall skipifsilent
