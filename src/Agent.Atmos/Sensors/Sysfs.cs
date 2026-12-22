using System.Globalization;

namespace VeloTime.Agent.Atmos.Sensors;

/// <summary>Reads sensor values from the files the kernel drivers show under <c>/sys</c>.</summary>
internal static class Sysfs
{
    /// <summary>
    /// The first device under <paramref name="classDirectory"/> whose <c>name</c> file is accepted, or null. Looked up
    /// on every reading: device numbers can change between boots, and a driver can load after the agent starts.
    /// </summary>
    public static async Task<string?> FindDeviceAsync(string classDirectory, Func<string, bool> accepts, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(classDirectory)) return null;
        foreach (var device in Directory.EnumerateDirectories(classDirectory).Order(StringComparer.Ordinal))
        {
            var name = Path.Combine(device, "name");
            if (File.Exists(name) && accepts((await File.ReadAllTextAsync(name, cancellationToken)).Trim())) return device;
        }
        return null;
    }

    /// <summary>The number in a device's file, in the driver's unit. Reading it makes the driver measure.</summary>
    public static async Task<double> ReadNumberAsync(string device, string file, CancellationToken cancellationToken)
    {
        var text = (await File.ReadAllTextAsync(Path.Combine(device, file), cancellationToken)).Trim();
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value)
            ? value
            : throw new InvalidDataException($"{file} holds '{text}', not a number.");
    }
}

/// <summary>
/// Plausible air anywhere a track can be, the limits VeloTime's Timing service checks too. It drops values outside them
/// without telling the agent, so they are refused here, where someone can see it.
/// </summary>
internal static class PlausibleAir
{
    public const double MinTemperature = 193.15, MaxTemperature = 333.15;
    public const double MinPressure = 30_000, MaxPressure = 110_000;

    public static double Temperature(double kelvin) => Check(kelvin, MinTemperature, MaxTemperature, "Temperature", "K");
    public static double Pressure(double pascal) => Check(pascal, MinPressure, MaxPressure, "Pressure", "Pa");

    private static double Check(double value, double min, double max, string quantity, string unit) =>
        value >= min && value <= max
            ? value
            : throw new InvalidDataException(string.Create(CultureInfo.InvariantCulture, $"{quantity} {value} {unit} is outside {min} to {max} {unit}."));
}
