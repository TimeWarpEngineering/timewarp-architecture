# Round 2 — merged findings
**Date:** 2026-12-04
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 6 | 0 |
| nit | 0 | 1 | 0 |

## Evidence

No screenshots under `evidence/`. This delta is Design-region comments only and has no page output.

## Issues

Carried from round 1. Each fix was checked against the member it names. Details are in `general.md`.

### M1 — Severity: bug — Status: fixed
- File: tools/dev-cli/services/template-smoke/template-smoke-matrix.cs:20; template-smoke-runner.cs:25
- Disposition notes: the false sentence is replaced. The generate-only `DottedSmokeKebabName` check and the
  runner's no-separator reason are both stated.

### M2 — Severity: bug — Status: fixed
- File: tools/dev-cli/services/deploy-runner.cs:48; tools/dev-cli/services/aspire-publish.cs:31
- Disposition notes: both Design regions state the publish environment carries only the passkey host, never secrets.

### M3 — Severity: suggestion — Status: fixed
- File: source/container-apps/yarp/program.cs:27
- Disposition notes: the Task 305 sentence now covers `ConfigureMiddleware` before `MapDefaultEndpoints`.

### M4 — Severity: suggestion — Status: fixed
- File: tools/dev-cli/services/template-smoke/template-smoke-packaging.cs:13
- Disposition notes: `PurgeStaleSmokeCacheEntries` reason restored.

### M5 — Severity: suggestion — Status: fixed
- File: tools/dev-cli/services/aspire-run.cs:18
- Disposition notes: ordinal match reason restored.

### M6 — Severity: suggestion — Status: fixed
- File: tools/dev-cli/services/aspire-deploy-preflight.cs:18
- Disposition notes: the any-status, 401-included rule is restored.

### M7 — Severity: suggestion — Status: fixed
- File: tools/dev-cli/services/deploy/aspire-deploy-cluster.cs:13
- Disposition notes: missing-kind precedence restored.

### M8 — Severity: suggestion — Status: fixed
- File: tools/dev-cli/services/template-smoke/template-smoke-test-tables.cs:12
- Disposition notes: tier-1 presence reason restored.

### M9 — Severity: nit — Status: fixed
- File: tools/dev-cli/services/deploy-pipeline.cs:16
- Disposition notes: the 90-second reason is restored.

## New findings

None.

## Duplicates / conflicts

None.

## Plan alignment

The restatement still matches the task. No misread. The recorded build and targeted tests cover the comment-only
fix delta. No gate was re-run in review.
