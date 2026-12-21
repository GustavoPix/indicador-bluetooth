using IndicadorBluetooth.Core.Models;

namespace IndicadorBluetooth.Helpers;

/// <summary>Ícone (glifo da fonte Segoe Fluent Icons) e cor de cada tipo.</summary>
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

    /// <summary>Cor que diferencia os controles (null = cor normal do texto).</summary>
    public static Windows.UI.Color? Accent(DeviceType type) => type switch
    {
        DeviceType.PlayStationController => Windows.UI.Color.FromArgb(255, 0x3B, 0x7B, 0xFF),
        DeviceType.XboxController => Windows.UI.Color.FromArgb(255, 0x2D, 0xB8, 0x2D),
        _ => null,
    };

    /// <summary>Selo pequeno sobre o ícone: "PS" ou "XB".</summary>
    public static string Badge(DeviceType type) => type switch
    {
        DeviceType.PlayStationController => "PS",
        DeviceType.XboxController => "XB",
        _ => "",
    };
}
