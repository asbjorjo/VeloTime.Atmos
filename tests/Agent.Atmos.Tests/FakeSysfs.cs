namespace VeloTime.Agent.Atmos.Tests;

/// <summary>A folder laid out like <c>/sys</c>, with the files the kernel's bmp280 and sht4x drivers show.</summary>
internal sealed class FakeSysfs : IDisposable
{
    public string Root { get; } = Directory.CreateTempSubdirectory("atmos-sysfs-").FullName;

    /// <summary>A BMP581 in the driver's units: kilopascal and millidegrees Celsius.</summary>
    public string AddBmp581(string kilopascal = "100.639593750", string millicelsius = "21375", int device = 0) =>
        Add($"bus/iio/devices/iio:device{device}", "bmp580", ("in_pressure_input", kilopascal), ("in_temp_input", millicelsius));

    /// <summary>An SHT45 in the driver's units: millidegrees Celsius and thousandths of a percent.</summary>
    public string AddSht45(string millicelsius = "20980", string millipercent = "33250", int device = 2) =>
        Add($"class/hwmon/hwmon{device}", "sht4x", ("temp1_input", millicelsius), ("humidity1_input", millipercent));

    public string Add(string path, string name, params (string File, string Value)[] files)
    {
        var device = Directory.CreateDirectory(Path.Combine(Root, path)).FullName;
        File.WriteAllText(Path.Combine(device, "name"), name + "\n");
        foreach (var (file, value) in files) File.WriteAllText(Path.Combine(device, file), value + "\n");
        return device;
    }

    public void Dispose() => Directory.Delete(Root, recursive: true);
}
