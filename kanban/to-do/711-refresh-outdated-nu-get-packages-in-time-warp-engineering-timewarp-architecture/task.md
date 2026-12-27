# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-architecture

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-architecture.
Filter: TimeWarp.*
Outdated:
  TimeWarp.Nuru 4.0.0-beta.30 -> 4.0.0-beta.31 (library: tools/agent-identity-cli/Directory.Build.props has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Nuru.DevCli 4.0.0-beta.30 -> 4.0.0-beta.31 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Amuru 3.0.0-beta.18 -> 3.0.0-beta.19 (library: tools/agent-identity-cli/Directory.Build.props has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Amuru.Tools 3.0.0-beta.18 -> 3.0.0-beta.19 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Terminal 2.0.0-beta.10 -> 2.0.0-beta.11 (library: tools/agent-identity-cli/Directory.Build.props has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Build.Tasks 2.0.1-beta.4 -> 2.0.1-beta.5 (dev-only: PrivateAssets=all on Directory.Build.props)
  TimeWarp.Multiavatar 1.0.0-beta.20 -> 1.0.0-beta.21 (library: source/container-apps/web/projects/web-application/web-application.csproj has no PrivateAssets=all)
  TimeWarp.Contracts 2.0.0-beta.40 -> 2.0.0-beta.41 (library: source/foundation/foundation-contracts/foundation-contracts.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Ramani.UseCases 1.0.0-beta.36 -> 1.0.0-beta.38 (dev-only: tests/tools/architecture-start-tests/architecture-start-tests.csproj)
  TimeWarp.Ramani.Classes 1.0.0-beta.36 -> 1.0.0-beta.38 (dev-only: PrivateAssets=all on source/libraries/timewarp-identity/timewarp-identity.csproj)
  TimeWarp.Ramani.DevTools 1.0.0-beta.36 -> 1.0.0-beta.38 (library: source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj has no PrivateAssets=all)
  TimeWarp.Ramani.Classes.Generators.Sources 1.0.0-beta.36 -> 1.0.0-beta.38 (dev-only: PrivateAssets=all on source/analyzers/timewarp-architecture-analyzers/timewarp-architecture-analyzers.csproj)
  TimeWarp.Muundo.Conformance 1.0.0-beta.12 -> 1.0.0-beta.14 (dev-only: tests/architecture/architecture-conformance-tests/architecture-conformance-tests.csproj)
  TimeWarp.Muundo.DevTools 1.0.0-beta.12 -> 1.0.0-beta.14 (library: source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj has no PrivateAssets=all)
  TimeWarp.Jaribu 1.0.0-beta.25 -> 1.0.0-beta.27 (dev-only: tests/common/timewarp-testing-tests/in-proc-test-ports-tests.cs)
  TimeWarp.Jaribu.TestingPlatform 1.0.0-beta.25 -> 1.0.0-beta.27 (dev-only: tests/analyzers/timewarp-architecture-analyzers-tests/timewarp-architecture-analyzers-tests.csproj)
  TimeWarp.SourceGenerators 1.0.0-beta.23 -> 1.0.0-beta.24 (dev-only: PrivateAssets=all on Directory.Build.props)
Bump the dev-only pins in this same task, so one release carries them.
After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
Edit Directory.Packages.props in this repo only.

Version: set <Version> in source/Directory.Build.props from 2.0.0-beta.47 to 2.0.0-beta.48 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Minted by ganda task wave run 20261227T201055Z-924303
- Wave plan: release 2.0.0-beta.48
