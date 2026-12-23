# Plano de desenvolvimento: Indicador Bluetooth

App para Windows que mostra, na bandeja do sistema, o tipo e a bateria dos
dispositivos Bluetooth conectados.

---

## 1. Requisitos

| # | Requisito | Fase |
|---|---|---|
| R1 | Ao conectar um device Bluetooth, aparece um ícone na bandeja com o **tipo** e a **% de bateria** | 2 e 3 |
| R2 | Tipos de ícone: celular, fone, controle PS, controle Xbox, controle genérico, mouse, genérico | 3 |
| R3 | Clicar no ícone da bandeja abre o programa | 3 |
| R4 | O programa lista **todos os devices já conectados**: nome, tipo, %, última conexão | 4 |
| R5 | O usuário pode **editar ícone e nome** e **excluir** um device | 4 |
| R6 | Opção: **um ícone único** na bandeja ou **um ícone por device** | 5 |
| R7 | Opção: **iniciar junto com o Windows** | 5 |
| R8 | Tela **Sobre** com os créditos do autor | 6 |

---

## 2. Como o app funciona (visão geral)

```mermaid
flowchart LR
    BT[Windows Bluetooth] -->|conectou / desconectou| W[BluetoothWatcher]
    W --> B[BatteryReader]
    B -->|nome, tipo, %| R[DeviceRepository<br/>devices.json]
    R --> T[TrayService<br/>ícones na bandeja]
    R --> UI[Janela principal<br/>lista de devices]
    T -->|clique| UI
    UI -->|editar / excluir| R
    S[Configurações<br/>settings.json] --> T
```

1. O **BluetoothWatcher** fica escutando o Windows e avisa quando um device conecta ou desconecta.
2. O **BatteryReader** lê a porcentagem de bateria do device.
3. O **DeviceRepository** salva tudo em JSON (o histórico de devices fica guardado).
4. O **TrayService** desenha os ícones na bandeja (ícone + número da %).
5. A **janela principal** mostra a lista e permite editar ou excluir.

---

## 3. Tecnologia escolhida

| Item | Escolha | Por quê |
|---|---|---|
| Linguagem | C# / .NET 10 (LTS) | Acesso direto às APIs do Windows |
| UI | WinUI 3 (Windows App SDK) | Visual moderno do Windows 11 |
| Bandeja | [H.NotifyIcon.WinUI](https://www.nuget.org/packages/H.NotifyIcon.WinUI) | WinUI não tem tray icon nativo |
| Bluetooth | `Windows.Devices.Enumeration`, `Windows.Devices.Bluetooth` | APIs oficiais (WinRT) |
| Dados | JSON em `%LocalAppData%\IndicadorBluetooth\` | Simples, sem banco de dados |
| Testes | xUnit no projeto `Core` | Lógica testável sem Windows |

> **Sobre UWP:** a ideia inicial era UWP, mas UWP não tem ícone na bandeja nem roda
> sempre em segundo plano. WinUI 3 usa as mesmas APIs e resolve isso.

### Como ler a bateria (o ponto mais delicado)

| Tipo de device | Como ler | Observação |
|---|---|---|
| BLE (mouse, alguns fones, controle Xbox novo) | GATT **Battery Service** (`0x180F`) | API oficial `GattServiceUuids.Battery` |
| Bluetooth clássico (fones, celular) | Propriedade PnP `{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2` | É a mesma que o Windows mostra em Configurações |
| DualSense | Relatório HID do controle (`DualSenseBattery`) | Informa em faixas de 10%. O DualShock 4 ainda não é lido |
| Sem suporte | Mostrar "—" no lugar da % | Nem todo device informa bateria |

Referências: [GattServiceUuids.Battery](https://learn.microsoft.com/en-us/uwp/api/windows.devices.bluetooth.genericattributeprofile.gattserviceuuids.battery),
[Cliente GATT](https://learn.microsoft.com/en-us/windows/apps/develop/devices-sensors/gatt-client),
[exemplo de bateria em Bluetooth clássico](https://github.com/SpartanX1/bluetooth_classic_battery_windows).

---

## 4. Modelo de dados

```mermaid
classDiagram
    class Device {
        string Id
        string Name
        string CustomName
        DeviceType Type
        DeviceType? CustomType
        int? BatteryPercent
        bool IsConnected
        DateTime LastConnected
    }
    class DeviceType {
        <<enum>>
        Phone
        Headphone
        PlayStationController
        XboxController
        GenericController
        Mouse
        Generic
    }
    class AppSettings {
        TrayMode TrayMode
        bool StartWithWindows
        int RefreshSeconds
    }
    class TrayMode {
        <<enum>>
        Single
        PerDevice
    }
    Device --> DeviceType
    AppSettings --> TrayMode
```

- `CustomName` / `CustomType`: o que o usuário editou. Se vazio, usa o valor detectado.
- `BatteryPercent = null`: o device não informa bateria.
- Excluir um device remove do `devices.json`. Se ele conectar de novo, volta como novo.

---

## 5. Telas

```
┌─ Indicador Bluetooth ─────────────────────────────┐
│  [Dispositivos]  [Configurações]  [Sobre]         │
├───────────────────────────────────────────────────┤
│ 🎧 Fone JBL        Fone      82%   Conectado       │  [✏️] [🗑️]
│ 🖱️ MX Master       Mouse     45%   Conectado       │  [✏️] [🗑️]
│ 🎮 DualSense       PS        —     20/12 18:30     │  [✏️] [🗑️]
│ 📱 Galaxy S24      Celular   —     19/12 09:12     │  [✏️] [🗑️]
└───────────────────────────────────────────────────┘
```

| Tela | O que tem |
|---|---|
| **Dispositivos** | Lista com ícone, nome, tipo, %, status/última conexão; botões editar e excluir |
| **Editar device** (diálogo) | Campo nome + seletor de ícone (7 tipos) + "restaurar padrão" |
| **Configurações** | Ícone único ou um por device; iniciar com o Windows; intervalo de atualização |
| **Sobre** | Nome do app, versão, créditos do autor, links |

### Bandeja nos dois modos

| Modo | Comportamento |
|---|---|
| **Um por device** | Cada device conectado tem seu ícone com a % desenhada nele |
| **Ícone único** | Um ícone só; o tooltip lista todos ("Fone 82% · Mouse 45%") e mostra o de menor bateria |

Menu do botão direito: **Abrir**, **Configurações**, **Sair**. Clique esquerdo: abre a janela.
Fechar a janela só esconde (o app continua na bandeja).

---

## 6. Fases e tarefas

Cada fase termina com algo que dá para ver funcionando.

> **Status:** fases 1 a 6 com código pronto. Falta validar no Windows (build da interface e teste com dispositivos reais).

### Fase 1: Base do projeto
- [x] Criar a solução `IndicadorBluetooth.sln` com os projetos `IndicadorBluetooth` (WinUI 3), `IndicadorBluetooth.Core` e `IndicadorBluetooth.Core.Tests`
- [x] Modelos `Device`, `DeviceType`, `AppSettings`, `TrayMode`
- [x] `DeviceRepository` (ler/salvar `devices.json`) com testes
- [x] `SettingsRepository` (ler/salvar `settings.json`) com testes
- **Pronto quando:** `dotnet test` passa e o app abre uma janela vazia.

### Fase 2: Detectar devices e bateria
- [x] `BluetoothMonitor` (no projeto do app, pasta `Bluetooth/`) com `DeviceWatcher` (eventos conectou/desconectou)
- [x] `BatteryReader`: GATT Battery Service (BLE) e propriedade PnP (clássico)
- [x] `DeviceTypeDetector` no `Core` (com testes): detecção automática do tipo pelo *Class of Device* / *Appearance* e pelo nome (ex.: "DualSense" → PS, "Xbox" → Xbox)
- [x] Atualizar `LastConnected` e a % a cada N segundos (padrão 30 s)
- **Pronto quando:** conectar um fone mostra nome, tipo e % no log.

### Fase 3: Ícones na bandeja
- [x] Ícones de tipo desenhados com a fonte de símbolos do Windows (Segoe Fluent Icons), todos brancos (pretos só se a barra de tarefas for clara)
- [x] `TrayService` gera um ícone por device: símbolo do tipo em cima e % embaixo (ex.: "82"), sem margens
- [x] Modo **um por device**: cria/remove ícones conforme conecta/desconecta
- [x] Clique esquerdo abre a janela; menu com Abrir / Configurações / Sair
- [x] Cor de alerta quando bateria ≤ 20%
- **Pronto quando:** conectar um device faz aparecer seu ícone com a % na bandeja.

### Fase 4: Lista e edição
- [x] Tela **Dispositivos** com todos os devices já vistos (conectados no topo)
- [x] Diálogo **Editar**: nome e ícone
- [x] **Excluir** com confirmação
- [x] A lista atualiza sozinha quando a bateria muda
- **Pronto quando:** dá para renomear, trocar ícone e excluir, e isso reflete na bandeja.

### Fase 5: Configurações
- [x] Opção **ícone único / um por device** (troca na hora, sem reiniciar)
- [x] Opção **iniciar com o Windows** (chave `HKCU\...\Run`)
- [x] Iniciar minimizado na bandeja quando aberto pelo Windows (`--tray`)
- [x] Impedir duas instâncias abertas ao mesmo tempo
- **Pronto quando:** reiniciar o PC abre o app direto na bandeja.

### Fase 6: Tela Sobre
- [x] Nome, versão (lida do assembly) e ícone do app
- [x] **Créditos do autor**: nome, site e GitHub (ver seção 8)
- [x] Links clicáveis (GitHub etc.)
- **Pronto quando:** a tela mostra os créditos confirmados.

### Fase 7: Acabamento e distribuição
- [ ] Tema claro/escuro seguindo o Windows
- [ ] Tratamento de erros (Bluetooth desligado, device sem bateria)
- [x] Gerar instalador `.exe` (Inno Setup) e release automática pelo workflow 💥prod💥
- [x] Regra de branch `feat/descricao` checada em cada PR
- [ ] GitHub Actions: build e testes a cada PR
- [ ] Atualizar o README com prints e como instalar

```mermaid
gantt
    title Ordem sugerida
    dateFormat  X
    axisFormat  %s
    section Base
    Fase 1 Base           :a1, 0, 1
    section Núcleo
    Fase 2 Bluetooth      :a2, after a1, 2
    Fase 3 Bandeja        :a3, after a2, 2
    section Telas
    Fase 4 Lista/edição   :a4, after a3, 2
    Fase 5 Configurações  :a5, after a4, 1
    Fase 6 Sobre          :a6, after a5, 1
    section Final
    Fase 7 Acabamento     :a7, after a6, 2
```

---

## 7. Riscos

| Risco | Impacto | O que fazer |
|---|---|---|
| Device não informa bateria | Sem % na bandeja | Mostrar só o ícone do tipo e "—" |
| Controle PS só informa bateria via HID | Sem % se o Windows não iniciar o HID do controle (erro 10) | Desligar e ligar o Bluetooth do PC |
| Muitos ícones na bandeja | Bandeja poluída; o Windows esconde ícones novos no "^" | Modo **ícone único** |
| Build WinUI só no Windows | Claude não testa a UI na nuvem | Testes no `Core`; UI testada pelo Gustavo |

---

## 8. Créditos da tela Sobre

| Campo | Valor |
|---|---|
| Nome | Gustavo |
| Site | [gustavo-carvalho.com](https://gustavo-carvalho.com) |
| GitHub | [github.com/GustavoPix](https://github.com/GustavoPix) |

