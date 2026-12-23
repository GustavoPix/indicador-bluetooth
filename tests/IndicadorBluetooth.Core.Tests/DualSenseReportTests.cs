using IndicadorBluetooth.Core.Services;

namespace IndicadorBluetooth.Core.Tests;

public class DualSenseReportTests
{
    [Theory]
    [InlineData(0x00, 5)]     // quase vazio
    [InlineData(0x07, 75)]    // usando a bateria
    [InlineData(0x0A, 100)]   // cheio
    [InlineData(0x14, 45)]    // carregando
    [InlineData(0x29, 100)]   // carga completa
    [InlineData(0xA5, null)]  // erro de temperatura
    [InlineData(0xF5, null)]  // erro de carga
    public void Le_a_bateria_do_relatorio_completo(int status, int? expected)
    {
        Assert.Equal(expected, DualSenseReport.ParseBattery(Report(0x31, (byte)status)));
    }

    [Fact]
    public void Relatorio_simples_nao_tem_bateria()
    {
        Assert.Null(DualSenseReport.ParseBattery(Report(0x01, 0x07)));
    }

    [Fact]
    public void Relatorio_curto_ou_vazio_nao_quebra()
    {
        Assert.Null(DualSenseReport.ParseBattery([]));
        Assert.Null(DualSenseReport.ParseBattery([0x31, 0x00]));
    }

    private static byte[] Report(byte id, byte status)
    {
        var report = new byte[78];
        report[0] = id;
        report[54] = status;
        return report;
    }
}
