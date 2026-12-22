# Repository instructions

VeloTime agent for **atmospheric sensors** (pressure, temperature, humidity) wired to a Raspberry Pi.
Development branch: `development`. Solution: `VeloTime.Atmos.slnx`.

## Purpose and architecture

- This repository is a VeloTime agent: a hardware adapter that reads sensors and turns
  their values into `VeloTime.Agent` contracts. It is not a timing agent and sends no passings.
- The `VeloTime.Agent` library owns PostgreSQL local storage, the message-bus outbox,
  messaging, health, pause/resume control, and the hosting lifecycle. Use its existing
  APIs, configuration and lifecycle. Do not implement a separate persistence layer,
  outbox dispatcher or message-bus client here.
- Keep three layers apart: reading a chip (`ISensorChip`), merging chips into one reading
  (`TrackSensor`), and handoff to the library (`IAtmosphericSensor`).
- Inspect the referenced library's real APIs and delivery guarantees (use the
  `dotnet-inspect` skill) before relying on them. Do not assume transaction, retry,
  acknowledgement or exactly-once semantics the library does not provide.

## Library issues

- Missing features, defects and other issues in `VeloTime.Agent` belong in the
  [VeloTimer repository](https://github.com/asbjorjo/VeloTimer/issues). Search its
  open issues first; if none fits, open one with the agent affected, the library
  version, a minimal reproduction or the observed behavior, and the impact on the agent.
- Do not work around a library gap with agent-local storage, outbox or messaging code.
  Reference the issue from the affected code, documentation or pull request instead.

## Data fidelity

- Send what the sensors measured, in SI units (K, Pa, humidity 0–1), with UTC time.
- Preserve absence rather than substituting zero or defaults.
- Send one reading per measuring point: VeloTime takes temperature and humidity from the
  same reading and does not combine sensors. Never change a sensor ID in code; it is the
  sensor's identity in VeloTime.
- Surface missing, failing or implausible sensors through logging, metrics and health.
  Never drop them silently.

## Layout and conventions

- `Program.cs` uses `ConfigureAgent` and `RunAgent`; keep agent registration in
  `HostingExtensions.cs`.
- Manage package versions centrally in `Directory.Packages.props`. Follow the existing
  C# conventions: `net10.0`, nullable annotations, dependency injection, options and
  hosting patterns.
- The Aspire AppHost under `src/*.AppHost` is the local orchestration entry point. Use
  the Aspire skills when modifying its resources or managing its lifecycle.
- Keep credentials out of source control; use configuration, environment variables,
  user secrets or the dev container's secret store.
- Make focused changes, preserve unrelated worktree changes, and update directly
  affected documentation.

## Build, test and report

- Restore needs private `VeloTime.*` packages from GitHub Packages; see the README.
  Run `dotnet restore` when dependencies need restoring.
- Add focused automated tests with new behavior under `tests/`, then run the smallest
  relevant selection with `dotnet test <test-project>`.
- Infrastructure tests (database, broker, hardware) are opt-in through environment
  variables and must skip explicitly when those are unset.
- Do not report tests as passing when none ran. State which simulator, database,
  broker or hardware coverage was not exercised.

## Releases

- Conventional commits drive versionize. Do not hand-edit `<Version>` or `CHANGELOG.md`.
- A push to the development branch publishes an `alpha` container and moves the
  rolling `alpha` prerelease. Stable releases are published from `main` only, after
  the development branch is merged into it. Use the `agent-release` skill for anything else.
- Dependabot opens dependency updates against the development branch with `fix(deps)`
  (NuGet, releases an alpha) or `ci(deps)` (GitHub Actions) commit messages.
- Dependency graph submission runs only on `main`.

## Git workflow

- Feature work targets the development branch named below, not `main`.
- Before starting changes and before publishing, fetch the latest upstream changes and
  integrate them into the working branch.
- Pull with rebase (`git pull --rebase`), not merge. Rebase topic branches onto the
  latest upstream target branch when appropriate.
- Preserve uncommitted and unrelated work. If a dirty worktree or shared branch prevents
  a safe rebase, stop and ask rather than discarding changes or rewriting others' history.
- Use conventional, atomic commits: one coherent change per commit, with messages such
  as `feat: read the SHT45`, `fix: handle a missing chip`, or `docs: update agent instructions`.
- Stage explicit paths, review the staged diff, and validate relevant behavior before
  committing. Do not mix unrelated refactors or generated files into the change.
- Never force-push without explicit approval; if approved, use `--force-with-lease`.

## Sensors

- The kernel drivers talk to the chips. Read their files under `/sys` through `Sysfs`; do not
  open I²C, SPI or GPIO from the agent. The Pi's header is shared with a radio bonnet that
  belongs to another program.
- Files are in the driver's units (IIO pressure in kPa, temperatures in m°C, hwmon humidity in
  m%). Check units and names against the Raspberry Pi kernel source before adding a chip.
- Look devices up by `name`, never by number: numbers change between boots.
- The image must keep building for linux-arm64 and linux-x64.
- Keep [docs/hardware.md](docs/hardware.md) in step with supported chips and overlays.

## Testing

- Tests live in `tests/Agent.Atmos.Tests` and use `FakeSysfs`, a folder laid out like `/sys`.
  Run them with `dotnet test tests/Agent.Atmos.Tests/Agent.Atmos.Tests.csproj`.
- The AppHost runs the agent on the same kind of fake files. Neither proves anything about real
  chips, drivers or wiring; say so when reporting.

## Shared files

- `deploy/docker-compose.yml` and `deploy/otel-collector.yaml` are copies from `agent/deploy/` in
  VeloTimer. Change them there.
- The skills are copies of those shared by VeloTime.X2 and VeloTime.P3. In `agent-release`, `<HW>`
  is `Atmos` here.
