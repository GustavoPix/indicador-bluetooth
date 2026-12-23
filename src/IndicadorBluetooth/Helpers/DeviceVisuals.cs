using IndicadorBluetooth.Core.Models;

namespace IndicadorBluetooth.Helpers;

/// <summary>Ícone (glifo da fonte Segoe Fluent Icons) de cada tipo.</summary>
public static class DeviceVisuals
{
    public const string BluetoothGlyph = "\uE702";

    public static string Glyph(DeviceType type) => type switch
    {
        DeviceType.Phone => "\uE8EA",
        DeviceType.Headphone => "\uE7F6",
        DeviceType.PlayStationController or DeviceType.XboxController or DeviceType.GenericController => "\uE7FC",
        DeviceType.Mouse => "\uE962",
        _ => BluetoothGlyph,
    };

    /// <summary>Selo pequeno sobre o ícone: "PS" ou "XB".</summary>
    public static string Badge(DeviceType type) => type switch
    {
        DeviceType.PlayStationController => "PS",
        DeviceType.XboxController => "XB",
        _ => "",
    };
}
