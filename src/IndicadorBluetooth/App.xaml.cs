using IndicadorBluetooth.Bluetooth;
using IndicadorBluetooth.Core.Services;
using IndicadorBluetooth.Helpers;
using IndicadorBluetooth.Tray;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace IndicadorBluetooth;

/// <summary>
/// Ponto de entrada. Liga as peças:
///   BluetoothMonitor → DeviceRepository → TrayService / janela
/// </summary>
public partial class App : Application
{
    private SingleInstance? _single;
    private BluetoothMonitor? _monitor;
    private TrayService? _tray;
    private MainWindow? _window;
    private DispatcherQueue? _ui;

    public static DeviceRepository Devices { get; private set; } = null!;
    public static SettingsRepository Settings { get; private set; } = null!;

    public App()
    {
        InitializeComponent();

        // O app continua rodando na bandeja mesmo sem janela aberta.
        DispatcherShutdownMode = DispatcherShutdownMode.OnExplicitShutdown;
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _single = new SingleInstance();
        if (!_single.IsFirst)
        {
            _single.NotifyFirst();
            Environment.Exit(0);
            return;
        }

        _ui = DispatcherQueue.GetForCurrentThread();
        _single.ShowRequested += () => _ui.TryEnqueue(() => ShowWindow(null));
        _single.Listen();

        var folder = JsonFile.DefaultFolder;
        Devices = new DeviceRepository(folder);
        Settings = new SettingsRepository(folder);
        StartupManager.Apply(Settings.Settings.StartWithWindows);

        _tray = new TrayService(Devices, Settings, _ui, ShowWindow, ExitApp);
        _tray.Refresh();

        _monitor = new BluetoothMonitor(Devices, Settings);
        _monitor.Start();

        // Aberto pelo Windows na inicialização: fica só na bandeja.
        var startHidden = Environment.GetCommandLineArgs().Contains(StartupManager.TrayArgument);
        if (!startHidden) ShowWindow(null);
    }

    /// <summary>Mostra a janela. <paramref name="page"/>: "devices", "settings" ou "about".</summary>
    public void ShowWindow(string? page)
    {
        _window ??= new MainWindow();
        if (page is not null) _window.Navigate(page);
        _window.AppWindow.Show();
        _window.Activate();
    }

    private void ExitApp()
    {
        _monitor?.Dispose();
        _tray?.Dispose();
        _single?.Dispose();
        Environment.Exit(0);
    }
}
