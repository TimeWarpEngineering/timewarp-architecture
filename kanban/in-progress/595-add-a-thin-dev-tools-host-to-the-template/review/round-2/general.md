# Round 2 — general
**Date:** 2026-12-11
**Scope reviewed:** branch `task/595-add-a-thin-dev-tools-host-to-the-template` vs `master`, with the round-2 delta called out: `WebDevToolsHost` in the Muundo package model. Also the task brief, `## Goal (implementer restatement)`, recorded `## Results` / `### How to validate`, and `evidence/dev-tools-host-about.png`.

## Summary

Round 1 raised nothing. This round re-read the host, the AppHost wiring, the publish and model tests, and the conformance package added after `ci (fast)` refused an unbound `dev-tools-host` project. The host at `source/container-apps/web/projects/dev-tools-host` still references `TimeWarp.DevTools.Shell` 1.0.0-beta.4, calls `AddTimeWarpDevTools()` with no plugin, runs `AddGeneratedMediator<ClientPipeline>()`, and maps the shell with `MapStaticAssets` and `MapTimeWarpDevTools`, which is the composition in the Shell 1.0.0-beta.4 readme. `UseStaticWebAssets` is the extra line that lets those static assets resolve from build output. The project sits in the slnx `web` region, and `template.json` already excludes `source/container-apps/web/**` and `web-server-resource.cs` when `web` is off.

`AddRunModeTooling` still calls `AddTimeWarpDevTools(DevToolsHostProjectPath)` only inside `IsRunMode`, beside `AddTimeWarpStateDevTools` and `WithTimeWarpStateDevTools`. `TimeWarp.DevTools.State` is not registered. A decompile of `TimeWarp.DevTools.Hosting` 1.0.0-beta.4 (`ilspycmd` on the NuGet lib, to check the documented path-overload deviation) shows the generic overload only reads `new TProject().ProjectPath` and calls the path overload. That overload's run-mode path adds a `DotnetProjectResource` named `timewarp-dev-tools`, one `http` endpoint, `ASPNETCORE_ENVIRONMENT=Development`, dashboard text "TimeWarp DevTools", launch-profile exclusion, and manifest exclusion. This AppHost has no `Projects.*` types, so the path overload is the package's contract for this host. The goal restatement states that hosting outcome. It matches the task. Results record the overload choice.

`WebDevToolsHost` is bound to assembly `dev-tools-host` under parent `Web`, the same layer as `WebServer`. The host csproj has no `ProjectReference`. The model already gives every bound project the convention-analyzers edge, and the Design region says that is this host's only edge. Publish suites and the model facts still reject both `timewarp-devtools` and `timewarp-dev-tools`. The names are not substrings of each other.

Recorded gates cover both passes: the first pass has `./bin/dev build` 0/0, the seven aspire-test files, and default `./bin/dev template-smoke`; the CI fix pass has `./bin/dev build` 0/0 and `./bin/dev test --project architecture-conformance-tests`. This review did not re-run build, test, or audit.

## Issues

No issues.
