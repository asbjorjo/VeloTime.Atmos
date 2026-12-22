using Aspire.Hosting.Azure;

var builder = DistributedApplication.CreateBuilder(args);

// The agent reads the sensors from files the kernel shows under /sys. Here it gets a folder laid out the same way, so
// it runs its real code without a sensor. Edit the files while it runs to try other values or a broken chip.
var sysfs = Path.Combine(builder.AppHostDirectory, "obj", "fake-sysfs");
WriteDevice("bus/iio/devices/iio:device0", ("name", "bmp580"), ("in_pressure_input", "100.639593750"), ("in_temp_input", "21375"));
WriteDevice("class/hwmon/hwmon0", ("name", "sht4x"), ("temp1_input", "20980"), ("humidity1_input", "33250"));

var agentDatabase = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("agentdb");

var messageBus = builder.AddAzureServiceBus("sbemulatorns")
    .RunAsEmulator();
var topic = messageBus.AddServiceBusTopic("velotime-agent");
topic.AddServiceBusSubscription("atmos-agent-subscription", "atmos-agent")
    .WithProperties(subscription =>
    {
        foreach (var command in new[] { "PauseAgentCommand", "ResumeAgentCommand" })
        {
            subscription.Rules.Add(new AzureServiceBusRule(command)
            {
                FilterType = AzureServiceBusFilterType.CorrelationFilter,
                CorrelationFilter = new AzureServiceBusCorrelationFilter
                {
                    Properties = new Dictionary<string, object>
                    {
                        ["agentId"] = "atmos-agent",
                        ["MessageType"] = $"VeloTime.Agent.Interface.Messages.Control.{command}, VeloTime.Agent.Interface"
                    }
                }
            });
        }
    });
// Unfiltered, to look at what the agent sends.
topic.AddServiceBusSubscription("atmos-events-subscription", "atmos-events");

builder.AddProject<Projects.VeloTime_Agent_Atmos>("atmos-agent")
    .WithEnvironment("VELOTIME_AGENT", "atmos-agent")
    .WithEnvironment("Sysfs__Root", sysfs)
    .WithEnvironment("Atmos__HumidityFitted", "true")
    .WithEnvironment("Agent__AtmosphericSensor__Interval", "00:00:10")
    .WithReference(agentDatabase)
    .WithReference(messageBus)
    .WithEnvironment("ConnectionStrings__MessageBus", messageBus.Resource.ConnectionStringExpression)
    .WithEnvironment("MessageBus__TopicName", "velotime-agent")
    .WaitFor(agentDatabase)
    .WaitFor(messageBus);

builder.Build().Run();

void WriteDevice(string path, params (string File, string Value)[] files)
{
    var device = Directory.CreateDirectory(Path.Combine(sysfs, path)).FullName;
    foreach (var (file, value) in files) File.WriteAllText(Path.Combine(device, file), value + "\n");
}
