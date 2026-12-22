---
name: agent-e2e-validate
description: >-
  End-to-end validation of a VeloTime agent through its Aspire AppHost: decoder or
  simulator input, PostgreSQL storage, outbox and message bus delivery, restarts and
  broker outages. Use when asked to validate, smoke test, or verify delivery of an
  agent change beyond unit tests.
---

# End-to-end validation

The goal is evidence that events received from the decoder side are stored and
delivered by `VeloTime.Agent`, checked through the library's supported interfaces.

## Before starting

- Use the Aspire skills (`aspire`, `aspire-orchestration`, `aspire-monitoring`) to start,
  inspect and stop the AppHost under `src/*.AppHost`.
- Know the event source: a simulator, a real decoder, or none. If none is available,
  say so up front; this skill then covers only startup, storage and broker wiring.
- Keep connection strings and credentials in the environment or user secrets.

## Run

1. Build first (`dotnet build`), then start the AppHost and wait until the agent,
   PostgreSQL and the broker (or emulator) are healthy.
2. Generate a bounded, known set of events (for example a fixed range of passings).
3. Verify, in this order, and record counts:
   - events received by the agent (logs, metrics);
   - rows in the library-managed PostgreSQL storage, with identity and time fields intact;
   - outbox entries committed and dispatched, where the library uses the outbox;
   - messages on the bus, with expected payload shape and headers.
4. Optional fault cases, when asked or when the change touches delivery: stop the broker
   during generation, restart the agent mid-run, and check what was stored, retried,
   duplicated or lost.
5. Stop only the resources and processes this run started.

## Report

State the AppHost, simulator or decoder settings, the expected and observed counts at
each step, and every gap: what could not run (simulator, database, broker, hardware) and
which guarantees the run does not establish. Never infer durability from live delivery.
If the library behaves incorrectly, follow the library-issue rule in `AGENTS.md`.
