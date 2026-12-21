using IndicadorBluetooth.Core.Models;
using IndicadorBluetooth.Core.Services;

namespace IndicadorBluetooth.Core.Tests;

public class DeviceRepositoryTests
{
    private static readonly DateTime T1 = new(2026, 12, 20, 18, 30, 0);
    private static readonly DateTime T2 = new(2026, 12, 21, 9, 0, 0);

    [Fact]
    public void Novo_dispositivo_conectado_entra_na_lista()
    {
        using var tmp = new TempFolder();
        var repo = new DeviceRepository(tmp.Path);

        repo.Report("a", "Fone JBL", DeviceType.Headphone, true, 82, T1);

        var d = Assert.Single(repo.GetAll());
        Assert.Equal("Fone JBL", d.DisplayName);
        Assert.Equal(82, d.BatteryPercent);
        Assert.Equal(T1, d.LastConnected);
        Assert.True(d.IsConnected);
    }

    [Fact]
    public void Dispositivo_desconectado_nunca_visto_nao_entra()
    {
        using var tmp = new TempFolder();
        var repo = new DeviceRepository(tmp.Path);

        repo.Report("a", "X", DeviceType.Generic, false, null, T1);

        Assert.Empty(repo.GetAll());
    }

    [Fact]
    public void Desconectar_mantem_ultima_conexao_e_bateria()
    {
        using var tmp = new TempFolder();
        var repo = new DeviceRepository(tmp.Path);
        repo.Report("a", "Mouse", DeviceType.Mouse, true, 45, T1);

        repo.Report("a", "Mouse", DeviceType.Mouse, false, null, T2);

        var d = repo.Find("a")!;
        Assert.False(d.IsConnected);
        Assert.Equal(T1, d.LastConnected);
        Assert.Equal(45, d.BatteryPercent);
    }

    [Fact]
    public void Dados_sao_salvos_e_voltam_desconectados()
    {
        using var tmp = new TempFolder();
        var repo = new DeviceRepository(tmp.Path);
        repo.Report("a", "Mouse", DeviceType.Mouse, true, 45, T1);
        repo.Edit("a", "Meu mouse", DeviceType.GenericController);

        var reopened = new DeviceRepository(tmp.Path);

        var d = Assert.Single(reopened.GetAll());
        Assert.Equal("Meu mouse", d.DisplayName);
        Assert.Equal(DeviceType.GenericController, d.DisplayType);
        Assert.False(d.IsConnected);
    }

    [Fact]
    public void Editar_com_nome_vazio_volta_ao_nome_original()
    {
        using var tmp = new TempFolder();
        var repo = new DeviceRepository(tmp.Path);
        repo.Report("a", "Mouse", DeviceType.Mouse, true, 45, T1);
        repo.Edit("a", "Outro", DeviceType.Generic);

        repo.Edit("a", "  ", null);

        var d = repo.Find("a")!;
        Assert.Equal("Mouse", d.DisplayName);
        Assert.Equal(DeviceType.Mouse, d.DisplayType);
    }

    [Fact]
    public void Excluir_remove_e_avisa()
    {
        using var tmp = new TempFolder();
        var repo = new DeviceRepository(tmp.Path);
        repo.Report("a", "Mouse", DeviceType.Mouse, true, 45, T1);
        var avisos = 0;
        repo.Changed += (_, _) => avisos++;

        repo.Delete("a");

        Assert.Empty(repo.GetAll());
        Assert.Equal(1, avisos);
    }

    [Fact]
    public void Lista_mostra_conectados_primeiro()
    {
        using var tmp = new TempFolder();
        var repo = new DeviceRepository(tmp.Path);
        repo.Report("antigo", "A", DeviceType.Generic, true, null, T1);
        repo.Report("antigo", "A", DeviceType.Generic, false, null, T2);
        repo.Report("novo", "B", DeviceType.Generic, true, null, T1);

        Assert.Equal(new[] { "novo", "antigo" }, repo.GetAll().Select(d => d.Id));
    }

    [Theory]
    [InlineData(20, true)]
    [InlineData(21, false)]
    [InlineData(null, false)]
    public void Bateria_baixa_ate_20(int? percent, bool low)
    {
        Assert.Equal(low, new Device { BatteryPercent = percent }.IsBatteryLow);
    }
}
