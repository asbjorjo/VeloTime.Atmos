using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using VeloTime.Agent.Atmosphere;
using VeloTime.Agent.Model;
using Xunit;

namespace VeloTime.Agent.Atmos.Tests;

public sealed class TrackSensorTests : IDisposable
{
    private readonly FakeSysfs _sysfs = new();
    private IHost? _host;
    private FakeTimeProvider? _clock;

    private void Start(Dictionary<string, string?>? settings = null) => (_host, _clock) = AtmosTestHost.Build(_sysfs.Root, settings);

    private Task<AtmosphericReading?> ReadAsync() =>
        Assert.Single(_host!.Services.GetServices<IAtmosphericSensor>()).ReadAsync(CancellationToken.None);

    private async Task<HealthReportEntry> HealthAsync() =>
        (await _host!.Services.GetRequiredService<HealthCheckService>().CheckHealthAsync(check => check.Name == "atmos")).Entries["atmos"];

    public void Dispose()
    {
        _host?.Dispose();
        _sysfs.Dispose();
    }

    [Fact]
    public async Task Both_chips_make_one_reading_in_SI_units()
    {
        _sysfs.AddBmp581();
        _sysfs.AddSht45();
        Start(new() { ["Atmos:SensorId"] = "infield", ["Atmos:HumidityFitted"] = "true" });

        var reading = await ReadAsync();

        Assert.NotNull(reading);
        Assert.Equal("infield", reading.SensorId);
        Assert.Equal("Indoor", reading.Placement);
        Assert.Equal(AtmosTestHost.Start.UtcDateTime, reading.Time);
        Assert.Equal(DateTimeKind.Utc, reading.Time.Kind);
        Assert.Equal(100_639.59375, reading.Pressure!.Value, 6);
        Assert.Equal(294.13, reading.Temperature!.Value, 6); // the SHT45's, not the BMP581's 294.525
        Assert.Equal(0.3325, reading.RelativeHumidity!.Value, 9);
        Assert.Equal(HealthStatus.Healthy, (await HealthAsync()).Status);
    }

    [Fact]
    public async Task Pressure_sensor_alone_leaves_humidity_out()
    {
        _sysfs.AddBmp581();
        Start();

        var reading = await ReadAsync();

        Assert.NotNull(reading);
        Assert.Equal(294.525, reading.Temperature!.Value, 6);
        Assert.NotNull(reading.Pressure);
        Assert.Null(reading.RelativeHumidity);
        Assert.Equal(HealthStatus.Healthy, (await HealthAsync()).Status);
    }

    [Fact]
    public async Task Humidity_sensor_is_used_without_being_declared()
    {
        _sysfs.AddBmp581();
        _sysfs.AddSht45();
        Start();

        Assert.Equal(0.3325, (await ReadAsync())!.RelativeHumidity!.Value, 9);
    }

    [Fact]
    public async Task Missing_declared_humidity_sensor_degrades_but_still_reads()
    {
        _sysfs.AddBmp581();
        Start(new() { ["Atmos:HumidityFitted"] = "true" });

        Assert.NotNull(await ReadAsync());

        var health = await HealthAsync();
        Assert.Equal(HealthStatus.Degraded, health.Status);
        Assert.Contains("SHT4x", health.Description);
    }

    [Fact]
    public async Task Missing_pressure_sensor_still_sends_temperature_and_humidity()
    {
        _sysfs.AddSht45();
        Start();

        var reading = await ReadAsync();

        Assert.NotNull(reading);
        Assert.Null(reading.Pressure);
        Assert.NotNull(reading.Temperature);
        Assert.NotNull(reading.RelativeHumidity);
        Assert.Contains("BMP58x", (await HealthAsync()).Description);
    }

    [Fact]
    public async Task No_chip_gives_no_reading()
    {
        Start();

        Assert.Null(await ReadAsync());
        Assert.Equal(HealthStatus.Degraded, (await HealthAsync()).Status);
    }

    [Theory]
    [InlineData("0", "21000")]        // no pressure at all
    [InlineData("125.0", "21000")]    // the top of the chip's range, not weather
    [InlineData("100.6", "-273150")]
    [InlineData("100.6", "125000")]
    [InlineData("garbage", "21000")]
    [InlineData("", "21000")]
    [InlineData("NaN", "21000")]
    public async Task Implausible_pressure_chip_is_reported_and_left_out(string kilopascal, string millicelsius)
    {
        _sysfs.AddBmp581(kilopascal, millicelsius);
        _sysfs.AddSht45();
        Start();

        var reading = await ReadAsync();

        Assert.NotNull(reading);
        Assert.Null(reading.Pressure);
        Assert.Equal(294.13, reading.Temperature!.Value, 6);
        Assert.Equal(HealthStatus.Degraded, (await HealthAsync()).Status);
    }

    [Theory]
    [InlineData("-1200", 0)]
    [InlineData("101500", 1)]
    public async Task Humidity_just_past_the_ends_is_cut_to_the_physical_range(string millipercent, double expected)
    {
        _sysfs.AddSht45(millipercent: millipercent);
        Start();

        Assert.Equal(expected, (await ReadAsync())!.RelativeHumidity);
    }

    [Fact]
    public async Task Humidity_outside_the_chips_scale_is_refused()
    {
        _sysfs.AddBmp581();
        _sysfs.AddSht45(millipercent: "250000");
        Start();

        var reading = await ReadAsync();

        Assert.Null(reading!.RelativeHumidity);
        Assert.Equal(294.525, reading.Temperature!.Value, 6);
    }

    [Fact]
    public async Task A_chip_that_stops_answering_is_reported_and_recovers()
    {
        var bmp = _sysfs.AddBmp581();
        _sysfs.AddSht45();
        Start();
        Assert.NotNull((await ReadAsync())!.Pressure);

        // The driver's file is there but reading it fails.
        File.Delete(Path.Combine(bmp, "in_pressure_input"));
        Directory.CreateDirectory(Path.Combine(bmp, "in_pressure_input"));
        Assert.Null((await ReadAsync())!.Pressure);
        Assert.Equal(HealthStatus.Degraded, (await HealthAsync()).Status);

        Directory.Delete(Path.Combine(bmp, "in_pressure_input"));
        _sysfs.AddBmp581();
        Assert.NotNull((await ReadAsync())!.Pressure);
        Assert.Equal(HealthStatus.Healthy, (await HealthAsync()).Status);
    }

    [Fact]
    public async Task Other_devices_are_ignored_and_numbering_does_not_matter()
    {
        _sysfs.Add("bus/iio/devices/iio:device0", "ads1015", ("in_pressure_input", "1"), ("in_temp_input", "1"));
        _sysfs.Add("class/hwmon/hwmon0", "cpu_thermal", ("temp1_input", "61000"));
        _sysfs.AddBmp581(device: 3);
        _sysfs.AddSht45(device: 7);
        Start();

        var reading = await ReadAsync();

        Assert.Equal(294.13, reading!.Temperature!.Value, 6);
        Assert.Equal(100_639.59375, reading.Pressure!.Value, 6);
    }

    [Fact]
    public async Task Health_is_degraded_before_the_first_reading_and_when_readings_stop()
    {
        _sysfs.AddBmp581();
        Start();
        Assert.Equal(HealthStatus.Degraded, (await HealthAsync()).Status);

        await ReadAsync();
        _clock!.Advance(TimeSpan.FromMinutes(3));
        Assert.Equal(HealthStatus.Healthy, (await HealthAsync()).Status);
        _clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(HealthStatus.Degraded, (await HealthAsync()).Status);
    }

    [Theory]
    [InlineData("00:05:00", 14, 16)]
    [InlineData("00:00:01", 0.4, 0.6)] // read every 10 seconds
    [InlineData("01:00:00", 29, 31)] // read every 10 minutes
    public async Task Health_follows_an_interval_changed_while_running(string interval, double healthyMinutes, double degradedMinutes)
    {
        _sysfs.AddBmp581();
        Start();
        var configuration = (IConfigurationRoot)_host!.Services.GetRequiredService<IConfiguration>();
        configuration["Agent:AtmosphericSensor:Interval"] = interval;
        configuration.Reload();
        await ReadAsync();

        _clock!.Advance(TimeSpan.FromMinutes(healthyMinutes));
        Assert.Equal(HealthStatus.Healthy, (await HealthAsync()).Status);

        _clock.Advance(TimeSpan.FromMinutes(degradedMinutes - healthyMinutes));
        Assert.Equal(HealthStatus.Degraded, (await HealthAsync()).Status);
    }
}
