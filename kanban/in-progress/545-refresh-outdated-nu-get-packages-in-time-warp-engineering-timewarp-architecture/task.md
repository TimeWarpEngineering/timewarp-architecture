# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-architecture

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-architecture.
Filter: TimeWarp.*
Outdated:
  TimeWarp.Nuru 4.0.0-beta.18 -> 4.0.0-beta.19 (library: tools/agent-identity-cli/Directory.Build.props has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Nuru.DevCli 4.0.0-beta.18 -> 4.0.0-beta.19 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Amuru 3.0.0-beta.11 -> 3.0.0-beta.12 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Amuru.Tools 3.0.0-beta.11 -> 3.0.0-beta.12 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Multiavatar 1.0.0-beta.15 -> 1.0.0-beta.16 (library: source/container-apps/web/projects/web-application/web-application.csproj has no PrivateAssets=all)
  TimeWarp.Jaribu 1.0.0-beta.18 -> 1.0.0-beta.20 (dev-only: tests/common/timewarp-testing-tests/validator-options-guard-tests.cs)
  TimeWarp.Jaribu.TestingPlatform 1.0.0-beta.18 -> 1.0.0-beta.20 (dev-only: tests/common/timewarp-testing-tests/timewarp-testing-tests.csproj)
Bump the dev-only pins in this same task, so one release carries them.
Edit Directory.Packages.props in this repo only.

Version: set <Version> in source/Directory.Build.props from 2.0.0-beta.33 to 2.0.0-beta.34 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Goal (implementer restatement)

The TimeWarp packages this repo consumes are behind nuget.org. This pull request moves those pins forward in `Directory.Packages.props` and raises the repo release version one prerelease step so the wave can publish that set after merge. The suffix stays `-beta.N`. Dev-only pins move in the same change. This task does not tag or push packages.

Acceptance:

- `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` are `4.0.0-beta.19`.
- `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` are `3.0.0-beta.12`.
- `TimeWarp.Multiavatar` is `1.0.0-beta.16`.
- `TimeWarp.Jaribu` and `TimeWarp.Jaribu.TestingPlatform` are `1.0.0-beta.20`.
- Comments that name the Nuru version say `4.0.0-beta.19`. `TimeWarp.Contracts` stays on its own line (`2.0.0-beta.35`). `TimeWarp.Build.Tasks` stays `2.0.1-beta.2`, which is the floor Nuru beta.19 declares.
- `<Version>` in `source/Directory.Build.props` and `timewarp-templates/Directory.Build.props` is `2.0.0-beta.34`.
- The platform `PackageVersion` pins that must equal the release version (Foundation ×5, Modules, analyzers, generators, attributes, Identity, 402) are `2.0.0-beta.34`.
- `./bin/dev check-version` reports the source version one prerelease ahead of the published package.

## Session

- Minted by ganda task wave run 20261128T223459Z-6b848e
- 2026-11-29 implementer: bumped the seven TimeWarp pins in `Directory.Packages.props` and set both `<Version>` properties plus the eleven platform pins to `2.0.0-beta.34`. `TimeWarp.Contracts` stays `2.0.0-beta.35`. Nuru 4.0.0-beta.19's nuspec floor is Amuru 3.0.0-beta.12, Build.Tasks 2.0.1-beta.2, Contracts 2.0.0-beta.35, and Terminal 2.0.0-beta.3; those pins already match. DevCli content is unchanged from beta.18. Multiavatar and Amuru library source are unchanged. Jaribu 1.0.0-beta.20 adds opt-in filters (`--exclude-tag`, `--allow-empty`, `--prove`) and does not change the default runner.
- Boy-scout: the first `ganda repo audit` failed `kanban-landed` because task 542's live kitchen differed from origin-home, and warned `vscode-window-icon`. `ganda repo audit --fix` landed task 542 on origin-home (`63f48f8b7`) and then passed 44/0/0. This branch's tree did not gain those files.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-11-29T02:13:02Z
- Review oracle: reviewer (claude, model claude-opus-5-5), effort 1, roster general, turn cap 80, 1 round, disposition clean — 2026-11-29
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 6c8e5062-a804-4a0f-8dda-a5e15aa77a14, max-turns 80, artifacts general.md, merged.md, disposition.md — 2026-11-29T02:14:09Z

## Results

The outdated TimeWarp pins move forward in this repo, and the release version moves to `2.0.0-beta.34` so the wave can publish that set after merge. `TimeWarp.Nuru` and `TimeWarp.Nuru.DevCli` are `4.0.0-beta.19`. `TimeWarp.Amuru` and `TimeWarp.Amuru.Tools` are `3.0.0-beta.12`. `TimeWarp.Multiavatar` is `1.0.0-beta.16`. `TimeWarp.Jaribu` and `TimeWarp.Jaribu.TestingPlatform` are `1.0.0-beta.20`. Both `<Version>` properties and the eleven platform pins that must equal them are `2.0.0-beta.34`.

### How to validate

Smoke: `./bin/dev check-version`

Expect: source `2.0.0-beta.34`, latest NuGet `2.0.0-beta.33`, and "Version in source is new — safe to release."

- `./bin/dev build` — exit 0. Build completed successfully (79.6s). Warnings are errors, so this is 0 warnings and 0 errors.
- `dotnet run --file source/container-apps/web/features/settings/get-assistant-identity/get-assistant-identity-tests.cs` — exit 0. 7 passed. Covers `MultiavatarGenerator`.
- `dotnet run --file source/container-apps/web/features/profile/get-profile/get-profile-tests.cs` — exit 0. 16 passed. Covers `MultiavatarGenerator`.
- `dotnet run --file tests/common/timewarp-testing-tests/in-proc-test-ports-tests.cs` — exit 0. 11 passed. Standalone Jaribu runfile on `1.0.0-beta.20`.
- `./bin/dev test tests/tools/dev-cli-tests/client-name-scan-tests.cs` — exit 0. 4 passed (`ScanAsync_Given_`). Not a standalone runfile (no `#if !JARIBU_MULTI`); the dev CLI accepts the file. Covers `TimeWarp.Amuru`.
- `./bin/dev test tests/tools/dev-cli-tests/release-packages-tests.cs` — exit 0. 13 passed (2 + 6 + 5). Not a standalone runfile (no `#if !JARIBU_MULTI`); the dev CLI accepts the file. Covers `TimeWarp.Amuru`.
- `tests/container-apps/web/web-spa-integration-tests/features/application/ask-diagnostics-tests.cs` uses `TimeWarp.Amuru` and is not a standalone runfile. Its Design says CI runs the project. Not run here.
- `./bin/dev check-version` — exit 0. Source `2.0.0-beta.34` is one prerelease increment ahead of NuGet `2.0.0-beta.33`.
- `ganda repo audit` — first run exit 1 (`kanban-landed` on task 542, warning `vscode-window-icon`). `ganda repo audit --fix` then passed: 44 passed, 0 failed, 0 warnings.

### Review disposition

- Rounds: 1. Effort 1, roster `general`.
- Final counts: bug 0, suggestion 0, nit 0 (0 open, 0 fixed, 0 wontfix).
- Disposition: **clean**. No findings were raised.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done
