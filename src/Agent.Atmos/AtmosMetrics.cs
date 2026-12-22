using System.Diagnostics.Metrics;

namespace VeloTime.Agent.Atmos;

public sealed class AtmosMetrics
{
    public const string MeterName = "VeloTime.Agent.Atmos";

    private readonly Counter<int> _problems;

    public AtmosMetrics(IMeterFactory meterFactory)
    {
        _problems = meterFactory.Create(MeterName).CreateCounter<int>(
            name: "velotime.agent.atmos.sensor_problems",
            unit: "readings",
            description: "Number of times a sensor chip was missing, could not be read or gave an implausible value");
    }

    public void Problem(string chip) => _problems.Add(1, new KeyValuePair<string, object?>("chip", chip));
}
