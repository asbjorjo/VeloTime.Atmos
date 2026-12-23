using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VeloTime.Agent.Atmosphere;
using VeloTime.Agent.Capabilities;
using VeloTime.Agent.Configuration;
using VeloTime.Agent.Interface;
using Xunit;

namespace VeloTime.Agent.Atmos.Tests;

public sealed class AtmosHostingTests
{
    [Fact]
    public async Task Agent_reports_its_type_and_the_sensor_capability()
    {
        using var sysfs = new FakeSysfs();
        using var host = AtmosTestHost.Build(sysfs.Root).Host;

        Assert.Equal("Atmos", host.Services.GetRequiredService<IOptions<AgentOptions>>().Value.AgentType);
        // The library's other providers ask the agent database what can be replayed.
        var provider = Assert.Single(host.Services.GetServices<IAgentCapabilityProvider>(),
            provider => provider.GetType().Namespace == typeof(IAtmosphericSensor).Namespace);
        var capability = Assert.Single(await provider.GetCapabilitiesAsync(CancellationToken.None));
        Assert.Equal(AgentCapabilities.AtmosphericSensor, capability.Name);
    }

    [Fact]
    public void Settings_fit_the_schema_Admin_understands()
    {
        var schema = AgentSettingsSchema.For(typeof(AtmosOptions));

        Assert.Empty(AgentSettingsSchema.Check(AtmosOptions.SettingsSection, schema));
        var properties = schema["properties"]!.AsObject();
        Assert.Equal(["sensorId", "placement", "humidityFitted"], properties.Select(property => property.Key));
        Assert.Equal(["Indoor", "Outdoor"], properties["placement"]!["enum"]!.AsArray().Select(value => value!.GetValue<string>()));
        Assert.Equal("track", properties["sensorId"]!["default"]!.GetValue<string>());
    }
}
