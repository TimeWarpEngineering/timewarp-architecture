## Goal (implementer restatement)

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-architecture.
Filter: TimeWarp.Mediator*
Outdated:
  TimeWarp.Mediator 15.0.0-beta.13 -> 15.0.0-beta.14 (library: source/foundation/foundation-contracts/foundation-contracts.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Mediator.Generators 15.0.0-beta.13 -> 15.0.0-beta.14 (dev-only: PrivateAssets=all on source/container-apps/api/projects/api-server/api-server.csproj)
Bump the dev-only pins in this same task, so one release carries them.
After the bump, build.
Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`.
When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff.
Hand-fix only the ids it reports with no code fix and the sites it leaves.
Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
Edit Directory.Packages.props in this repo only.

Version: set <Version> in source/Directory.Build.props from 2.0.0-beta.54 to 2.0.0-beta.55 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- 2026-12-31 • Implemented the Mediator refresh for wave 20261231T120234Z-bfd3f2.

## Results

Updated TimeWarp.Mediator and TimeWarp.Mediator.Generators together to 15.0.0-beta.14 for the 2.0.0-beta.55 template and platform release. The build produced no new diagnostics, so no analyzer fixes were needed. The wave handles publication after merge.

### How to validate

- Smoke with `./bin/dev build`. Expect zero warnings and errors. Passed with 0 warnings and 0 errors.
- `./bin/dev check-version` passed. Source beta.55 is one increment ahead of published beta.54.
- Smoke with `./bin/dev template-smoke`. Expect both generated apps to build and the default app tests to pass. SmokeDefault and SmokeNoPostgres passed. SmokeDefault contained both beta.14 Mediator pins.
- Generated `source/container-apps/web/features/admin/roles/create-role/create-role-tests.cs` passed 6/6.
- Generated `source/container-apps/api/features/weather-forecast/get-weather-forecasts/get-weather-forecasts-tests.cs` passed 5/5.
- Generated `source/container-apps/web/features/hello/hello/hello-tests.cs` passed 4/4.
- Only package and version properties changed, so no separate production or test source files required a targeted run.
- `ganda repo audit --fix` passed 50 checks with 0 failures and 4 warnings (build-settings, gitignore-scope, workflow-settings, written-paths). No files changed.
