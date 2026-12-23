using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using IndicadorBluetooth.Core.Models;
using IndicadorBluetooth.Helpers;
using Microsoft.Win32;

namespace IndicadorBluetooth.Tray;

/// <summary>
/// Desenha os ícones da bandeja. Cada dispositivo usa dois, lado a lado:
///
///   ┌────┐┌────┐
///   │ 🎧 ││ 82 │  ← símbolo do tipo e bateria (vermelha se ≤ 20%)
///   └────┘└────┘
///
/// O desenho ocupa o ícone inteiro e é feito no tamanho exato que o Windows usa,
/// para não ser redimensionado e perder nitidez.
/// </summary>
public static class TrayIconRenderer
{
    private const int SmallIconWidth = 49; // SM_CXSMICON

    /// <summary>Quanto o número pode ser esticado na vertical (o "100" é largo e ficaria baixo).</summary>
    private const float MaxStretch = 1.5f;

    private static readonly Color LowBattery = Color.FromArgb(255, 0xFF, 0x4D, 0x4D);
    private static readonly string IconFont = PickIconFont();

    /// <summary>Símbolo do tipo (null = símbolo do Bluetooth).</summary>
    public static Icon RenderSymbol(DeviceType? type) =>
        Render(type is DeviceType t ? DeviceVisuals.Glyph(t) : DeviceVisuals.BluetoothGlyph, IconFont, FontStyle.Regular, Foreground(), 1);

    public static Icon RenderPercent(int percent) =>
        Render(percent.ToString(), "Segoe UI", FontStyle.Bold, percent <= 20 ? LowBattery : Foreground(), MaxStretch);

    private static Icon Render(string text, string fontName, FontStyle style, Color color, float maxStretch)
    {
        var size = GetSystemMetricsForDpi(SmallIconWidth, GetDpiForSystem());
        using var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        using (var font = new FontFamily(fontName))
        using (var path = new GraphicsPath())
        using (var brush = new SolidBrush(color))
        {
            path.AddString(text, font, (int)style, 100, PointF.Empty, StringFormat.GenericTypographic);

            // Aumenta o contorno até encostar nas bordas e centraliza.
            var box = path.GetBounds();
            var scaleX = Math.Min(size / box.Width, size / box.Height);
            var scaleY = Math.Min(scaleX * maxStretch, size * 0.8f / box.Height);
            scaleY = Math.Max(scaleX, scaleY);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TranslateTransform(size / 2f, size / 2f);
            g.ScaleTransform(scaleX, scaleY);
            g.TranslateTransform(-(box.X + box.Width / 2), -(box.Y + box.Height / 2));
            g.FillPath(brush, path);
        }

        var handle = bmp.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(handle).Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    /// <summary>Branco. Só fica preto se a barra de tarefas for clara, senão o ícone sumiria.</summary>
    private static Color Foreground()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("SystemUsesLightTheme") is int light && light != 0 ? Color.Black : Color.White;
    }

    /// <summary>Windows 11 tem "Segoe Fluent Icons"; o Windows 10 tem "Segoe MDL2 Assets".</summary>
    private static string PickIconFont()
    {
        using var fonts = new InstalledFontCollection();
        return fonts.Families.Any(f => f.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForSystem();

    [DllImport("user32.dll")]
    private static extern int GetSystemMetricsForDpi(int index, uint dpi);
}
