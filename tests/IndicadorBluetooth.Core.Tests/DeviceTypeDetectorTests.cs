using IndicadorBluetooth.Core.Models;
using IndicadorBluetooth.Core.Services;

namespace IndicadorBluetooth.Core.Tests;

public class DeviceTypeDetectorTests
{
    [Theory]
    [InlineData("DualSense Wireless Controller", DeviceType.PlayStationController)]
    [InlineData("Wireless Controller", DeviceType.PlayStationController)]
    [InlineData("Xbox Wireless Controller", DeviceType.XboxController)]
    [InlineData("8BitDo Pro 2", DeviceType.GenericController)]
    [InlineData("MX Master 3S", DeviceType.Mouse)]
    [InlineData("WH-1000XM4", DeviceType.Headphone)]
    [InlineData("Galaxy Buds2 Pro", DeviceType.Headphone)]
    [InlineData("Galaxy S24", DeviceType.Phone)]
    [InlineData("Coisa Desconhecida", DeviceType.Generic)]
    [InlineData(null, DeviceType.Generic)]
    public void Detecta_pelo_nome(string? name, DeviceType expected)
    {
        Assert.Equal(expected, DeviceTypeDetector.Detect(name));
    }

    [Theory]
    [InlineData(0x5A020C, DeviceType.Phone)]      // smartphone
    [InlineData(0x240404, DeviceType.Headphone)]  // fone vestível
    [InlineData(0x002580, DeviceType.Mouse)]      // periférico apontador
    [InlineData(0x002508, DeviceType.GenericController)] // gamepad
    [InlineData(0x000100, DeviceType.Generic)]    // computador
    public void Detecta_pela_class_of_device(int cod, DeviceType expected)
    {
        Assert.Equal(expected, DeviceTypeDetector.Detect("", (uint)cod));
    }

    [Theory]
    [InlineData(0x03C2, DeviceType.Mouse)]
    [InlineData(0x03C4, DeviceType.GenericController)]
    [InlineData(0x0040, DeviceType.Phone)]
    [InlineData(0x0941, DeviceType.Headphone)]
    [InlineData(0x03C1, DeviceType.Generic)] // teclado
    public void Detecta_pela_appearance(int appearance, DeviceType expected)
    {
        Assert.Equal(expected, DeviceTypeDetector.Detect("", appearance: (ushort)appearance));
    }

    [Fact]
    public void Nome_tem_prioridade_sobre_codigo()
    {
        // Class of Device de gamepad, mas o nome diz Xbox.
        Assert.Equal(DeviceType.XboxController, DeviceTypeDetector.Detect("Xbox Controller", 0x002508));
    }
}
