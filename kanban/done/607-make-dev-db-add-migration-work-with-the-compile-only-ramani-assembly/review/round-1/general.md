# Round 1 — general
**Date:** 2026-12-12
**Scope reviewed:** branch vs master: `web-infrastructure.csproj`, `web-server.csproj`, `postgres-db-context-design-time-factory-infrastructure.cs`, `tools/dev-cli/services/db-ef.cs`, `tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs`, and the task `## Results` record.

## Summary

The change fixes EF design-time by copying the package's `lib/net11.0/TimeWarp.Ramani.Classes.dll` next to web-infrastructure output (a `None` item with `CopyToPublishDirectory=Never` and a flat `TargetPath`), guarded by an MSBuild error when the glob is empty. web-server adds a target that removes the file from `ResolvedFileToPublish`. The option analysis is recorded in the factory's Design region as the task asked. The Goal restatement matches the task. Runtime risk is low: the DLL is not in web-server's deps.json, so the default load context still cannot load it. The gap is that the new publish strip has no test and no recorded publish check. One comment also gives the wrong cause.

## Issues

### Issue 1 — Severity: suggestion
- File: source/container-apps/web/projects/web-server/web-server.csproj:155
- Description: Nothing proves that the published server has no Ramani DLL. `ExcludeRamaniDesignTimeAssemblyFromPublish` is new build logic that ships to every generated app. The new test `WebInfrastructure_Should_CopyRamaniDllForDesignTimeNotPublish` checks only item metadata on web-infrastructure. `WebServer_Should_CopyNoRamaniAssembly` checks `RuntimeCopyLocalItems`, and this copy is not one of those items; the test's own Design region says so. The `None` item now flows into web-server's build output via `GetCopyToOutputDirectoryItems`. `## Results` says "The published server still has no Ramani", but no gate in the record ran a publish or listed `ResolvedFileToPublish`. If the strip target is renamed, or its `AfterTargets` hook stops firing on a future SDK, the DLL lands in the container image and nothing fails.
- Suggestion: Add a web-server case to `domain-model-runtime-assets-tests.cs` with the same `-getItem` pattern, for example `dotnet msbuild web-server.csproj -restore -t:ComputeResolvedFilesToPublishList -getItem:ResolvedFileToPublish`. Assert that no item's file name starts with `TimeWarp.Ramani` and that the list is not empty. Record the run under `## Results`.
- Status: open

### Issue 2 — Severity: nit
- File: source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj:25
- Description: The comment says "the package's runtime asset is _._, so ExcludeAssets=runtime cannot put TimeWarp.Ramani.Classes.dll next to this assembly". The package does ship a runtime DLL (`lib/net11.0/TimeWarp.Ramani.Classes.dll`). `_._` appears in this project's assets file only because `ExcludeAssets="runtime"` excludes it. As written, the cause is backwards, and a reader may think the package has no runtime DLL. The same wording is in the test Design region (`tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs:15`) and in `## Results`.
- Suggestion: Reword, for example: "ExcludeAssets=runtime keeps the package DLL out of copy-local (the assets file records `_._`), so the design-time copy below takes it from the package lib folder directly." Make the same fix in all three places.
- Status: open
