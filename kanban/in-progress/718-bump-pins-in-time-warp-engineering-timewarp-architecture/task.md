# Bump pins in TimeWarpEngineering/timewarp-architecture

## Description

Bump pins in TimeWarpEngineering/timewarp-architecture.
An upstream repo released these packages in this wave, and the central pin is behind that version:
- TimeWarp.Amuru 3.0.0-beta.20 -> 3.0.0-beta.22 (library: tools/agent-identity-cli/Directory.Build.props has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Muundo.DevTools 1.0.0-beta.14 -> 1.0.0-beta.15 (library: source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj has no PrivateAssets=all)
- TimeWarp.Nuru 4.0.0-beta.33 -> 4.0.0-beta.35 (library: tools/agent-identity-cli/Directory.Build.props has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Ramani.Classes 1.0.0-beta.38 -> 1.0.0-beta.39 (dev-only: PrivateAssets=all on source/libraries/timewarp-identity/timewarp-identity.csproj)
- TimeWarp.Ramani.Classes.Generators.Sources 1.0.0-beta.38 -> 1.0.0-beta.39 (dev-only: PrivateAssets=all on source/analyzers/timewarp-architecture-analyzers/timewarp-architecture-analyzers.csproj)
- TimeWarp.Ramani.DevTools 1.0.0-beta.38 -> 1.0.0-beta.39 (library: source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj has no PrivateAssets=all)
Move each pin to the released version.

Version: set <Version> in source/Directory.Build.props from 2.0.0-beta.49 to 2.0.0-beta.50 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Minted by ganda task wave run 20261229T104721Z-cc758c
- Wave plan: release 2.0.0-beta.50
