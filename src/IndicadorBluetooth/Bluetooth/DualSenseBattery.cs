using System.Runtime.InteropServices;
using IndicadorBluetooth.Core.Services;
using Microsoft.Win32.SafeHandles;
using Windows.Devices.Enumeration;

namespace IndicadorBluetooth.Bluetooth;

/// <summary>
/// Lê a bateria do DualSense direto do controle (HID), porque ele não a informa ao Windows.
///
/// Ao conectar, o controle envia um relatório simples, sem bateria. Pedir os dados de
/// calibração (0x05) faz ele passar a enviar o relatório completo, com bateria.
/// Ele fica assim até desconectar (Steam e outros apps fazem o mesmo).
/// </summary>
public static class DualSenseBattery
{
    private const string HidInterface = "{4D1E55B2-F16F-11CF-88CB-001111000030}";
    private const byte CalibrationReportId = 0x05;
    private const int CalibrationReportSize = 41;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(2);

    public static async Task<int?> ReadAsync(Guid containerId)
    {
        try
        {
            var aqs = $"System.Devices.InterfaceClassGuid:=\"{HidInterface}\" AND System.Devices.ContainerId:=\"{{{containerId}}}\"";
            foreach (var hid in await DeviceInformation.FindAllAsync(aqs))
            {
                if (IsDualSense(hid.Id)) return await ReadReportAsync(hid.Id);
            }
        }
        catch (Exception ex)
        {
            // Controle desconectou no meio da leitura ou outro programa o está usando sozinho.
            System.Diagnostics.Debug.WriteLine($"Erro ao ler o DualSense: {ex.Message}");
        }
        return null;
    }

    /// <summary>Sony (054C), DualSense (0CE6) ou DualSense Edge (0DF2).</summary>
    private static bool IsDualSense(string path) =>
        path.Contains("054c_pid&", StringComparison.OrdinalIgnoreCase) &&
        (path.Contains("pid&0ce6", StringComparison.OrdinalIgnoreCase) ||
         path.Contains("pid&0df2", StringComparison.OrdinalIgnoreCase));

    private static async Task<int?> ReadReportAsync(string path)
    {
        using var handle = CreateFile(path, GenericRead | GenericWrite, ShareReadWrite, IntPtr.Zero, OpenExisting, Overlapped, IntPtr.Zero);
        if (handle.IsInvalid) return null;

        var calibration = new byte[CalibrationReportSize];
        calibration[0] = CalibrationReportId;
        HidD_GetFeature(handle, calibration, calibration.Length);

        // Os primeiros relatórios ainda podem ser do tipo simples: lê até chegar um completo.
        using var timeout = new CancellationTokenSource(Timeout);
        await using var stream = new FileStream(handle, FileAccess.Read, bufferSize: 0, isAsync: true);
        var buffer = new byte[1024];
        while (true)
        {
            var length = await stream.ReadAsync(buffer, timeout.Token);
            if (length == 0) return null;
            if (DualSenseReport.ParseBattery(buffer.AsSpan(0, length)) is int battery) return battery;
        }
    }

    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint ShareReadWrite = 0x3;
    private const uint OpenExisting = 3;
    private const uint Overlapped = 0x40000000;

    [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

    [DllImport("hid.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool HidD_GetFeature(SafeFileHandle device, byte[] buffer, int length);
}
