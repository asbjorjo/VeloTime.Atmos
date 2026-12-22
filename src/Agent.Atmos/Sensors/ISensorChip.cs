namespace VeloTime.Agent.Atmos.Sensors;

/// <summary>What a chip measured, in SI units: kelvin, relative humidity as a fraction (0..1) and pascal. Null when it does not measure it.</summary>
public sealed record ChipValues(double? Temperature = null, double? RelativeHumidity = null, double? Pressure = null);

/// <summary>One sensor chip on the board, read through its kernel driver.</summary>
public interface ISensorChip
{
    /// <summary>Short name for logs, metrics and health.</summary>
    string Name { get; }

    /// <summary>
    /// Measures now. Null when the kernel shows no such chip.
    /// </summary>
    /// <exception cref="IOException">The chip did not answer.</exception>
    /// <exception cref="InvalidDataException">The chip answered with something that is not a plausible measurement.</exception>
    Task<ChipValues?> ReadAsync(CancellationToken cancellationToken);
}
