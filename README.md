# Indicador Bluetooth

App para Windows que mostra na **bandeja do sistema** o tipo e a **% de bateria** dos dispositivos Bluetooth conectados.

| Recurso | |
|---|---|
| Ícone na bandeja com tipo + % | ✅ |
| Tipos: celular, fone, controle PS, controle Xbox, controle genérico, mouse, genérico | ✅ |
| Lista com nome, tipo, %, última conexão | ✅ |
| Editar nome e ícone, excluir | ✅ |
| Um ícone por dispositivo ou ícone único | ✅ |
| Iniciar com o Windows | ✅ |
| Tela Sobre | ✅ |

## Requisitos

- Windows 10 (19041+) ou Windows 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

## Instalar

Baixe o `IndicadorBluetooth-Setup-X.Y.Z.exe` na página de [Releases](https://github.com/GustavoPix/indicador-bluetooth/releases).

## Como rodar (desenvolvimento)

```powershell
dotnet run --project src/IndicadorBluetooth
```

## Testes

```powershell
dotnet test tests/IndicadorBluetooth.Core.Tests
```

## Publicar uma versão

```mermaid
flowchart LR
    A[Actions > 💥prod💥<br/>Run workflow na main] --> B[Testes]
    B --> C[dotnet publish]
    C --> D[Instalador .exe<br/>Inno Setup]
    D --> E[Tag vX.Y.Z]
    E --> F[Release com o .exe]
```

1. No GitHub, abra **Actions > 💥prod💥 > Run workflow**.
2. Escolha a branch `main` e digite a versão (ex.: `1.0.0`).
3. Ao terminar, a release `v1.0.0` aparece em Releases com o instalador.

## Branches

Toda branch de PR deve seguir o padrão **`feat/descricao`** (ex.: `feat/tela-sobre`). PRs fora do padrão são reprovados pelo check **Nome da branch**.

## Onde ficam os dados

`%LocalAppData%\IndicadorBluetooth\` → `devices.json` e `settings.json`.

## Plano

Veja [docs/PLANO.md](docs/PLANO.md).
