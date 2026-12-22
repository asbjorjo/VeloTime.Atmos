using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using VeloTime.Agent.Atmosphere;

namespace VeloTime.Agent.Atmos;

/// <summary>Degraded while a chip has a problem, or while no reading has been made for three intervals.</summary>
public sealed class AtmosHealth(IOptions<AtmosphericSensorOptions> options, TimeProvider clock) : IHealthCheck
{
    private sealed record State(DateTime? LastReading, IReadOnlyDictionary<string, string> Problems);

    private volatile State _state = new(null, new Dictionary<string, string>());

    /// <summary>Takes the outcome of a reading at <paramref name="time"/> (UTC): whether any chip measured, and each chip's problem.</summary>
    public void Update(DateTime time, bool measured, IReadOnlyDictionary<string, string> problems) =>
        _state = new State(measured ? time : _state.LastReading, problems);

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var state = _state;
        var data = new Dictionary<string, object>();
        if (state.LastReading is { } last) data["lastReading"] = last;
        foreach (var (chip, problem) in state.Problems) data[chip] = problem;

        if (state.Problems.Count > 0)
            return Task.FromResult(HealthCheckResult.Degraded(
                string.Join(" ", state.Problems.Select(problem => $"{problem.Key}: {problem.Value}.")), data: data));
        if (state.LastReading is not { } reading)
            return Task.FromResult(HealthCheckResult.Degraded("No reading yet; the agent waits for its configuration from Admin.", data: data));
        return Task.FromResult(clock.GetUtcNow().UtcDateTime - reading > 3 * options.Value.Interval
            ? HealthCheckResult.Degraded("The sensors have not been read lately.", data: data)
            : HealthCheckResult.Healthy("The sensors are read.", data));
    }
}
