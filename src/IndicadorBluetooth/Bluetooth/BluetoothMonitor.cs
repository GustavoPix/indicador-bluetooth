using IndicadorBluetooth.Core.Models;
using IndicadorBluetooth.Core.Services;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace IndicadorBluetooth.Bluetooth;

/// <summary>
/// Acompanha os dispositivos Bluetooth pareados.
/// - Um DeviceWatcher avisa na hora quando algo conecta ou desconecta.
/// - Um timer relê a bateria a cada N segundos (Configurações).
/// O resultado vai para o <see cref="DeviceRepository"/>.
/// </summary>
public sealed class BluetoothMonitor : IDisposable
{
    private const string ClassicProtocol = "{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}";
    private const string LeProtocol = "{bb7bb05e-5972-42b5-94fc-76eaa7084d49}";
    private const string IsConnectedKey = "System.Devices.Aep.IsConnected";
    private const string ContainerIdKey = "System.Devices.Aep.ContainerId";
    private static readonly string[] Properties = { IsConnectedKey, ContainerIdKey };

    private readonly DeviceRepository _devices;
    private readonly SettingsRepository _settings;
    private readonly SemaphoreSlim _wake = new(0);
    private readonly CancellationTokenSource _stop = new();
    private readonly Dictionary<string, DeviceType> _typeCache = new();
    private readonly List<DeviceWatcher> _watchers = new();

    public BluetoothMonitor(DeviceRepository devices, SettingsRepository settings)
    {
        _devices = devices;
        _settings = settings;
    }

    public void Start()
    {
        foreach (var protocol in new[] { ClassicProtocol, LeProtocol })
        {
            var watcher = DeviceInformation.CreateWatcher(Selector(protocol), Properties, DeviceInformationKind.AssociationEndpoint);
            watcher.Added += (_, _) => RequestRefresh();
            watcher.Updated += (_, _) => RequestRefresh();
            watcher.Removed += (_, _) => RequestRefresh();
            watcher.Start();
            _watchers.Add(watcher);
        }

        _ = Task.Run(LoopAsync);
    }

    /// <summary>Pede uma atualização agora (ex.: algo conectou).</summary>
    public void RequestRefresh() => _wake.Release();

    private async Task LoopAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                await RefreshAsync();
                var woke = await _wake.WaitAsync(TimeSpan.FromSeconds(_settings.Settings.RefreshSeconds), _stop.Token);
                if (woke)
                {
                    // Espera os avisos em sequência chegarem e junta tudo numa leitura só.
                    await Task.Delay(1500, _stop.Token);
                    while (_wake.CurrentCount > 0) _wake.Wait(0);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Erro ao ler Bluetooth: {ex}");
                await Task.Delay(5000);
            }
        }
    }

    private async Task RefreshAsync()
    {
        var endpoints = new List<(DeviceInformation Info, bool IsLe)>();
        foreach (var (protocol, isLe) in new[] { (ClassicProtocol, false), (LeProtocol, true) })
        {
            var found = await DeviceInformation.FindAllAsync(Selector(protocol), Properties, DeviceInformationKind.AssociationEndpoint);
            endpoints.AddRange(found.Select(info => (info, isLe)));
        }

        // Um fone pode aparecer duas vezes (clássico + BLE). O ContainerId junta os dois.
        var groups = endpoints.GroupBy(e => ContainerId(e.Info)?.ToString() ?? e.Info.Id);
        var seen = new HashSet<string>();
        var now = DateTime.Now;

        foreach (var group in groups)
        {
            var key = group.Key;
            seen.Add(key);

            var name = group.Select(e => e.Info.Name).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n)) ?? "Dispositivo";
            var connected = group.Any(e => IsConnected(e.Info));
            var type = await GetTypeAsync(key, name, group.ToList());

            int? battery = null;
            if (connected)
            {
                var bleIds = group.Where(e => e.IsLe).Select(e => e.Info.Id);
                battery = await BatteryReader.ReadAsync(ContainerId(group.First().Info), bleIds);
            }

            _devices.Report(key, name, type, connected, battery, now);
        }

        // Dispositivos que foram desemparelhados: marca como desconectados.
        foreach (var d in _devices.GetConnected().Where(d => !seen.Contains(d.Id)))
        {
            _devices.Report(d.Id, d.Name, d.Type, false, null, now);
        }
    }

    private async Task<DeviceType> GetTypeAsync(string key, string name, List<(DeviceInformation Info, bool IsLe)> endpoints)
    {
        if (_typeCache.TryGetValue(key, out var cached)) return cached;

        uint? cod = null;
        ushort? appearance = null;
        foreach (var (info, isLe) in endpoints)
        {
            try
            {
                if (isLe)
                {
                    using var le = await BluetoothLEDevice.FromIdAsync(info.Id);
                    appearance ??= le?.Appearance.RawValue;
                }
                else
                {
                    using var classic = await BluetoothDevice.FromIdAsync(info.Id);
                    cod ??= classic?.ClassOfDevice.RawValue;
                }
            }
            catch (Exception)
            {
                // Sem acesso ao dispositivo: detecta só pelo nome.
            }
        }

        var type = DeviceTypeDetector.Detect(name, cod, appearance);
        _typeCache[key] = type;
        return type;
    }

    private static string Selector(string protocol) =>
        $"System.Devices.Aep.ProtocolId:=\"{protocol}\" AND System.Devices.Aep.IsPaired:=System.StructuredQueryType.Boolean#True";

    private static bool IsConnected(DeviceInformation info) =>
        info.Properties.TryGetValue(IsConnectedKey, out var v) && v is bool b && b;

    private static Guid? ContainerId(DeviceInformation info) =>
        info.Properties.TryGetValue(ContainerIdKey, out var v) && v is Guid g && g != Guid.Empty ? g : null;

    public void Dispose()
    {
        _stop.Cancel();
        foreach (var w in _watchers)
        {
            if (w.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted) w.Stop();
        }
    }
}
