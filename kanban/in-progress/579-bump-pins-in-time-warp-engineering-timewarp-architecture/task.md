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

## Session

- Minted by ganda task wave run 20261206T211935Z-5dd746
