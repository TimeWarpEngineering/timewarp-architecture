# Round 1 — general
**Date:** 2026-12-11
**Scope reviewed:** branch `task/595-add-a-thin-dev-tools-host-to-the-template` vs `master`, the task brief, `## Goal (implementer restatement)`, recorded `## Results` / `### How to validate`, and `evidence/dev-tools-host-about.png`.

## Summary

The change adds the template-owned Blazor Server host at `source/container-apps/web/projects/dev-tools-host`. It references `TimeWarp.DevTools.Shell` 1.0.0-beta.4, calls `AddTimeWarpDevTools()` with no plugin, runs `AddGeneratedMediator<ClientPipeline>()`, and maps the shell with `MapStaticAssets` and `MapTimeWarpDevTools`, which is the composition in timewarp-dev-tools `documentation/writing-a-plugin.md`. `UseStaticWebAssets` matches that repo's standalone host so the shell's static assets resolve from build output. The project sits in the slnx `web` region, and `template.json` already excludes `source/container-apps/web/**` when `web` is off.

The AppHost calls `AddTimeWarpDevTools(DevToolsHostProjectPath)` inside the existing `IsRunMode` block, next to `AddTimeWarpStateDevTools` and `WithTimeWarpStateDevTools`, which stay. `TimeWarp.DevTools.State` is not registered. The hosting package's generic overload only does `new TProject().ProjectPath` and calls this path overload; this AppHost has no `Projects.*` types, so the path matches the package's own contract. The package sets resource name `timewarp-dev-tools`, one `http` endpoint, `ASPNETCORE_ENVIRONMENT=Development`, dashboard text "TimeWarp DevTools", and manifest exclusion. Publish suites and the model facts reject both `timewarp-devtools` and `timewarp-dev-tools`. The names are not substrings of each other, so the existing `ShouldNotContain("timewarp-devtools")` checks do not accidentally cover or collide with the new name.

Recorded gates cover the change: `./bin/dev build` 0/0, the seven aspire-test files (including `RunMode_Should_AddDevToolsHostBesideInspector` and `DevToolsHost_Should_RunAndServeAboutPage`), and default `./bin/dev template-smoke`. This review did not re-run build, test, or audit. The goal restatement matches the task. It states the hosting outcome rather than the generic token; Results record that path-overload choice, and it is not a misread.

## Issues

No issues.
