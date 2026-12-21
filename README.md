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

## Como rodar

```powershell
dotnet run --project src/IndicadorBluetooth
```

## Testes

```powershell
dotnet test tests/IndicadorBluetooth.Core.Tests
```

## Onde ficam os dados

`%LocalAppData%\IndicadorBluetooth\` → `devices.json` e `settings.json`.

## Plano

Veja [docs/PLANO.md](docs/PLANO.md).
