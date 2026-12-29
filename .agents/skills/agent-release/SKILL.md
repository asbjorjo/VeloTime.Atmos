---
name: agent-release
description: >-
  Release a VeloTime agent container with versionize: rolling alpha from the
  development branch, manual or stable releases, first prereleases, and checking a
  published version. Use when asked to release, publish, tag, bump the agent
  version, or investigate a failed Publish or Development Release workflow.
---

# Releasing a VeloTime agent

Both agents (X2, P3) release the same way. Names below use `<HW>` for `X2` or `P3`,
and `<dev>` for the development branch named in `AGENTS.md` (`development`). Alphas come
from `<dev>`; stable releases come from `main`.

## How it works

- `.versionize` lists the agent project `VeloTime.Agent.<HW>` (tag `v{version}`).
  Versionize 2.7.0 is pinned in `.config/dotnet-tools.json`.
- Versions come from conventional commits since the last release tag: `feat` is a
  minor bump, `fix`/`perf` a patch, `!` or `BREAKING CHANGE` a major. Other types are
  insignificant, and the workflow exits without releasing (`--exit-insignificant-commits`).
- `.github/workflows/publish.yml` first calls CI (`.github/workflows/ci.yml`: build, tests,
  container image build) and stops if it fails. It then runs versionize, checks the
  produced version, publishes the container `ghcr.io/asbjorjo/velotime-agent-<hw>:<version>` and
  `velotimeagents.azurecr.io/agents/velotime-agent-<hw>:<version>` (the VeloTime agent registry,
  which operators pull from) with `dotnet publish -c Release /t:PublishContainer`, then pushes the
  release commit and tags atomically. Each push also moves `alpha` (prerelease) or `latest` (stable).
- The publish job runs in the `agent-images` GitHub environment, limited to the release branches.
  Its variables `AZURE_CLIENT_ID`, `AZURE_TENANT_ID` and `AGENT_IMAGE` drive a GitHub OIDC sign-in
  to the agent registry (no stored password); Publish fails before tagging when any is missing.
  `AADSTS700213` means the job did not run in that environment; `insufficient_scope` on push means
  `AGENT_IMAGE` names the other agent's repository or velotime-infra has not granted push yet.
- `.github/workflows/prerelease.yml` runs on every push to `<dev>` with prerelease label
  `alpha`, then moves the `alpha` tag and the rolling **Development alpha** GitHub
  prerelease to the published commit. A failed publish leaves the rolling release unchanged.

## Rules

- Never hand-edit `<Version>` in the agent csproj or `CHANGELOG.md`; let versionize
  write them in a `chore(release): <version>` commit.
- Write commit messages so the intended bump is clear. A change meant to ship needs a
  `feat`, `fix` or `perf` commit; `docs`, `chore`, `test` and `ci` alone do not release.
- Do not create or move release tags by hand, except as described for a first prerelease.
- Do not run `dotnet versionize` locally and push the result unless the person asks;
  the workflow is the normal path.

## Tasks

**Ship the current `<dev>` as an alpha.** Merge or push to `<dev>`; watch the
*Development Release* run. Confirm the new `chore(release)` commit, the `v<version>` tag,
the container tag, and that the `alpha` release points at the release commit.

**Manual release.** Run *Publish* via `workflow_dispatch` on the branch to release, with
an optional prerelease label (`alpha`, `beta`, `rc`) or none for a stable release.
With a label, Publish refuses to continue unless the version contains `-<label>.`.
Without a label, Publish refuses to run on any branch other than `main`.

**Stable release.** Merge `<dev>` into `main` with a merge commit (not squash), run
*Publish* on `main` without a label, then merge `main` back into `<dev>` so the
`chore(release)` commit and tag are on both branches before the next alpha.

**First prerelease on a new line.** Versionize keeps the version unchanged when no
matching release baseline exists, even with `--pre-release`. Initialize it explicitly,
for example `dotnet versionize --proj-name VeloTime.Agent.<HW> --release-as 2.0.1-alpha.0`,
review the generated commit and tag, and push only with the person's approval.

**Failed release.** Read the failing step. Typical causes: private package restore
denied (the package must grant this repository Actions read access, see README),
version label mismatch, or a push rejected because `<dev>` moved; rerun after rebasing.
Report what was published (container, tags, commits) and what was not.
