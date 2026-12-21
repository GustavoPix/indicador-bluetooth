using Microsoft.Win32;

namespace IndicadorBluetooth.Helpers;

/// <summary>
/// Liga/desliga "iniciar com o Windows" pela chave Run do usuário.
/// O app é aberto com "--tray" para começar escondido na bandeja.
/// </summary>
public static class StartupManager
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "IndicadorBluetooth";
    public const string TrayArgument = "--tray";

    public static void Apply(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled)
            key.SetValue(ValueName, $"\"{Environment.ProcessPath}\" {TrayArgument}");
        else
            key.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
