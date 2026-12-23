using System.Drawing;
using System.Security.Cryptography;
using System.Text;
using H.NotifyIcon;
using IndicadorBluetooth.Core.Models;
using IndicadorBluetooth.Core.Services;
using IndicadorBluetooth.Helpers;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Controls;

namespace IndicadorBluetooth.Tray;

/// <summary>
/// Cuida dos ícones na bandeja do sistema.
/// Cada dispositivo usa dois ícones lado a lado: o símbolo do tipo e a % de bateria.
/// O Windows dá um espaço pequeno e fixo por ícone; separados, os dois ficam legíveis.
/// - Modo "um por dispositivo": um par para cada dispositivo conectado.
/// - Modo "ícone único": um par só, com o dispositivo de menor bateria; o tooltip lista todos.
/// - Nenhum conectado: um ícone de Bluetooth, para o app continuar acessível.
/// </summary>
public sealed class TrayService : IDisposable
{
    private const string SingleKey = "__single__";
    private const string EmptyKey = "__empty__";
    private const string BatterySuffix = "#battery";
    private const int MaxTooltip = 127; // limite do Windows

    private readonly DeviceRepository _devices;
    private readonly SettingsRepository _settings;
    private readonly DispatcherQueue _ui;
    private readonly Action<string?> _openWindow;
    private readonly Action _exit;
    private readonly Dictionary<string, TaskbarIcon> _icons = new();

    public TrayService(DeviceRepository devices, SettingsRepository settings, DispatcherQueue ui, Action<string?> openWindow, Action exit)
    {
        _devices = devices;
        _settings = settings;
        _ui = ui;
        _openWindow = openWindow;
        _exit = exit;

        _devices.Changed += (_, _) => _ui.TryEnqueue(Refresh);
        _settings.Changed += (_, _) => _ui.TryEnqueue(Refresh);
    }

    /// <summary>Redesenha os ícones. Precisa rodar na thread da interface.</summary>
    public void Refresh()
    {
        var connected = _devices.GetConnected();
        var wanted = new Dictionary<string, (Func<Icon> Draw, string Tooltip)>();

        if (connected.Count == 0)
        {
            wanted[EmptyKey] = (() => TrayIconRenderer.RenderSymbol(null), "Indicador Bluetooth: nenhum dispositivo conectado");
        }
        else if (_settings.Settings.TrayMode == TrayMode.Single)
        {
            var lowest = connected.OrderBy(d => d.BatteryPercent ?? 101).First();
            var lines = connected.Select(d => $"{d.DisplayName}: {d.BatteryText}");
            AddPair(SingleKey, lowest, string.Join("\n", lines));
        }
        else
        {
            foreach (var d in connected)
                AddPair(d.Id, d, $"{d.DisplayName}: {d.BatteryText}");
        }

        // Remove os ícones que não precisam mais existir.
        foreach (var key in _icons.Keys.Except(wanted.Keys).ToList())
        {
            _icons[key].Dispose();
            _icons.Remove(key);
        }

        // Cria ou atualiza os que ficam.
        foreach (var (key, info) in wanted)
        {
            var icon = info.Draw();
            var tooltip = info.Tooltip.Length > MaxTooltip ? info.Tooltip[..(MaxTooltip - 1)] + "…" : info.Tooltip;

            if (_icons.TryGetValue(key, out var existing))
            {
                var old = existing.Icon;
                existing.Icon = icon;
                existing.ToolTipText = tooltip;
                old?.Dispose();
            }
            else
            {
                _icons[key] = Create(key, icon, tooltip);
            }
        }

        // Símbolo + %. Sem bateria conhecida, só o símbolo.
        void AddPair(string key, Device d, string tooltip)
        {
            wanted[key] = (() => TrayIconRenderer.RenderSymbol(d.DisplayType), tooltip);
            if (d.BatteryPercent is int percent)
                wanted[key + BatterySuffix] = (() => TrayIconRenderer.RenderPercent(percent), tooltip);
        }
    }

    private TaskbarIcon Create(string key, Icon icon, string tooltip)
    {
        var tray = new TaskbarIcon
        {
            Id = StableId(key),
            CustomName = "IndicadorBluetooth." + key,
            Icon = icon,
            ToolTipText = tooltip,
            NoLeftClickDelay = true,
            ContextMenuMode = ContextMenuMode.PopupMenu,
            LeftClickCommand = new RelayCommand(() => _openWindow(null)),
            ContextFlyout = BuildMenu(),
        };
        tray.ForceCreate(enablesEfficiencyMode: false);
        return tray;
    }

    private MenuFlyout BuildMenu()
    {
        var menu = new MenuFlyout();
        menu.Items.Add(new MenuFlyoutItem { Text = "Abrir", Command = new RelayCommand(() => _openWindow(null)) });
        menu.Items.Add(new MenuFlyoutItem { Text = "Configurações", Command = new RelayCommand(() => _openWindow("settings")) });
        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(new MenuFlyoutItem { Text = "Sair", Command = new RelayCommand(_exit) });
        return menu;
    }

    /// <summary>
    /// O Windows guarda a posição de cada ícone pelo Id, então ele precisa ser fixo
    /// para o mesmo dispositivo. O caminho do .exe entra no cálculo porque o Windows
    /// liga o Id ao caminho do programa.
    /// </summary>
    private static Guid StableId(string key)
    {
        var text = $"{Environment.ProcessPath}|{key}";
        return new Guid(MD5.HashData(Encoding.UTF8.GetBytes(text)));
    }

    public void Dispose()
    {
        foreach (var icon in _icons.Values) icon.Dispose();
        _icons.Clear();
    }
}
