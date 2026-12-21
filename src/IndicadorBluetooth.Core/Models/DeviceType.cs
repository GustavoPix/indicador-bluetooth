namespace IndicadorBluetooth.Core.Models;

/// <summary>Tipos de dispositivo. Cada um tem um ícone próprio.</summary>
public enum DeviceType
{
    Generic,
    Phone,
    Headphone,
    PlayStationController,
    XboxController,
    GenericController,
    Mouse,
}

public static class DeviceTypeNames
{
    /// <summary>Nome do tipo em português, para mostrar na tela.</summary>
    public static string ToDisplayName(this DeviceType type) => type switch
    {
        DeviceType.Phone => "Celular",
        DeviceType.Headphone => "Fone",
        DeviceType.PlayStationController => "Controle PlayStation",
        DeviceType.XboxController => "Controle Xbox",
        DeviceType.GenericController => "Controle",
        DeviceType.Mouse => "Mouse",
        _ => "Genérico",
    };
}
