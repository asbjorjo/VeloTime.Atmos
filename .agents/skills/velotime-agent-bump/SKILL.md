---
name: velotime-agent-bump
description: >-
  Upgrade the VeloTime.Agent library (and other VeloTime.* packages) in a VeloTime
  agent. Use when bumping VeloTime.Agent, investigating library behavior changes,
  or checking whether a known library gap is fixed in a newer version.
---

# Bumping VeloTime.Agent

`VeloTime.Agent` comes from the private GitHub Packages feed
(`https://nuget.pkg.github.com/asbjorjo/index.json`, source name `github`). Its source
lives in the VeloTimer repository. An agent csproj may build against a sibling checkout
`../VeloTimer.new/src/Agent` when present (X2 does); check the csproj before assuming the package is used.

## Steps

1. Read the current version in `Directory.Packages.props` and find the target version
   (`dotnet package search VeloTime.Agent --source github --prerelease`, or the package
   page on GitHub).
2. Inspect the API difference before editing:
   `dnx dotnet-inspect -y -- diff --package VeloTime.Agent@<old>..<new> --breaking`
   (see the `dotnet-inspect` skill). Also check members the agent relies on:
   hosting (`ConfigureAgent`, `RunAgent`), `MessagingService`, `IControlService`,
   storage (`AgentDbContext`), and the contract types the mappers produce.
3. Re-check delivery semantics that the agent documents: which publish paths use the
   outbox, retry behavior, pause/resume and health. Do not assume they are unchanged.
4. Update only `Directory.Packages.props`. Align transitive packages
   (EF Core, Aspire, OpenTelemetry) only when the new version requires it.
5. Restore, build and run the tests. Run infrastructure tests too when the environment
   for them is available; otherwise say they did not run.
6. Update README or `AGENTS.md` statements that name the library version or its
   limitations. If a known gap is now fixed, say how you verified it.
7. Commit as `deps(velotime-agent): bump to <version>` (or `fix:`/`feat:` when the bump
   changes agent behavior that should be released).

## When the library is the problem

Breaking changes without a migration path, regressions, or missing capabilities are
library issues: open or update an issue in the VeloTimer repository as described in
`AGENTS.md`, and keep the agent on the last working version rather than working around it.
