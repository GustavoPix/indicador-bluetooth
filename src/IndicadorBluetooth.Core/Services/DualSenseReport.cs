namespace IndicadorBluetooth.Core.Services;

/// <summary>
/// Entende os dados que o DualSense envia por Bluetooth.
/// Formato conforme o driver oficial da Sony para Linux (hid-playstation.c).
/// </summary>
public static class DualSenseReport
{
    /// <summary>Relatório completo. O 0x01, enviado logo após conectar, não traz bateria.</summary>
    private const byte FullReportId = 0x31;
    private const int BatteryOffset = 54;

    /// <summary>Bateria de 0 a 100, ou null se o relatório não tiver essa informação.</summary>
    public static int? ParseBattery(ReadOnlySpan<byte> report)
    {
        if (report.Length <= BatteryOffset || report[0] != FullReportId) return null;

        var level = report[BatteryOffset] & 0x0F;
        var charging = report[BatteryOffset] >> 4;
        return charging switch
        {
            // O controle só informa de 10 em 10%: 0 = 0 a 9%, 1 = 10 a 19%... Usa o meio da faixa.
            0 or 1 => Math.Min(level * 10 + 5, 100),
            2 => 100, // carga completa
            _ => null, // erro de carga ou de temperatura
        };
    }
}
