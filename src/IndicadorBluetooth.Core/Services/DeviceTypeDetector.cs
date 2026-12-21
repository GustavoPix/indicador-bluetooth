using IndicadorBluetooth.Core.Models;

namespace IndicadorBluetooth.Core.Services;

/// <summary>
/// Descobre o tipo do dispositivo pelo nome e pelos códigos Bluetooth.
/// O nome vem primeiro porque é o que diferencia PS, Xbox e genérico.
/// </summary>
public static class DeviceTypeDetector
{
    private static readonly (DeviceType Type, string[] Words)[] NameRules =
    {
        // Xbox vem antes: o controle Xbox também se chama "Wireless Controller".
        (DeviceType.XboxController, new[] { "xbox" }),
        (DeviceType.PlayStationController, new[] { "dualsense", "dualshock", "wireless controller", "playstation", "ps4", "ps5" }),
        (DeviceType.GenericController, new[] { "controller", "controle", "gamepad", "joystick", "joy-con", "8bitdo", "pro controller" }),
        (DeviceType.Mouse, new[] { "mouse", "mx master", "mx anywhere", "trackball" }),
        (DeviceType.Headphone, new[] { "headphone", "headset", "fone", "buds", "airpods", "earbud", "wh-", "wf-", "jbl", "beats", "bose", "soundcore", "earphone" }),
        (DeviceType.Phone, new[] { "iphone", "galaxy", "pixel", "phone", "redmi", "xiaomi", "moto", "motorola", "oneplus", "poco" }),
    };

    /// <param name="name">Nome do dispositivo.</param>
    /// <param name="classOfDevice">Class of Device (Bluetooth clássico), se houver.</param>
    /// <param name="appearance">Appearance (Bluetooth LE), se houver.</param>
    public static DeviceType Detect(string? name, uint? classOfDevice = null, ushort? appearance = null)
    {
        var lower = (name ?? "").ToLowerInvariant();
        foreach (var (type, words) in NameRules)
        {
            if (words.Any(lower.Contains)) return type;
        }

        if (classOfDevice is uint cod && cod != 0) return FromClassOfDevice(cod);
        if (appearance is ushort app && app != 0) return FromAppearance(app);
        return DeviceType.Generic;
    }

    /// <summary>Class of Device: bits 8-12 = classe principal, bits 2-7 = subclasse.</summary>
    public static DeviceType FromClassOfDevice(uint cod)
    {
        var major = (cod >> 8) & 0x1F;
        var minor = (cod >> 2) & 0x3F;
        return major switch
        {
            0x02 => DeviceType.Phone,
            0x04 => DeviceType.Headphone, // áudio e vídeo
            0x05 when ((minor >> 4) & 0x3) == 0x2 => DeviceType.Mouse, // periférico apontador
            0x05 when (minor & 0x0F) is 0x01 or 0x02 => DeviceType.GenericController, // joystick / gamepad
            _ => DeviceType.Generic,
        };
    }

    /// <summary>Appearance BLE: 10 bits de categoria + 6 bits de subcategoria.</summary>
    public static DeviceType FromAppearance(ushort appearance)
    {
        var category = appearance >> 6;
        return appearance switch
        {
            0x03C2 => DeviceType.Mouse,
            0x03C3 or 0x03C4 => DeviceType.GenericController,
            _ => category switch
            {
                0x001 => DeviceType.Phone,
                0x025 or 0x026 => DeviceType.Headphone, // dispositivos de áudio
                _ => DeviceType.Generic,
            },
        };
    }
}
