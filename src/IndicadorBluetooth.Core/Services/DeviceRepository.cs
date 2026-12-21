using IndicadorBluetooth.Core.Models;

namespace IndicadorBluetooth.Core.Services;

/// <summary>
/// Guarda todos os dispositivos já vistos em devices.json.
/// É seguro chamar de várias threads.
/// </summary>
public class DeviceRepository
{
    private readonly string _path;
    private readonly object _lock = new();
    private readonly List<Device> _devices;

    public DeviceRepository(string folder)
    {
        _path = Path.Combine(folder, "devices.json");
        _devices = JsonFile.Read<List<Device>>(_path);

        // Ao abrir o app, ninguém está conectado até o Windows confirmar.
        foreach (var d in _devices) d.IsConnected = false;
    }

    /// <summary>Avisa quando algum dispositivo muda.</summary>
    public event EventHandler? Changed;

    /// <summary>Cópia da lista: conectados primeiro, depois os mais recentes.</summary>
    public IReadOnlyList<Device> GetAll()
    {
        lock (_lock)
        {
            return _devices
                .OrderByDescending(d => d.IsConnected)
                .ThenByDescending(d => d.LastConnected)
                .Select(Copy)
                .ToList();
        }
    }

    public IReadOnlyList<Device> GetConnected() => GetAll().Where(d => d.IsConnected).ToList();

    public Device? Find(string id)
    {
        lock (_lock)
        {
            var d = _devices.FirstOrDefault(x => x.Id == id);
            return d is null ? null : Copy(d);
        }
    }

    /// <summary>
    /// Atualiza o estado de um dispositivo visto pelo Windows.
    /// Cria o registro se for a primeira vez.
    /// </summary>
    public void Report(string id, string name, DeviceType detectedType, bool isConnected, int? batteryPercent, DateTime now)
    {
        bool changed;
        lock (_lock)
        {
            var d = _devices.FirstOrDefault(x => x.Id == id);
            if (d is null)
            {
                // Dispositivo desconectado e nunca visto: não precisa entrar na lista.
                if (!isConnected) return;
                d = new Device { Id = id };
                _devices.Add(d);
            }

            var newBattery = isConnected ? batteryPercent ?? d.BatteryPercent : d.BatteryPercent;
            changed = d.Name != name || d.Type != detectedType || d.IsConnected != isConnected || d.BatteryPercent != newBattery;

            // Nada mudou e continua desconectado: não precisa gravar o arquivo.
            if (!changed && !isConnected) return;

            d.Name = name;
            d.Type = detectedType;
            d.IsConnected = isConnected;
            d.BatteryPercent = newBattery;
            if (isConnected) d.LastConnected = now;
        }

        // A data de última conexão muda sempre, mas só avisa a tela se algo visível mudou.
        Save(notify: changed);
    }

    public void Edit(string id, string? customName, DeviceType? customType)
    {
        lock (_lock)
        {
            var d = _devices.FirstOrDefault(x => x.Id == id);
            if (d is null) return;
            d.CustomName = string.IsNullOrWhiteSpace(customName) ? null : customName.Trim();
            d.CustomType = customType;
        }
        Save(notify: true);
    }

    public void Delete(string id)
    {
        lock (_lock)
        {
            _devices.RemoveAll(x => x.Id == id);
        }
        Save(notify: true);
    }

    private void Save(bool notify)
    {
        lock (_lock)
        {
            JsonFile.Write(_path, _devices);
        }
        if (notify) Changed?.Invoke(this, EventArgs.Empty);
    }

    private static Device Copy(Device d) => new()
    {
        Id = d.Id,
        Name = d.Name,
        CustomName = d.CustomName,
        Type = d.Type,
        CustomType = d.CustomType,
        BatteryPercent = d.BatteryPercent,
        IsConnected = d.IsConnected,
        LastConnected = d.LastConnected,
    };
}
