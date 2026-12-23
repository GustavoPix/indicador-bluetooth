using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;
using Windows.Storage.Streams;

namespace IndicadorBluetooth.Bluetooth;

/// <summary>
/// Lê a bateria de um dispositivo Bluetooth. Tenta, nesta ordem:
/// 1. A propriedade de bateria do Windows (a mesma de Configurações > Bluetooth).
/// 2. O próprio controle, quando é um DualSense (ele não informa a bateria ao Windows).
/// 3. O serviço de bateria GATT (0x180F), para dispositivos BLE.
/// Devolve null quando o dispositivo não informa bateria.
/// </summary>
public static class BatteryReader
{
    /// <summary>DEVPKEY_Bluetooth_Battery.</summary>
    private const string BatteryKey = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";

    public static async Task<int?> ReadAsync(Guid? containerId, IEnumerable<string> bleIds)
    {
        if (containerId is Guid id)
        {
            var value = await ReadFromWindowsAsync(id) ?? await DualSenseBattery.ReadAsync(id);
            if (value is not null) return value;
        }

        foreach (var bleId in bleIds)
        {
            var value = await ReadFromGattAsync(bleId);
            if (value is not null) return value;
        }

        return null;
    }

    private static async Task<int?> ReadFromWindowsAsync(Guid containerId)
    {
        try
        {
            var aqs = $"System.Devices.ContainerId:=\"{{{containerId}}}\"";
            var nodes = await DeviceInformation.FindAllAsync(aqs, new[] { BatteryKey }, DeviceInformationKind.Device);
            foreach (var node in nodes)
            {
                if (node.Properties.TryGetValue(BatteryKey, out var v) && v is byte b)
                    return Math.Clamp((int)b, 0, 100);
            }
        }
        catch (Exception)
        {
            // Sem permissão ou propriedade inexistente: tenta o próximo método.
        }
        return null;
    }

    private static async Task<int?> ReadFromGattAsync(string bleId)
    {
        try
        {
            using var device = await BluetoothLEDevice.FromIdAsync(bleId);
            if (device is null) return null;

            var services = await device.GetGattServicesForUuidAsync(GattServiceUuids.Battery, BluetoothCacheMode.Cached);
            if (services.Status != GattCommunicationStatus.Success) return null;

            foreach (var service in services.Services)
            {
                using (service)
                {
                    var chars = await service.GetCharacteristicsForUuidAsync(GattCharacteristicUuids.BatteryLevel, BluetoothCacheMode.Cached);
                    if (chars.Status != GattCommunicationStatus.Success || chars.Characteristics.Count == 0) continue;

                    var read = await chars.Characteristics[0].ReadValueAsync(BluetoothCacheMode.Uncached);
                    if (read.Status != GattCommunicationStatus.Success) continue;

                    using var reader = DataReader.FromBuffer(read.Value);
                    return Math.Clamp((int)reader.ReadByte(), 0, 100);
                }
            }
        }
        catch (Exception)
        {
            // Alguns dispositivos (ex.: mouse HID) bloqueiam o acesso GATT.
        }
        return null;
    }
}
