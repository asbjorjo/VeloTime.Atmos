using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VeloTime.Agent.Atmosphere;
using VeloTime.Agent.Model;

namespace VeloTime.Agent.Atmos.Sensors;

/// <summary>
/// The measuring point at the track: every chip on the board, sent as one reading. VeloTime takes temperature and
/// humidity from the same reading and does not combine sensors, so the chips must share a sensor ID and a time.
/// </summary>
internal sealed class TrackSensor(IEnumerable<ISensorChip> chips, IOptionsMonitor<AtmosOptions> options, AtmosHealth health,
    AtmosMetrics metrics, TimeProvider clock, ILogger<TrackSensor> logger) : IAtmosphericSensor
{
    private readonly IReadOnlyList<ISensorChip> _chips = chips.ToList();
    private readonly Dictionary<string, string?> _lastProblem = [];

    public async Task<AtmosphericReading?> ReadAsync(CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;
        var time = clock.GetUtcNow().UtcDateTime;
        var measured = new List<ChipValues>();
        var problems = new Dictionary<string, string>();
        foreach (var chip in _chips)
        {
            string? problem = null;
            try
            {
                if (await chip.ReadAsync(cancellationToken) is { } values) measured.Add(values);
                else if (chip is not Sht4xChip || settings.HumidityFitted) problem = "not found; check the wiring and the device tree overlay";
            }
            // A chip that stops answering must not take the other one down with it. The access check covers a container
            // without the right to read /sys.
            catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                problem = exception.Message;
            }
            Report(chip.Name, problem);
            if (problem is not null) problems[chip.Name] = problem;
        }

        // The humidity chip's temperature is the more accurate one, and it belongs with its humidity.
        var air = measured.FirstOrDefault(values => values.RelativeHumidity is not null);
        var pressure = measured.FirstOrDefault(values => values.Pressure is not null);
        var temperature = air?.Temperature ?? pressure?.Temperature;
        health.Update(time, measured.Count > 0, problems);
        if (measured.Count == 0) return null;
        return new AtmosphericReading
        {
            Time = time,
            SensorId = settings.SensorId,
            Placement = settings.Placement,
            Temperature = temperature,
            RelativeHumidity = air?.RelativeHumidity,
            Pressure = pressure?.Pressure,
        };
    }

    /// <summary>Counts every problem, and logs one when it starts, changes or ends rather than at every reading.</summary>
    private void Report(string chip, string? problem)
    {
        if (problem is not null) metrics.Problem(chip);
        var last = _lastProblem.GetValueOrDefault(chip);
        if (problem == last) return;
        _lastProblem[chip] = problem;
        if (problem is not null) logger.LogWarning("Sensor {Chip}: {Problem}", chip, problem);
        else logger.LogInformation("Sensor {Chip} works again.", chip);
    }
}
