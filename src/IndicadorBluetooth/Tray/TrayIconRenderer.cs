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
///   │   82   │  ← bateria (vermelho se ≤ 20%)
///   └────────┘
/// </summary>
public static class TrayIconRenderer
{
    private const int Size = 32;
    private static readonly Color LowBattery = Color.FromArgb(255, 0xFF, 0x4D, 0x4D);
    private static readonly string IconFont = PickIconFont();

    public static Icon Render(DeviceType? type, int? percent)
    {
        var fore = IsTaskbarDark() ? Color.White : Color.Black;
        var accent = type is DeviceType t && DeviceVisuals.Accent(t) is Windows.UI.Color c
            ? Color.FromArgb(c.A, c.R, c.G, c.B)
            : fore;
        var glyph = type is DeviceType tt ? DeviceVisuals.Glyph(tt) : DeviceVisuals.BluetoothGlyph;

        using var bmp = new Bitmap(Size, Size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            if (percent is not int p)
            {
                // Sem bateria: só o símbolo, grande.
                using var big = new Font(IconFont, 24, GraphicsUnit.Pixel);
                using var brush = new SolidBrush(accent);
                g.DrawString(glyph, big, brush, new RectangleF(0, 0, Size, Size), center);
            }
            else
            {
                using var small = new Font(IconFont, 15, GraphicsUnit.Pixel);
                using var glyphBrush = new SolidBrush(accent);
                g.DrawString(glyph, small, glyphBrush, new RectangleF(0, 0, Size, 16), center);

                var text = p.ToString();
                using var number = new Font("Segoe UI", text.Length >= 3 ? 12 : 16, FontStyle.Bold, GraphicsUnit.Pixel);
                using var numberBrush = new SolidBrush(p <= 20 ? LowBattery : fore);
                g.DrawString(text, number, numberBrush, new RectangleF(-2, 14, Size + 4, 18), center);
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

    /// <summary>A barra de tarefas está no tema escuro?</summary>
    private static bool IsTaskbarDark()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("SystemUsesLightTheme") is not int light || light == 0;
    }

    /// <summary>Windows 11 tem "Segoe Fluent Icons"; o Windows 10 tem "Segoe MDL2 Assets".</summary>
    private static string PickIconFont()
    {
        using var fonts = new InstalledFontCollection();
        return fonts.Families.Any(f => f.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);
}
