# Round 2 — merged findings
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
- File: tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs:78
- Description: (round 1) No test covered the web-server publish strip for the design-time Ramani copy.
- Source: general (round 1)
- Disposition notes: re-verified fixed. `WebServer_Should_PublishNoRamaniAssembly` reads web-server `ResolvedFileToPublish` after `ComputeResolvedFilesToPublishList` (the strip runs AfterTargets of it), asserts the list is not empty and has no `TimeWarp.Ramani*` file. The run is recorded in `## Results` (222 items, no Ramani). The web-server comment now calls the strip a backstop, which matches the recorded probe.

### M2 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj:25
- Description: (round 1) The `_._` wording gave the wrong cause for the design-time copy.
- Source: general (round 1)
- Disposition notes: re-verified fixed in all three places: the web-infrastructure.csproj comment, the test Design region, and the `## Results` summary.

## New findings

- None on the fix delta.

## Duplicates / conflicts

- None.

## Evidence

- No screenshots were listed under evidence/, and the change has no UI.
