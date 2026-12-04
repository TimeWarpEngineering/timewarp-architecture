# Round 1 — merged findings
**Date:** 2026-12-04
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 6 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Evidence

No screenshots under `evidence/`. This change is comments and analyzer configuration only, with no page output.

## Issues

All findings share one cause. The strip deleted a reason or a constraint that the task's handling rule says
moves into Design and names the member. M1 also adds a false Design sentence. Full text is in `general.md`.

### M1 — Severity: bug — Status: open
- File: tools/dev-cli/services/template-smoke/template-smoke-matrix.cs:20 (and template-smoke-runner.cs:229)
- Description: The added Design line "DottedSmokeName has no separator…" is false (`Contoso.Shop`). The runner's
  reason for `name.ToLowerInvariant()` (matrix names have no separators) was lost.
- Suggestion: Rewrite the matrix line to describe the dotted generate-only `appNameKebab` check, and put the
  no-separator reason in the runner Design.
- Source: general
- Disposition notes:

### M2 — Severity: bug — Status: open
- File: tools/dev-cli/services/deploy-runner.cs:220; tools/dev-cli/services/aspire-publish.cs (`PublishFilesAsync`)
- Description: The constraint that the publish environment carries no secrets, only the passkey host, was deleted and
  is in neither Design region.
- Suggestion: Add a Design line in each file that names `PublishEnvironment` / `PublishFilesAsync`.
- Source: general
- Disposition notes:

### M3 — Severity: suggestion — Status: open
- File: source/container-apps/yarp/program.cs:62
- Description: The reason `ConfigureMiddleware` runs before `MapDefaultEndpoints` (a Use after Map does not run for
  a matched request) was lost. Design names only MapReverseProxy.
- Suggestion: Extend the Task 305 Design sentence.
- Source: general
- Disposition notes:

### M4 — Severity: suggestion — Status: open
- File: tools/dev-cli/services/template-smoke/template-smoke-packaging.cs:67
- Description: The reason for `PurgeStaleSmokeCacheEntries` (stale 2.0.0-smoke entries in the global NuGet cache from
  earlier runs) was lost.
- Suggestion: Add a Design line that names the method.
- Source: general
- Disposition notes:

### M5 — Severity: suggestion — Status: open
- File: tools/dev-cli/services/aspire-run.cs:75
- Description: The reason for the `ValidateLaunchProfile` ordinal match (profile names are case-sensitive) was lost.
- Suggestion: Add a Design line.
- Source: general
- Disposition notes:

### M6 — Severity: suggestion — Status: open
- File: tools/dev-cli/services/aspire-deploy-preflight.cs:290
- Description: The `RegistryAnswersAsync` edge case (any HTTP status, 401 included, counts as answering) was lost.
- Suggestion: Add a Design line.
- Source: general
- Disposition notes:

### M7 — Severity: suggestion — Status: open
- File: tools/dev-cli/services/deploy/aspire-deploy-cluster.cs:99
- Description: The `CollectClusterProblems` precedence rule (a missing kind cluster is reported over an unreachable API,
  because it is the root cause) was lost.
- Suggestion: State it in Design.
- Source: general
- Disposition notes:

### M8 — Severity: suggestion — Status: open
- File: tools/dev-cli/services/template-smoke/template-smoke-test-tables.cs:38
- Description: The reason for the `FamilyTestArtifacts` tier-1 presence check (a renamed path would make the absence
  check pass vacuously) was lost.
- Suggestion: Add it to the Task 528 Design sentence.
- Source: general
- Disposition notes:

### M9 — Severity: nit — Status: open
- File: tools/dev-cli/services/deploy-pipeline.cs:45
- Description: The reason for the `SmokeAttemptTimeout` value (a Neon cold start can spend most of the 90 seconds) was lost.
- Suggestion: One Design clause.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- The `PublishFilesAsync` and `PublishEnvironment` losses are one constraint and are collapsed into M2.
- The helper pass also flagged `explorer.exe` exit 1 in `deploy-browser-choice.cs`. That was dropped:
  `services/deploy-browser.cs` Design already states it.

## Plan alignment

The implementer restatement matches the task: same scope, same handling list, same done bar. No misread.
The recorded `## Results` / `### How to validate` covers self-install, `dev build` 0 warnings, both tools test
projects, `template-smoke --matrix`, and the audit. No gate was re-run in review.
