# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-architecture

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-architecture.
Filter: TimeWarp.Ramani*
Outdated:
  TimeWarp.Ramani.UseCases 1.0.0-beta.39 -> 1.0.0-beta.40 (dev-only: tests/tools/architecture-start-tests/architecture-start-tests.csproj)
  TimeWarp.Ramani.Classes 1.0.0-beta.39 -> 1.0.0-beta.40 (dev-only: PrivateAssets=all on source/libraries/timewarp-identity/timewarp-identity.csproj)
  TimeWarp.Ramani.DevTools 1.0.0-beta.39 -> 1.0.0-beta.40 (library: source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj has no PrivateAssets=all)
  TimeWarp.Ramani.Classes.Generators.Sources 1.0.0-beta.39 -> 1.0.0-beta.40 (dev-only: PrivateAssets=all on source/analyzers/timewarp-architecture-analyzers/timewarp-architecture-analyzers.csproj)
Bump the dev-only pins in this same task, so one release carries them.
After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
Edit Directory.Packages.props in this repo only.

Version: set <Version> in source/Directory.Build.props from 2.0.0-beta.52 to 2.0.0-beta.53 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Minted by ganda task wave run 20261230T180851Z-555488
- Wave plan: release 2.0.0-beta.53
