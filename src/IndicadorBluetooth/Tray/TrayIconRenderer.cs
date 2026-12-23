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
/// Desenha o ícone da bandeja: o símbolo do tipo em cima e a % embaixo.
///
///   ┌────────┐
///   │   🎧   │  ← símbolo do tipo
///   │   82   │  ← bateria (vermelha se ≤ 20%)
///   └────────┘
///
/// O Windows dá um espaço pequeno e fixo por ícone. Por isso o desenho não tem margens e
/// é feito no tamanho exato que o Windows usa, para não ser redimensionado e perder nitidez.
/// </summary>
public static class TrayIconRenderer
{
    private const int SmallIconWidth = 49; // SM_CXSMICON

    /// <summary>Quanto um desenho pode ser esticado em uma direção para preencher o espaço.</summary>
    private const float MaxStretch = 1.35f;

    private static readonly Color LowBattery = Color.FromArgb(255, 0xFF, 0x4D, 0x4D);
    private static readonly string IconFont = PickIconFont();

    /// <summary>Sem tipo, usa o símbolo do Bluetooth. Sem %, o símbolo ocupa o ícone inteiro.</summary>
    public static Icon Render(DeviceType? type, int? percent)
    {
        var size = GetSystemMetricsForDpi(SmallIconWidth, GetDpiForSystem());
        var glyph = type is DeviceType t ? DeviceVisuals.Glyph(t) : DeviceVisuals.BluetoothGlyph;
        var fore = Foreground();

        using var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            if (percent is not int p)
            {
                DrawFit(g, glyph, IconFont, FontStyle.Regular, fore, new RectangleF(0, 0, size, size), maxStretch: 1);
            }
            else
            {
                // Metade de baixo para o número, 1 pixel de respiro e o resto para o símbolo.
                var numberHeight = (size + 1) / 2;
                var glyphHeight = size - numberHeight - 1;
                DrawFit(g, glyph, IconFont, FontStyle.Regular, fore, new RectangleF(0, 0, size, glyphHeight), outline: 0.6f);
                DrawFit(g, p.ToString(), "Segoe UI", FontStyle.Bold, p <= 20 ? LowBattery : fore,
                    new RectangleF(0, size - numberHeight, size, numberHeight));
            }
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

    /// <summary>Aumenta o texto até encostar nas bordas da área e centraliza.
    /// O contorno (em pixels) engrossa os símbolos, que têm linhas finas demais nesse tamanho.</summary>
    private static void DrawFit(Graphics g, string text, string fontName, FontStyle style, Color color, RectangleF area,
        float maxStretch = MaxStretch, float outline = 0)
    {
        using var font = new FontFamily(fontName);
        using var path = new GraphicsPath();
        using var brush = new SolidBrush(color);
        path.AddString(text, font, (int)style, 100, PointF.Empty, StringFormat.GenericTypographic);

        area.Inflate(-outline / 2, -outline / 2);
        var box = path.GetBounds();
        var fitX = area.Width / box.Width;
        var fitY = area.Height / box.Height;
        var scale = Math.Min(fitX, fitY);

        var state = g.Save();
        g.TranslateTransform(area.X + area.Width / 2, area.Y + area.Height / 2);
        g.ScaleTransform(Math.Min(fitX, scale * maxStretch), Math.Min(fitY, scale * maxStretch));
        g.TranslateTransform(-(box.X + box.Width / 2), -(box.Y + box.Height / 2));
        g.FillPath(brush, path);
        if (outline > 0)
        {
            using var pen = new Pen(color, outline / scale);
            g.DrawPath(pen, path);
        }
        g.Restore(state);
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
