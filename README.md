# VeloTime Atmos agent

VeloTime agent that reads air pressure, temperature and optionally humidity from sensors wired to a Raspberry Pi,
so that VeloTime knows the air density at the track. It uses the
[`VeloTime.Agent`](https://github.com/asbjorjo/VeloTimer) library for enrollment, remote settings, the local outbox
and messaging, like the X2 and P3 agents, and sends no passings.

| Chip | Measures | Kernel driver |
| --- | --- | --- |
| Bosch BMP580, BMP581, BMP585 (e.g. [Adafruit 6407](https://www.adafruit.com/product/6407)) | Pressure, temperature | `bmp280` (IIO, shown as `bmp580`) |
| Sensirion SHT40, SHT41, SHT45, optional | Temperature, humidity | `sht4x` (hwmon) |

- [docs/hardware.md](docs/hardware.md): the Raspberry Pi CM4 with its IO board, wiring, and checks that the sensors work.
- [deploy/README.md](deploy/README.md): running the published image with Docker Compose.

## How it works

The Linux kernel talks to the chips and shows their values as files under `/sys`; the agent only reads those files.
It needs no I²C access, privileged container or device mapping, and never touches other hardware on the header.

Every `Agent:AtmosphericSensor:Interval` (1 minute by default) the library asks `TrackSensor` for a reading.
It reads each chip and sends **one** reading for the measuring point, because VeloTime takes temperature and humidity
from the same reading and does not combine sensors.

- Temperature comes from the humidity chip when it measures, otherwise from the pressure chip.
- A value nobody measured is left out, never sent as zero.
- Time is the Pi's UTC clock when the reading starts. VeloTime drops readings more than 5 minutes ahead or a day old,
  so the clock must be right.
- Values no track can have (outside 193.15–333.15 K or 30 000–110 000 Pa) are refused, as VeloTime would drop them.
- When one chip fails, the other is still sent. The problem is logged when it starts, changes and ends, counted in
  `velotime.agent.atmos.sensor_problems`, and makes the `atmos` health check degraded.
- Readings go through the library's PostgreSQL outbox, so they survive a network outage and are sent afterwards.

## Settings

Set on the installation's **Configuration** tab in Admin, section `atmos`:

| Setting | Default | |
| --- | --- | --- |
| Sensor ID | `track` | Names the measuring point. A new ID starts a new sensor in VeloTime. |
| Placement | `Indoor` | `Indoor` or `Outdoor`. |
| Humidity sensor fitted | off | Report a problem when the humidity chip is missing. A connected one is always used. |

A new agent waits until an administrator has saved a configuration, even if the defaults fit.

The reading interval is not in Admin yet ([VeloTimer#543](https://github.com/asbjorjo/VeloTimer/issues/543)); set `Agent__AtmosphericSensor__Interval` (e.g. `00:05:00`, at least
10 seconds) as an environment variable to change it.

## Development

Restore needs the private `VeloTime.*` packages. [nuget.config](nuget.config) reads `GITHUB_USERNAME` and
`GITHUB_TOKEN` (scope `read:packages`) from the environment:

```sh
export GITHUB_USERNAME="$(gh api user --jq .login)"
export GITHUB_TOKEN="$(gh auth token)"
dotnet build VeloTime.Atmos.slnx
dotnet test tests/Agent.Atmos.Tests/Agent.Atmos.Tests.csproj
```

The tests run without hardware, database or broker, on a folder laid out like `/sys`.

`aspire run` (or running `src/VeloTime.Atmos.AppHost`) starts the agent with PostgreSQL, the Service Bus emulator and
fake sensor files in `src/VeloTime.Atmos.AppHost/obj/fake-sysfs`. Edit those files while it runs to try other values or
a broken chip. The `atmos-events` subscription holds what the agent sent. It needs Docker.

## Releases

A push to `development` publishes an alpha image and a push to `main` a stable one, for linux-x64 and linux-arm64, to
`velotimeagents.azurecr.io/agents/velotime-agent-atmos` and `ghcr.io/asbjorjo/velotime-agent-atmos`. The workflows need:

- Read access for this repository on each private `VeloTime.*` package (package settings, Manage Actions access).
- A GitHub environment `agent-images`, limited to `main` and `development`, with the variables `AZURE_CLIENT_ID`,
  `AZURE_TENANT_ID`, `AGENT_IMAGE` (`velotimeagents.azurecr.io/agents/velotime-agent-atmos`) and `DEPLOY_EXAMPLES_URL`,
  from the agent registry in velotime-infra. Without the first three, a release stops before it is tagged, but after
  the image has gone to ghcr.io.
