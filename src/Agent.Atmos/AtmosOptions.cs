using System.ComponentModel.DataAnnotations;
using VeloTime.Agent.Interface;

namespace VeloTime.Agent.Atmos;

/// <summary>The agent's settings: the <c>atmos</c> section on the installation's Configuration tab in Admin.</summary>
public sealed class AtmosOptions
{
    /// <summary>The agent type reported to VeloTime. Its lower case form names the image and the Compose project.</summary>
    public const string AgentType = "Atmos";
    public const string SectionName = "Atmos";
    public const string SettingsSection = "atmos";

    [Display(Name = "Sensor ID", Description = "Names the measuring point. Keep it: a new ID starts a new sensor in VeloTime, with its own history.", Order = 1)]
    [Required, StringLength(64, MinimumLength = 1), RegularExpression(@"^\S(.*\S)?$")]
    public string SensorId { get; set; } = "track";

    [Display(Name = "Placement", Description = "Indoor for a sensor in the hall where riders are, Outdoor for one outside.", Order = 2)]
    [AllowedValues(AtmosphericSensorPlacements.Indoor, AtmosphericSensorPlacements.Outdoor)]
    public string Placement { get; set; } = AtmosphericSensorPlacements.Indoor;

    [Display(Name = "Humidity sensor fitted", Description = "Report a problem when the humidity sensor (SHT4x) is missing. A connected one is always used.", Order = 3)]
    public bool HumidityFitted { get; set; }
}

/// <summary>Where the kernel shows the sensors. Local only, for tests and development without hardware.</summary>
public sealed class SysfsOptions
{
    public const string SectionName = "Sysfs";

    public string Root { get; set; } = "/sys";
}
