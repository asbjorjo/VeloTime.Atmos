using Microsoft.Extensions.Options;

namespace VeloTime.Agent.Atmos.Sensors;

/// <summary>
/// Sensirion SHT40, SHT41 or SHT45 temperature and humidity sensor, through the kernel's hwmon driver <c>sht4x</c>. Its
/// files are in thousandths of a degree Celsius and of a percent.
/// </summary>
internal sealed class Sht4xChip(IOptions<SysfsOptions> options) : ISensorChip
{
    public string Name => "SHT4x";

    public async Task<ChipValues?> ReadAsync(CancellationToken cancellationToken)
    {
        var device = await Sysfs.FindDeviceAsync(Path.Combine(options.Value.Root, "class/hwmon"),
            name => name == "sht4x", cancellationToken);
        if (device is null) return null;
        var millicelsius = await Sysfs.ReadNumberAsync(device, "temp1_input", cancellationToken);
        var millipercent = await Sysfs.ReadNumberAsync(device, "humidity1_input", cancellationToken);
        // The chip's scale runs from -6 to 119 %, and near the ends a sound reading can land just outside 0 to 100 %.
        // Sensirion's datasheet has those cut to the physical range.
        if (millipercent is < -6_000 or > 119_000)
            throw new InvalidDataException($"humidity1_input holds {millipercent}, outside the chip's range.");
        return new ChipValues(
            Temperature: PlausibleAir.Temperature(millicelsius / 1000 + 273.15),
            RelativeHumidity: Math.Clamp(millipercent / 100_000, 0, 1));
    }
}
