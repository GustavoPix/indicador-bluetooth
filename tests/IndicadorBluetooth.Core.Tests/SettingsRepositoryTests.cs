using IndicadorBluetooth.Core.Models;
using IndicadorBluetooth.Core.Services;

namespace IndicadorBluetooth.Core.Tests;

public class SettingsRepositoryTests
{
    [Fact]
    public void Padrao_e_um_icone_por_dispositivo()
    {
        using var tmp = new TempFolder();
        var s = new SettingsRepository(tmp.Path).Settings;

        Assert.Equal(TrayMode.PerDevice, s.TrayMode);
        Assert.False(s.StartWithWindows);
        Assert.Equal(30, s.RefreshSeconds);
    }

    [Fact]
    public void Salva_e_le_de_novo()
    {
        using var tmp = new TempFolder();
        var repo = new SettingsRepository(tmp.Path);
        repo.Settings.TrayMode = TrayMode.Single;
        repo.Settings.StartWithWindows = true;
        repo.Save();

        var s = new SettingsRepository(tmp.Path).Settings;

        Assert.Equal(TrayMode.Single, s.TrayMode);
        Assert.True(s.StartWithWindows);
    }

    [Fact]
    public void Arquivo_corrompido_volta_ao_padrao()
    {
        using var tmp = new TempFolder();
        File.WriteAllText(Path.Combine(tmp.Path, "settings.json"), "{ isso não é json");

        var s = new SettingsRepository(tmp.Path).Settings;

        Assert.Equal(TrayMode.PerDevice, s.TrayMode);
    }
}
