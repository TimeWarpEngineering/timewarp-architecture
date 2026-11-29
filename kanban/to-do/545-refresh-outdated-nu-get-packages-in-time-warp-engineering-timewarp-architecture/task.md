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

## Session

- Minted by ganda task wave run 20261128T223459Z-6b848e
