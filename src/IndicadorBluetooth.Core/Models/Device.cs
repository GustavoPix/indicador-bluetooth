namespace IndicadorBluetooth.Core.Models;

/// <summary>Um dispositivo Bluetooth que já foi visto pelo app.</summary>
public class Device
{
    /// <summary>Id do Windows (fixo para o mesmo dispositivo).</summary>
    public string Id { get; set; } = "";

    /// <summary>Nome informado pelo Windows.</summary>
    public string Name { get; set; } = "";

    /// <summary>Nome escolhido pelo usuário (vazio = usa <see cref="Name"/>).</summary>
    public string? CustomName { get; set; }

    /// <summary>Tipo detectado automaticamente.</summary>
    public DeviceType Type { get; set; } = DeviceType.Generic;

    /// <summary>Tipo (ícone) escolhido pelo usuário (null = usa <see cref="Type"/>).</summary>
    public DeviceType? CustomType { get; set; }

    /// <summary>Bateria de 0 a 100, ou null quando o dispositivo não informa.</summary>
    public int? BatteryPercent { get; set; }

    public bool IsConnected { get; set; }

    /// <summary>Última vez que o dispositivo foi visto conectado.</summary>
    public DateTime LastConnected { get; set; }

    public string DisplayName => string.IsNullOrWhiteSpace(CustomName) ? Name : CustomName!;

    public DeviceType DisplayType => CustomType ?? Type;

    public string BatteryText => BatteryPercent is int p ? $"{p}%" : "—";

    public bool IsBatteryLow => BatteryPercent is int p && p <= 20;
}
