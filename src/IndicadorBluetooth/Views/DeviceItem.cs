using IndicadorBluetooth.Core.Models;
using IndicadorBluetooth.Helpers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace IndicadorBluetooth.Views;

/// <summary>Uma linha da lista de dispositivos, já pronta para mostrar.</summary>
public sealed class DeviceItem
{
    public DeviceItem(Device d)
    {
        Id = d.Id;
        Name = d.DisplayName;
        Glyph = DeviceVisuals.Glyph(d.DisplayType);
        Badge = DeviceVisuals.Badge(d.DisplayType);
        Battery = d.BatteryText;

        var status = d.IsConnected
            ? "Conectado"
            : d.LastConnected == default ? "Nunca conectado" : $"Última conexão: {d.LastConnected:dd/MM/yyyy HH:mm}";
        Subtitle = $"{d.DisplayType.ToDisplayName()} · {status}";

        var normal = (Brush)Application.Current.Resources["TextFillColorPrimaryBrush"];
        GlyphBrush = DeviceVisuals.Accent(d.DisplayType) is Windows.UI.Color c ? new SolidColorBrush(c) : normal;
        BatteryBrush = d.IsBatteryLow ? (Brush)Application.Current.Resources["SystemFillColorCriticalBrush"] : normal;
        Opacity = d.IsConnected ? 1.0 : 0.6;
    }

    public string Id { get; }
    public string Name { get; }
    public string Subtitle { get; }
    public string Glyph { get; }
    public string Badge { get; }
    public string Battery { get; }
    public Brush GlyphBrush { get; }
    public Brush BatteryBrush { get; }
    public double Opacity { get; }
}
