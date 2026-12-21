using IndicadorBluetooth.Core.Models;

namespace IndicadorBluetooth.Core.Services;

/// <summary>Guarda as configurações em settings.json.</summary>
public class SettingsRepository
{
    private readonly string _path;

    public SettingsRepository(string folder)
    {
        _path = Path.Combine(folder, "settings.json");
        Settings = JsonFile.Read<AppSettings>(_path);
        if (Settings.RefreshSeconds < 5) Settings.RefreshSeconds = 5;
    }

    public AppSettings Settings { get; }

    /// <summary>Avisa quando alguma configuração muda.</summary>
    public event EventHandler? Changed;

    public void Save()
    {
        JsonFile.Write(_path, Settings);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
