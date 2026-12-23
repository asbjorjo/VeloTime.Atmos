using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace VeloTime.Agent.Atmos.Tests;

/// <summary>
/// Builds the agent host as Program.cs does, in the library's static mode (a Service Bus connection string and no
/// enrollment settings), so nothing is enrolled or fetched and no database or broker is reached.
/// </summary>
internal static class AtmosTestHost
{
    public static readonly DateTimeOffset Start = new(2026, 12, 22, 18, 0, 0, TimeSpan.Zero);

    public static HostApplicationBuilder Builder(string sysfs, Dictionary<string, string?>? settings = null)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            DisableDefaults = true,
            EnvironmentName = Environments.Production
        });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["VELOTIME_AGENT"] = "atmos-test",
            ["ConnectionStrings:MessageBus"] = "Endpoint=sb://localhost/;SharedAccessKeyName=test;SharedAccessKey=dGVzdA==",
            ["ConnectionStrings:AgentDb"] = "Host=localhost;Database=agent;Username=agent;Password=agent",
            ["Sysfs:Root"] = sysfs
        }.Concat(settings ?? []));
        builder.ConfigureAgent(AtmosOptions.AgentType);
        builder.AddAtmos();
        return builder;
    }

    public static (IHost Host, FakeTimeProvider Clock) Build(string sysfs, Dictionary<string, string?>? settings = null)
    {
        var clock = new FakeTimeProvider(Start);
        var builder = Builder(sysfs, settings);
        builder.Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock));
        return (builder.Build(), clock);
    }
}
