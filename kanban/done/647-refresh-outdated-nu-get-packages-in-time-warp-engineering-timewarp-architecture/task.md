# Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-architecture

## Description

Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-architecture.
Filter: TimeWarp*
Outdated:
  TimeWarp.Terminal 2.0.0-beta.8 -> 2.0.0-beta.9 (library: tools/agent-identity-cli/Directory.Build.props has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Build.Tasks 2.0.1-beta.3 -> 2.0.1-beta.4 (dev-only: PrivateAssets=all on Directory.Build.props)
  TimeWarp.Multiavatar 1.0.0-beta.18 -> 1.0.0-beta.20 (library: source/container-apps/web/projects/web-application/web-application.csproj has no PrivateAssets=all)
  TimeWarp.Contracts 2.0.0-beta.38 -> 2.0.0-beta.40 (library: source/foundation/foundation-contracts/foundation-contracts.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Ramani.UseCases 1.0.0-beta.32 -> 1.0.0-beta.34 (dev-only: tests/tools/architecture-start-tests/architecture-start-tests.csproj)
  TimeWarp.Ramani.Classes 1.0.0-beta.32 -> 1.0.0-beta.34 (dev-only: PrivateAssets=all on source/libraries/timewarp-identity/timewarp-identity.csproj)
  TimeWarp.Ramani.Classes.Generators.Sources 1.0.0-beta.32 -> 1.0.0-beta.34 (dev-only: PrivateAssets=all on source/analyzers/timewarp-architecture-analyzers/timewarp-architecture-analyzers.csproj)
  TimeWarp.Muundo.Conformance 1.0.0-beta.8 -> 1.0.0-beta.10 (dev-only: tests/architecture/architecture-conformance-tests/architecture-conformance-tests.csproj)
  TimeWarp.Mediator 15.0.0-beta.12 -> 15.0.0-beta.13 (library: source/foundation/foundation-contracts/foundation-contracts.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.Mediator.Generators 15.0.0-beta.12 -> 15.0.0-beta.13 (dev-only: PrivateAssets=all on source/container-apps/api/projects/api-server/api-server.csproj)
  TimeWarp.State 12.0.0-beta.23 -> 12.0.0-beta.24 (library: source/container-apps/web/projects/web-spa/web-spa.csproj has no PrivateAssets=all)
  TimeWarp.State.Blazor 12.0.0-beta.23 -> 12.0.0-beta.24 (library: source/container-apps/web/projects/web-spa/web-spa.csproj has no PrivateAssets=all)
  TimeWarp.State.Plus 12.0.0-beta.23 -> 12.0.0-beta.25 (library: source/container-apps/web/projects/web-spa/web-spa.csproj has no PrivateAssets=all)
  TimeWarp.State.Telemetry 12.0.0-beta.23 -> 12.0.0-beta.25 (library: source/container-apps/web/projects/web-spa/web-spa.csproj has no PrivateAssets=all)
  TimeWarp.State.DevTools.Export 12.0.0-beta.23 -> 12.0.0-beta.25 (library: source/container-apps/web/projects/web-server/web-server.csproj has no PrivateAssets=all)
  TimeWarp.State.DevTools.Wasm 12.0.0-beta.23 -> 12.0.0-beta.25 (library: source/container-apps/web/projects/web-spa/web-spa.csproj has no PrivateAssets=all)
  TimeWarp.DevTools.Shell 1.0.0-beta.6 -> 1.0.0-beta.8 (library: source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj has no PrivateAssets=all)
  TimeWarp.DevTools.State 1.0.0-beta.6 -> 1.0.0-beta.8 (library: source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
  TimeWarp.DevTools.Hosting 1.0.0-beta.6 -> 1.0.0-beta.8 (library: source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj has no PrivateAssets=all)
  TimeWarp.SourceGenerators 1.0.0-beta.22 -> 1.0.0-beta.23 (dev-only: PrivateAssets=all on Directory.Build.props)
Bump the dev-only pins in this same task, so one release carries them.
After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
Edit Directory.Packages.props in this repo only.

Version: set <Version> in source/Directory.Build.props from 2.0.0-beta.43 to 2.0.0-beta.44 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Session

- Minted by ganda task wave run 20261221T174011Z-90a06e
- Wave plan: release 2.0.0-beta.44

## Resume note

2026-12-22

```text
Resume the existing Architecture task 647 from its current branch. The stop was the screenshot evidence gate, after replacing stale scan targets. Keep the 2.0.0-beta.44 version, the updated Nuru and Nuru.DevCli 4.0.0-beta.28, Amuru and Amuru.Tools 3.0.0-beta.17, Terminal 2.0.0-beta.10, State and State.Blazor 12.0.0-beta.25, and other dependency and audit fixes already committed. Capture each actual route with Playwright on the task build, and commit all six images plus the evidence README and links in Results:
- /Counter -> evidence/counter.png
- /DesignSystem/ -> evidence/design-system.png
- /Admin/Roles -> evidence/admin-roles.png
- /Admin/Principals -> evidence/admin-principals.png
- / -> evidence/page.png
- /Admin/Feedback -> evidence/admin-feedback.png

Use the appropriate authenticated principal where required and identify the route, principal, and what to look at for each image. A page-registry-tests.png screenshot alone did not satisfy the gate. Record the unchanged master nightly baseline https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/50850881005 for the AskSurface Playwright case CtrlK_Should_ShowAsk_And_TheKeyState and record any new regression separately. Carry this existing task through evidence, review, CI, and merge. The release is separately coordinated after verifying the merge and release guards.
```
