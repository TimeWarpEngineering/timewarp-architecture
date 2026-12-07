# Bump pins in TimeWarpEngineering/timewarp-architecture

## Description

Bump pins in TimeWarpEngineering/timewarp-architecture.
An upstream repo released these packages in this wave, and the central pin is behind that version:
- TimeWarp.Contracts 2.0.0-beta.36 -> 2.0.0-beta.37 (library: source/foundation/foundation-contracts/foundation-contracts.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Mediator 15.0.0-beta.10 -> 15.0.0-beta.11 (library: source/foundation/foundation-contracts/foundation-contracts.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Mediator.Generators 15.0.0-beta.10 -> 15.0.0-beta.11 (dev-only: PrivateAssets=all on source/container-apps/web/projects/web-application/web-application.csproj)
- TimeWarp.Nuru 4.0.0-beta.20 -> 4.0.0-beta.21 (library: tools/agent-identity-cli/Directory.Build.props has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.State 12.0.0-beta.20 -> 12.0.0-beta.21 (library: source/container-apps/web/projects/web-spa/web-spa.csproj has no PrivateAssets=all)
- TimeWarp.State.Blazor 12.0.0-beta.20 -> 12.0.0-beta.21 (library: source/container-apps/web/projects/web-spa/web-spa.csproj has no PrivateAssets=all)
- TimeWarp.State.DevTools.Export 12.0.0-beta.20 -> 12.0.0-beta.21 (library: source/container-apps/web/projects/web-server/web-server.csproj has no PrivateAssets=all)
- TimeWarp.State.DevTools.Hosting 12.0.0-beta.20 -> 12.0.0-beta.21 (library: source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj has no PrivateAssets=all)
- TimeWarp.State.DevTools.Wasm 12.0.0-beta.20 -> 12.0.0-beta.21 (library: source/container-apps/web/projects/web-spa/web-spa.csproj has no PrivateAssets=all)
- TimeWarp.State.Plus 12.0.0-beta.20 -> 12.0.0-beta.21 (library: source/container-apps/web/projects/web-spa/web-spa.csproj has no PrivateAssets=all)
- TimeWarp.State.Telemetry 12.0.0-beta.20 -> 12.0.0-beta.21 (library: source/container-apps/web/projects/web-spa/web-spa.csproj has no PrivateAssets=all)
Move each pin to the released version.

Version: set <Version> in source/Directory.Build.props from 2.0.0-beta.36 to 2.0.0-beta.37 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Goal (implementer restatement)

Move the central pins in `Directory.Packages.props` to the versions upstream released in this wave:
TimeWarp.Contracts 2.0.0-beta.37, TimeWarp.Mediator and .Generators 15.0.0-beta.11, TimeWarp.Nuru
4.0.0-beta.21 (and TimeWarp.Nuru.DevCli, which ships in lockstep), and the seven TimeWarp.State
packages 12.0.0-beta.21. Bump the release `<Version>` from 2.0.0-beta.36 to 2.0.0-beta.37, with the
self-pins (Foundation, Modules, analyzers, Identity, 402) and the timewarp-templates `<Version>`
moving with it in the same commit (task-124 policy).

Acceptance: no old version remains in pins; `dev build` is 0 warnings / 0 errors; `dev check-version` passes.

## Session

- Minted by ganda task wave run 20261206T211935Z-5dd746
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 5631f393-6ded-4898-a15d-fbfc986e75f2, max-turns 500, Done — 2026-12-07T08:35:19Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7), session 74ee02d2-2c52-4be3-93a8-31dde278fd01, ganda session 2747736, max-turns 80, effort 1, roster general, 1 round, disposition clean — 2026-12-07
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 74ee02d2-2c52-4be3-93a8-31dde278fd01, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-12-07T08:37:22Z

## Results

Moves the central pins to this wave's upstream releases: TimeWarp.Contracts 2.0.0-beta.37,
TimeWarp.Mediator and TimeWarp.Mediator.Generators 15.0.0-beta.11, TimeWarp.Nuru and
TimeWarp.Nuru.DevCli 4.0.0-beta.21 (DevCli ships in lockstep with Nuru, so it moves too), and
TimeWarp.State, .Blazor, .Plus, .Telemetry, .DevTools.Export, .DevTools.Hosting and .DevTools.Wasm
12.0.0-beta.21. The release `<Version>` goes from 2.0.0-beta.36 to 2.0.0-beta.37 in
`source/Directory.Build.props` and `timewarp-templates/Directory.Build.props`, and the self-pins
(TimeWarp.Foundation.*, TimeWarp.Modules, the analyzer/generator/attribute packages,
TimeWarp.Identity, TimeWarp.402) move with it in the same commit (task-124 policy). No source
change was needed; the build is clean on the new packages.

### How to validate

- `./bin/dev build` — PASS, 0 errors, 0 warnings (solution, three Jaribu aggregators, dev-cli runfile).
- `./bin/dev check-version` — PASS, source 2.0.0-beta.37 is new and safe to release.
- `./bin/dev deps check` — not available in this repo's dev CLI ("Unknown command").
- Tests: no test file was added or edited and no product type changed (pin bumps only); the full suite runs in CI on the pull request.

Smoke: `git grep -nE '4\.0\.0-beta\.20|12\.0\.0-beta\.20|15\.0\.0-beta\.10"|2\.0\.0-beta\.36' -- ':!kanban'`.
Expect: no output, and `./bin/dev build` reports 0 warnings and 0 errors.

### Review disposition

- Rounds: 1. Effort 1, roster `general`.
- Final counts: bug 0, suggestion 0, nit 0 (0 open, 0 fixed, 0 wontfix).
- Disposition: **clean**. No findings were raised. The restatement's lockstep pins (`TimeWarp.Nuru.DevCli`, the templates `<Version>`, and the eleven task-124 platform pins) match the same-commit rule, so there is no misread.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done
