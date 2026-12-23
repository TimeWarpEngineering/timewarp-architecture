# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-architecture

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-architecture.
Filter: (all)
Outdated:
  TimeWarp.Amuru 3.0.0-beta.17 -> 3.0.0-beta.18 (library: tools/agent-identity-cli/Directory.Build.props has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Amuru.Tools 3.0.0-beta.17 -> 3.0.0-beta.18 (dev-only: tools/dev-cli/Directory.Build.props)
  TimeWarp.Ramani.UseCases 1.0.0-beta.34 -> 1.0.0-beta.36 (dev-only: tests/tools/architecture-start-tests/architecture-start-tests.csproj)
  TimeWarp.Ramani.Classes 1.0.0-beta.34 -> 1.0.0-beta.36 (dev-only: PrivateAssets=all on source/libraries/timewarp-identity/timewarp-identity.csproj)
  TimeWarp.Ramani.DevTools 1.0.0-beta.34 -> 1.0.0-beta.36 (library: source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj has no PrivateAssets=all)
  TimeWarp.Ramani.Classes.Generators.Sources 1.0.0-beta.34 -> 1.0.0-beta.36 (dev-only: PrivateAssets=all on source/analyzers/timewarp-architecture-analyzers/timewarp-architecture-analyzers.csproj)
  TimeWarp.Muundo.Conformance 1.0.0-beta.10 -> 1.0.0-beta.12 (dev-only: tests/architecture/architecture-conformance-tests/architecture-conformance-tests.csproj)
  libphonenumber-csharp 9.0.45 -> 9.0.46 (library: source/foundation/foundation-contracts/foundation-contracts.csproj has no PrivateAssets=all)
  MessagePack 4.1.1 -> 4.1.2 (library: source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj has no PrivateAssets=all)
  Microsoft.CodeAnalysis.Workspaces.MSBuild 5.12.0 -> 5.13.0 (dev-only: tests/architecture/architecture-conformance-tests/architecture-conformance-tests.csproj)
  Scalar.AspNetCore 3.5.2 -> 3.6.0 (library: source/foundation/foundation-server/foundation-server.csproj has no PrivateAssets=all)
  Microsoft.Playwright 1.66.0 -> 1.66.1 (dev-only: tests/container-apps/web/web-spa-playwright-tests/web-spa-playwright-tests.csproj)
  Markdig 1.6.0 -> 1.8.0 (library: source/container-apps/web/projects/web-spa/web-spa.csproj has no PrivateAssets=all)
  TimeWarp.State 12.0.0-beta.25 -> 12.0.0-beta.26 (library: source/container-apps/web/projects/web-spa/web-spa.csproj has no PrivateAssets=all)
  TimeWarp.State.Blazor 12.0.0-beta.25 -> 12.0.0-beta.26 (library: source/container-apps/web/projects/web-spa/web-spa.csproj has no PrivateAssets=all)
  TimeWarp.State.Plus 12.0.0-beta.25 -> 12.0.0-beta.26 (library: source/container-apps/web/projects/web-spa/web-spa.csproj has no PrivateAssets=all)
  TimeWarp.State.Telemetry 12.0.0-beta.25 -> 12.0.0-beta.26 (library: source/container-apps/web/projects/web-spa/web-spa.csproj has no PrivateAssets=all)
  TimeWarp.State.DevTools.Export 12.0.0-beta.25 -> 12.0.0-beta.26 (library: source/container-apps/web/projects/web-server/web-server.csproj has no PrivateAssets=all)
  TimeWarp.State.DevTools.Wasm 12.0.0-beta.25 -> 12.0.0-beta.26 (library: source/container-apps/web/projects/web-spa/web-spa.csproj has no PrivateAssets=all)
  TimeWarp.Muundo.DevTools 1.0.0-beta.10 -> 1.0.0-beta.12 (library: source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj has no PrivateAssets=all)
  OpenTelemetry.Instrumentation.AspNetCore 1.21.0 -> 1.22.0 (library: source/container-apps/aspire/projects/aspire-service-defaults/aspire-service-defaults.csproj has no PrivateAssets=all)
  OpenTelemetry.Instrumentation.Http 1.21.0 -> 1.22.0 (library: source/container-apps/aspire/projects/aspire-service-defaults/aspire-service-defaults.csproj has no PrivateAssets=all)
  OpenTelemetry.Instrumentation.Runtime 1.21.0 -> 1.22.0 (library: source/container-apps/aspire/projects/aspire-service-defaults/aspire-service-defaults.csproj has no PrivateAssets=all)
  Microsoft.CodeAnalysis.CSharp.Workspaces 5.12.0 -> 5.13.0 (dev-only: tests/analyzers/timewarp-architecture-analyzers-tests/timewarp-architecture-analyzers-tests.csproj)
Bump the dev-only pins in this same task, so one release carries them.
After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
Edit Directory.Packages.props in this repo only.
Microsoft.CodeAnalysis.CSharp.CodeStyle ceiling Microsoft.CodeAnalysis.CSharp.CodeStyle=sdk-roslyn (5.12.0), selected 5.12.0, deferred incompatible 5.13.0
Microsoft.CodeAnalysis.CSharp ceiling Microsoft.CodeAnalysis.CSharp=sdk-roslyn (5.12.0), selected 5.12.0, deferred incompatible 5.13.0

Version: set <Version> in source/Directory.Build.props from 2.0.0-beta.45 to 2.0.0-beta.46 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Minted by ganda task wave run 20261223T000515Z-1aec6b
- Wave plan: release 2.0.0-beta.46
