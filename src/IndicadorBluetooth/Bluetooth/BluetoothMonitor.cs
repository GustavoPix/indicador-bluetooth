using IndicadorBluetooth.Core.Models;
using IndicadorBluetooth.Core.Services;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace IndicadorBluetooth.Bluetooth;

/// <summary>
/// Acompanha os dispositivos Bluetooth pareados.
/// - O Windows avisa quando algo conecta ou desconecta (DeviceWatcher) e o app mostra na hora.
/// - Logo depois de conectar, a bateria é lida várias vezes, porque ela demora a ficar disponível.
/// - No resto do tempo, a bateria é relida a cada N segundos (Configurações).
/// O resultado vai para o <see cref="DeviceRepository"/>.
/// </summary>
public sealed class BluetoothMonitor : IDisposable
{
    private const string ClassicProtocol = "{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}";
    private const string LeProtocol = "{bb7bb05e-5972-42b5-94fc-76eaa7084d49}";
    private const string IsConnectedKey = "System.Devices.Aep.IsConnected";
    private const string ContainerIdKey = "System.Devices.Aep.ContainerId";
    private static readonly string[] Properties = { IsConnectedKey, ContainerIdKey };

    /// <summary>Por quanto tempo, e de quanto em quanto, a bateria é relida após uma conexão.</summary>
    private static readonly TimeSpan FastPeriod = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan FastInterval = TimeSpan.FromSeconds(2);

    private readonly DeviceRepository _devices;
    private readonly SettingsRepository _settings;
    private readonly SemaphoreSlim _wake = new(0);
    private readonly CancellationTokenSource _stop = new();
    private readonly Dictionary<string, DeviceType> _typeCache = new();
    private readonly List<DeviceWatcher> _watchers = new();

    /// <summary>Dispositivos pareados, mantidos em dia pelos avisos do Windows. Usar com lock.</summary>
    private readonly Dictionary<string, (DeviceInformation Info, bool IsLe)> _endpoints = new();
    private DateTime _fastUntil;

    public BluetoothMonitor(DeviceRepository devices, SettingsRepository settings)
    {
        _devices = devices;
        _settings = settings;
    }

    public void Start()
    {
        Watch(ClassicProtocol, isLe: false);
        Watch(LeProtocol, isLe: true);
        _ = Task.Run(LoopAsync);
    }

    private void Watch(string protocol, bool isLe)
    {
        var watcher = DeviceInformation.CreateWatcher(Selector(protocol), Properties, DeviceInformationKind.AssociationEndpoint);
        watcher.Added += (_, info) => OnWindowsEvent(() => _endpoints[info.Id] = (info, isLe));
        watcher.Updated += (_, update) => OnWindowsEvent(() =>
        {
            if (_endpoints.TryGetValue(update.Id, out var endpoint)) endpoint.Info.Update(update);
        });
        watcher.Removed += (_, update) => OnWindowsEvent(() => _endpoints.Remove(update.Id));
        watcher.Start();
        _watchers.Add(watcher);
    }

    /// <summary>Chamado pelo Windows: mostra a mudança na hora e acorda a leitura de bateria.</summary>
    private void OnWindowsEvent(Action change)
    {
        lock (_endpoints)
        {
            change();
            ReportConnections();
        }
        _wake.Release();
    }

    private async Task LoopAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                await ReadBatteriesAsync();

                bool fast;
                lock (_endpoints) fast = DateTime.UtcNow < _fastUntil;
                var wait = fast ? FastInterval : TimeSpan.FromSeconds(_settings.Settings.RefreshSeconds);

                // Vários avisos seguidos viram uma leitura só.
                if (await _wake.WaitAsync(wait, _stop.Token))
                    while (_wake.Wait(0)) { }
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

    /// <summary>Atualiza quem está conectado, sem consultar o dispositivo. Chamar dentro do lock.</summary>
    private void ReportConnections()
    {
        var groups = Groups();
        var now = DateTime.Now;

        foreach (var group in groups)
        {
            var known = _devices.Find(group.Key);
            var connected = group.Any(e => IsConnected(e.Info));
            if (connected == (known?.IsConnected ?? false)) continue;

            var name = Name(group);
            _devices.Report(group.Key, name, known?.Type ?? DeviceTypeDetector.Detect(name), connected, null, now);
            if (connected) _fastUntil = DateTime.UtcNow + FastPeriod;
        }

        // Dispositivos que foram desemparelhados: marca como desconectados.
        var paired = groups.Select(g => g.Key).ToHashSet();
        foreach (var d in _devices.GetConnected().Where(d => !paired.Contains(d.Id)))
            _devices.Report(d.Id, d.Name, d.Type, false, null, now);
    }

    /// <summary>Lê o tipo e a bateria de cada dispositivo conectado.</summary>
    private async Task ReadBatteriesAsync()
    {
        List<IGrouping<string, (DeviceInformation Info, bool IsLe)>> connected;
        await FindMissingContainersAsync();
        lock (_endpoints) connected = Groups().Where(g => g.Any(e => IsConnected(e.Info))).ToList();

        foreach (var group in connected)
        {
            var name = Name(group);
            var type = await GetTypeAsync(group.Key, name, group.ToList());
            var bleIds = group.Where(e => e.IsLe).Select(e => e.Info.Id);
            var battery = await BatteryReader.ReadAsync(ContainerId(group.First().Info), bleIds);

            lock (_endpoints)
            {
                // Pode ter desconectado durante a leitura.
                if (group.Any(e => _endpoints.ContainsKey(e.Info.Id) && IsConnected(e.Info)))
                    _devices.Report(group.Key, name, type, true, battery, DateTime.Now);
            }
        }
    }

    /// <summary>
    /// Às vezes o Windows avisa do dispositivo sem o ContainerId. Sem ele, um fone viraria dois
    /// na lista, então o dispositivo só aparece depois que esta consulta o encontra.
    /// </summary>
    private async Task FindMissingContainersAsync()
    {
        List<(DeviceInformation Info, bool IsLe)> missing;
        lock (_endpoints) missing = _endpoints.Values.Where(e => ContainerId(e.Info) is null).ToList();

        foreach (var (old, isLe) in missing)
        {
            var info = await DeviceInformation.CreateFromIdAsync(old.Id, Properties, DeviceInformationKind.AssociationEndpoint);
            if (info is null || ContainerId(info) is null) continue;
            lock (_endpoints)
            {
                if (!_endpoints.ContainsKey(old.Id)) continue;
                _endpoints[old.Id] = (info, isLe);
                ReportConnections();
            }
        }
    }

    /// <summary>Um fone pode aparecer duas vezes (clássico + BLE). O ContainerId junta os dois.</summary>
    private List<IGrouping<string, (DeviceInformation Info, bool IsLe)>> Groups() =>
        _endpoints.Values
            .Where(e => ContainerId(e.Info) is not null)
            .GroupBy(e => ContainerId(e.Info)!.Value.ToString())
            .ToList();

    private static string Name(IEnumerable<(DeviceInformation Info, bool IsLe)> group) =>
        group.Select(e => e.Info.Name).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n)) ?? "Dispositivo";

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
