# CLAUDE.md

Guia para o Claude trabalhar neste repositório.

## O projeto

**Indicador Bluetooth**: app para Windows que fica na bandeja do sistema (system tray)
e mostra o tipo e a porcentagem de bateria dos dispositivos Bluetooth conectados.

O plano completo está em [`docs/PLANO.md`](docs/PLANO.md). Leia antes de começar qualquer tarefa
e marque as caixas do plano conforme as etapas forem concluídas.

## Como responder ao Gustavo

- Sempre em **português**.
- Simples, objetivo e didático. Use tabelas e diagramas (Mermaid) quando ajudarem.
- Código simples e direto, sem abstrações desnecessárias.
- **Sempre perguntar antes de executar comandos** (build, testes, instalação de pacotes, git push).
  Explique em uma linha o que o comando faz e espere o "ok".

## Stack

| Item | Escolha |
|---|---|
| Linguagem | C# / .NET 10 (LTS) |
| UI | WinUI 3 (Windows App SDK) |
| Ícone na bandeja | `H.NotifyIcon.WinUI` |
| Bluetooth | `Windows.Devices.Enumeration` + `Windows.Devices.Bluetooth` (WinRT) |
| Dados | JSON em `%LocalAppData%\IndicadorBluetooth\` |
| Testes | xUnit |
| Alvo | Windows 10 19041+ / Windows 11 |

> Por que não UWP puro? UWP não tem ícone na bandeja nem roda em segundo plano do jeito
> que o app precisa. WinUI 3 usa as mesmas APIs WinRT de Bluetooth e permite tray icon.

## Estrutura de pastas (alvo)

```
src/
  IndicadorBluetooth/          app WinUI 3 (telas, tray, startup)
    Views/                     MainWindow, DeviceEditDialog, SettingsPage, AboutPage
    Tray/                      TrayService (ícone único ou um por device)
    Bluetooth/                 BluetoothMonitor, BatteryReader (APIs WinRT, só Windows)
    Helpers/                   ícones por tipo, iniciar com Windows, instância única
    Assets/                    ícone do app (app.ico / app.png)
    Credits.cs                 dados da tela Sobre
  IndicadorBluetooth.Core/     regras sem UI e sem WinRT (roda em qualquer SO)
    Models/                    Device, DeviceType, AppSettings
    Services/                  DeviceRepository, SettingsRepository, DeviceTypeDetector
tests/
  IndicadorBluetooth.Core.Tests/
docs/
  PLANO.md
```

## Comandos (rodar só depois de perguntar)

```powershell
dotnet test tests/IndicadorBluetooth.Core.Tests    # testes (roda em qualquer SO)
dotnet build IndicadorBluetooth.sln                # build completo (só Windows)
dotnet run --project src/IndicadorBluetooth        # abre o app (só Windows)
```

O build do app WinUI só funciona no Windows. No ambiente Linux do Claude dá para
compilar e testar apenas o projeto `Core`.

## Convenções

- Nomes de código em inglês; textos da interface em português.
- Lógica fica no `Core` (testável); a camada de UI só chama os serviços.
- Um commit por etapa do plano, mensagem curta em português.
- Não comitar segredos, binários (`bin/`, `obj/`) nem arquivos `*.user`.
