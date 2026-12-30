## Session

- Implementation under ganda task work 725 on 2026-12-31.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-30T19:50:14Z

## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-architecture.
- Filter: TimeWarp.Ramani*
- TimeWarp.Ramani.UseCases 1.0.0-beta.39 -> 1.0.0-beta.40 (dev-only: tests/tools/architecture-start-tests/architecture-start-tests.csproj)
- TimeWarp.Ramani.Classes 1.0.0-beta.39 -> 1.0.0-beta.40 (dev-only: PrivateAssets=all on source/libraries/timewarp-identity/timewarp-identity.csproj)
- TimeWarp.Ramani.DevTools 1.0.0-beta.39 -> 1.0.0-beta.40 (library: source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj has no PrivateAssets=all)
- TimeWarp.Ramani.Classes.Generators.Sources 1.0.0-beta.39 -> 1.0.0-beta.40 (dev-only: PrivateAssets=all on source/analyzers/timewarp-architecture-analyzers/timewarp-architecture-analyzers.csproj)
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
- Edit Directory.Packages.props in this repo only.
- Version: set `<Version>` in source/Directory.Build.props from 2.0.0-beta.52 to 2.0.0-beta.53 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Results

Updated TimeWarp.Ramani.UseCases, Classes, DevTools and Classes.Generators.Sources together from 1.0.0-beta.39 to 1.0.0-beta.40. Set the shared package and template version to 2.0.0-beta.53 for the release wave. The existing project reference and runtime asset settings are unchanged.

### How to validate

- Smoke — run the gates below and inspect the four Ramani entries in the generated SmokeDefault Directory.Packages.props.
- Expect — both generated variants build, all four pins resolve to beta.40, and the shared release version is one prerelease ahead of beta.52.
- `./bin/dev build` passed with 0 warnings and 0 errors. No new diagnostic IDs required a fix.
- Only MSBuild settings changed. No production source or test files changed. The runtime asset coverage in `tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs` has no standalone Jaribu guard and runs in CI.
- `./bin/dev check-version` passed for all 12 packages at 2.0.0-beta.53.
- `./bin/dev template-smoke` passed for SmokeDefault and SmokeNoPostgres. All four generated SmokeDefault Ramani pins were beta.40.
  - source/container-apps/web/features/admin/roles/create-role/create-role-tests.cs: 6/6 passed standalone.
  - source/container-apps/api/features/weather-forecast/get-weather-forecasts/get-weather-forecasts-tests.cs: 5/5 passed standalone.
  - source/container-apps/web/features/hello/hello/hello-tests.cs: 4/4 passed standalone.
  - tests/container-apps/web/web-jaribu-tests: 712/712 succeeded via MTP.
  - tests/container-apps/api/api-jaribu-tests: 14/14 succeeded via MTP.
  - tests/common/timewarp-testing-tests: 19/19 succeeded via MTP.
- `ganda repo audit --fix` passed with 50 checks, 0 blocking failures and 4 advisory warnings (build-settings, gitignore-scope, workflow-settings and written-paths). The build and template smoke results above held both before and after the central pins changed.
