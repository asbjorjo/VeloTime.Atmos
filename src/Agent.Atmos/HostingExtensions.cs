using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Metrics;
using VeloTime.Agent.Atmos.Sensors;
using VeloTime.Agent.Atmosphere;

namespace VeloTime.Agent.Atmos;

public static class StartupExtensions
{
    /// <summary>
    /// Adds the track's sensors. The library reads them on <c>Agent:AtmosphericSensor:Interval</c>, once the agent has its
    /// configuration, and sends the readings.
    /// </summary>
    public static IHostApplicationBuilder AddAtmos(this IHostApplicationBuilder builder)
    {
        var services = builder.Services;

        // Set on the installation's Configuration tab in Admin.
        builder.AddAgentSettings<AtmosOptions>(AtmosOptions.SettingsSection, AtmosOptions.SectionName);
        // Local only: where the kernel shows the sensors.
        services.AddOptions<SysfsOptions>().Bind(builder.Configuration.GetSection(SysfsOptions.SectionName));

        services.AddSingleton<AtmosMetrics>();
        services.ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddMeter(AtmosMetrics.MeterName));
        services.AddSingleton<ISensorChip, Bmp58xChip>();
        services.AddSingleton<ISensorChip, Sht4xChip>();
        services.AddSingleton<AtmosHealth>();
        services.AddHealthChecks().AddCheck<AtmosHealth>("atmos");
        services.AddSingleton<IAtmosphericSensor, TrackSensor>();

        return builder;
    }
}
