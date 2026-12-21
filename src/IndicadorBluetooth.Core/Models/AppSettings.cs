namespace IndicadorBluetooth.Core.Models;

/// <summary>Como os ícones aparecem na bandeja.</summary>
public enum TrayMode
{
    /// <summary>Um ícone para cada dispositivo conectado.</summary>
    PerDevice,

    /// <summary>Um ícone só, com todos os dispositivos no tooltip.</summary>
    Single,
}

public class AppSettings
{
    public TrayMode TrayMode { get; set; } = TrayMode.PerDevice;

    public bool StartWithWindows { get; set; }

    /// <summary>De quantos em quantos segundos a bateria é lida.</summary>
    public int RefreshSeconds { get; set; } = 30;
}
