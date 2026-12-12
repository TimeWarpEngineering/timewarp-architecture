# Round 1 — merged findings
**Date:** 2026-12-12
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-server/web-server.csproj:155
- Description: No test or recorded gate covers the new `ExcludeRamaniDesignTimeAssemblyFromPublish` publish strip. The existing web-server test reads only `RuntimeCopyLocalItems`, and the new design-time copy is not one of those items. The Results claim that the published server has no Ramani is not backed by any run in the record.
- Suggestion: Add a test that lists web-server `ResolvedFileToPublish` (`-t:ComputeResolvedFilesToPublishList -getItem:ResolvedFileToPublish`), asserts the list is not empty, and asserts no `TimeWarp.Ramani*` file. Record the run in `## Results`.
- Source: general
- Disposition notes: fixed. `WebServer_Should_PublishNoRamaniAssembly` in `tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs` lists web-server `ResolvedFileToPublish` via `-t:ComputeResolvedFilesToPublishList`, asserts it is not empty and has no `TimeWarp.Ramani*` file. Run recorded in `## Results`. The probe also found no Ramani with the strip target disabled, so the web-server comment now calls the strip a backstop.

### M2 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj:25
- Description: The comment says the package's runtime asset is `_._`. The package ships `lib/net11.0/TimeWarp.Ramani.Classes.dll`; `_._` is in this project's assets file only because of `ExcludeAssets="runtime"`. The same wording is in `tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs:15` and in `## Results`.
- Suggestion: Say that ExcludeAssets=runtime keeps the DLL out of copy-local, so the design-time copy takes it from the package lib folder. Fix all three places.
- Source: general
- Disposition notes: fixed in all three places: the web-infrastructure.csproj comment, the test Design region, and the `## Results` summary now say ExcludeAssets=runtime keeps the DLL out of copy-local, so the design-time copy takes it from the package lib folder.

## Duplicates / conflicts

- None.

## Evidence

- No screenshots were listed under evidence/, and the change has no UI.
