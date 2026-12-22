---
name: agent-e2e-validate
description: >-
  End-to-end validation of the Atmos agent: sensor files, readings, PostgreSQL outbox
  and message bus delivery, failing sensors, restarts and broker outages. Use when asked
  to validate, smoke test, or verify delivery of an agent change beyond unit tests.
---

# End-to-end validation

The goal is evidence that what the sensors measure is queued and delivered by
`VeloTime.Agent`, checked through the library's supported interfaces.

## Before starting

- Know the source: the AppHost's fake sensor files, or real chips on a Raspberry Pi. Fake
  files prove nothing about chips, drivers, overlays or wiring.
- The AppHost needs Docker, for PostgreSQL and the Service Bus emulator. Without Docker, run
  the agent alone against a local PostgreSQL with `Sysfs__Root` set to a folder laid out like
  `/sys`; that covers readings and the outbox, not delivery.
- Keep connection strings and credentials in the environment or user secrets.

## Run

1. Build first (`dotnet build`), then start the AppHost (`aspire run`) and wait until the agent,
   PostgreSQL and the emulator are healthy. It reads the sensors every 10 seconds.
2. Note the values in `src/VeloTime.Atmos.AppHost/obj/fake-sysfs`, and work out the expected
   reading: kelvin, pascal, and humidity from 0 to 1.
3. Verify, in this order, and record counts:
   - no `Sensor …` warnings in the agent's log;
   - `AtmosphericReadingV1` rows in the library's outbox table (`agent.smb_outbox`), one per
     interval, with the expected values, sensor ID, placement and UTC time;
   - the same messages on the `atmos-events` subscription, with the agent's headers.
4. Break a chip: remove `humidity1_input`, or write a value no air can have. The other chip is
   still sent, missing values are left out rather than zero, one warning is logged, and the
   `atmos` health check is degraded. Restore the file and check that it recovers.
5. Optional, when asked or when the change touches delivery: stop the broker, restart the agent,
   and check which readings were queued, retried, duplicated or lost.
6. Stop only the resources and processes this run started.

## Report

State the source of the values, the expected and observed readings, the counts at each step, and
what was not covered: real chips, linux-arm64, or a real message bus.
