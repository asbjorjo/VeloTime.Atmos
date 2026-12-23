using Microsoft.Extensions.Options;

namespace VeloTime.Agent.Atmos.Sensors;

/// <summary>
/// Bosch BMP580, BMP581 or BMP585 pressure sensor, through the kernel's IIO driver <c>bmp280</c>, which calls all three
/// <c>bmp580</c>. Its files are in the IIO units: kilopascal and thousandths of a degree Celsius.
/// </summary>
internal sealed class Bmp58xChip(IOptions<SysfsOptions> options) : ISensorChip
{
    public string Name => "BMP58x";

    public async Task<ChipValues?> ReadAsync(CancellationToken cancellationToken)
    {
        var device = await Sysfs.FindDeviceAsync(Path.Combine(options.Value.Root, "bus/iio/devices"),
            name => name.StartsWith("bmp58", StringComparison.Ordinal), cancellationToken);
        if (device is null) return null;
        var kilopascal = await Sysfs.ReadNumberAsync(device, "in_pressure_input", cancellationToken);
        var millicelsius = await Sysfs.ReadNumberAsync(device, "in_temp_input", cancellationToken);
        return new ChipValues(
            Temperature: PlausibleAir.Temperature(millicelsius / 1000 + 273.15),
            Pressure: PlausibleAir.Pressure(kilopascal * 1000));
    }
}
