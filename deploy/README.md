# Docker Compose deployment

[docker-compose.yml](docker-compose.yml) runs the agent on the Raspberry Pi the sensors are wired to, with its
PostgreSQL database, automatic updates (Watchtower) and an opt-in OpenTelemetry collector. Set up and check the
[hardware](../docs/hardware.md) first.

It is the compose file every VeloTime agent type shares, a copy of `agent/deploy/docker-compose.yml` in the VeloTimer
repository: `AGENT_TYPE=atmos` in `.env` picks this agent's image. Change it there, then copy it here. Put local
additions in a `docker-compose.override.yml` next to it.

The images are for linux-arm64 (Raspberry Pi, 64-bit OS) and linux-x64. No port is published and no device mapped: the
agent reads the sensors from `/sys`, which Docker shows every container read-only.

## Install

1. In VeloTime **Admin > Timing installations**, create an installation for the agent at the facility, separate from
   the timing agent's. Admin has no agent type for sensors yet ([VeloTimer#545](https://github.com/asbjorjo/VeloTimer/issues/545)): leave it unknown,
   and set `AGENT_TYPE=atmos` in `.env`.
2. Under **Agent access**, issue an enrollment code and note the registry login under **Agent images**.
3. On the Pi, with this folder copied over:

   ```sh
   cp .env.example .env    # fill in AGENT_ID, ENROLLMENT_CODE and POSTGRES_PASSWORD
   docker login velotimeagents.azurecr.io
   docker compose up -d
   docker compose logs -f agent
   ```

4. On the installation's **Configuration** tab, check the `atmos` section and **save it, also when the defaults fit**.
   The agent reads nothing until a configuration has been saved.

The code works once and for 48 hours, and only the first start needs it: the agent keeps its credential in the
database. `AGENT_VERSION` must be `alpha` (or a version) until the first stable release; there is no `latest` image yet.

## Is it working?

- The agent's log has no `Sensor …` warnings.
- The facility's current conditions in VeloTime show the sensor within a few minutes.
- Admin may show the installation as idle although readings arrive, as readings do not count as
  activity yet ([VeloTimer#544](https://github.com/asbjorjo/VeloTimer/issues/544)).

## Operation

- **Updates**: Watchtower checks the image tag every `WATCHTOWER_INTERVAL` seconds. `AGENT_AUTOUPDATE=false` turns it
  off; then update with `docker compose pull && docker compose up -d`. It pulls with the login in
  `~/.docker/config.json`, which must exist, and has the Docker socket, which equals root on the Pi.
- **Network down**: readings wait in the database and are sent later. VeloTime drops those more than a day old.
- **Reading interval**: 1 minute. For another one, add a `docker-compose.override.yml`:

  ```yaml
  services:
    agent:
      environment:
        Agent__AtmosphericSensor__Interval: "00:05:00"
  ```

- **Telemetry**: off by default. Set `COMPOSE_PROFILES=telemetry` and `OTLP_EXPORT_ENDPOINT` in `.env`.
- **Start over**: `docker compose down -v` deletes the database with its credential and unsent readings; the agent then
  needs a new enrollment code.
