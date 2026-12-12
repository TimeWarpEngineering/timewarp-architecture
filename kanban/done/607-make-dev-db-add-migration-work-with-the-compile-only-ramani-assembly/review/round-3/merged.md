# Round 3 — merged findings
**Date:** 2026-12-12
**Sources:** general (effort 2)

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs:82
- Description: (round 1) No test covered the web-server publish strip for the design-time Ramani copy.
- Source: general (round 1)
- Disposition notes: still fixed. The CI fix (commit 25e91da37) makes `WebServer_Should_PublishNoRamaniAssembly` evaluate in the test assembly's configuration, so it no longer needs a Debug build's static-web-asset manifests. It still asserts that the publish list is not empty and has no `TimeWarp.Ramani*` file.

### M2 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj:25
- Description: (round 1) The `_._` wording gave the wrong cause for the design-time copy.
- Source: general (round 1)
- Disposition notes: still fixed. The CI fix delta does not touch it.

## New findings

- None on the CI fix delta (commit 25e91da37).

## Duplicates / conflicts

- None.

## Evidence

- No screenshots were listed under evidence/, and the change has no UI.
