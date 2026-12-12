# Round 2 — general
**Date:** 2026-12-12
**Scope reviewed:** fix delta since round 1: commit 2fd2188a5 (`web-infrastructure.csproj` comment, `web-server.csproj` comment, `tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs`), plus the updated `## Results` in `task.md`. HEAD 95cb91850.

## Summary

The fix pass adds `WebServer_Should_PublishNoRamaniAssembly`, which runs web-server `ComputeResolvedFilesToPublishList` and reads `ResolvedFileToPublish`. It asserts the list is not empty and holds no `TimeWarp.Ramani*` file. That target pulls referenced projects' copy-to-publish items, and `ExcludeRamaniDesignTimeAssemblyFromPublish` runs after it, so the test covers both `CopyToPublishDirectory=Never` and the backstop strip. The comments in both csproj files and the test Design region now give the right cause: ExcludeAssets=runtime keeps the DLL out of copy-local, and the design-time copy takes it from the package lib folder. The web-server comment now calls the strip a backstop, which matches the recorded probe with the strip disabled. `## Results` records the fix-pass build (0 warnings) and the test run (222 publish items, no Ramani). No new defects in the delta. No targeted command was run.

## Issues

<!-- None. Round 1 M1 and M2 re-verified as fixed. -->
