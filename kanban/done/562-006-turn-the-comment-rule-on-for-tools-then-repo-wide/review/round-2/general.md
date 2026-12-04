# Round 2 — general
**Date:** 2026-12-04
**Scope reviewed:** the fix delta `437419141..6467bcb04` (commit `6467bcb04`, "fix: put the stripped constraints
back in Design"): 11 product files, all Design-region comment lines, plus the task.md record.

## Summary

The fix pass adds or rewrites one Design sentence per round-1 finding. Each new sentence was checked against the
member it names, and each is true. Every added line sits between `#region Design` and its `#endregion`. No
code changed, and no comment landed outside Purpose, Design, or Open Questions. No new defect was found.

## Prior findings re-verified

| ID | Check | Status |
|----|-------|--------|
| M1 | `template-smoke-matrix.cs:20` now says `DottedSmokeName` is generate-only and asserts `appNameKebab` yields `DottedSmokeKebabName`. That matches the constants at lines 62–63 and the generate-only path at `template-smoke-runner.cs:159-161`. The runner Design (lines 25–26) gives the no-separator reason for `name.ToLowerInvariant()` at line 231. | fixed |
| M2 | `deploy-runner.cs:48` states `PublishEnvironment` carries only the passkey host. The method (line 222) returns only the `passkey-rp-host` variable. `aspire-publish.cs:31-33` states `PublishFilesAsync` gets no secrets. | fixed |
| M3 | `yarp/program.cs` Design now states `ConfigureMiddleware` runs before `MapDefaultEndpoints` and why. That matches lines 63–64. | fixed |
| M4 | `template-smoke-packaging.cs:13-15` names `PurgeStaleSmokeCacheEntries` (line 70) and the fixed `2.0.0-smoke` version reason. | fixed |
| M5 | `aspire-run.cs:18-19` names `ValidateLaunchProfile` and `StringComparer.Ordinal`. That matches line 77. | fixed |
| M6 | `aspire-deploy-preflight.cs:18-19` states `RegistryAnswersAsync` counts any HTTP response, 401 included. That matches line 303–304, which returns `(true, null)` on any response. | fixed |
| M7 | `aspire-deploy-cluster.cs:13-14` states the missing-kind precedence. That matches `kindError ?? ValidateKubectlReachable(...)` at line 106. | fixed |
| M8 | `template-smoke-test-tables.cs:12-13` gives the tier-1 presence reason. That matches the "renamed? update FamilyTestArtifacts" failure in `template-smoke-test-runs.cs:108`. | fixed |
| M9 | `deploy-pipeline.cs:16` gives the 90-second reason for `SmokeAttemptTimeout` (line 46). | fixed |

## Record check

`## Results` / `### How to validate` cover this pass: `./bin/dev build` with no warnings, targeted dev-cli test
files for the edited types (the types without a test file are listed, and the build is named as their gate),
and the earlier `template-smoke --matrix` result with the reason it was not re-run. That is enough for a
comment-only delta. No gate was re-run in review.

The rewritten `## Goal (implementer restatement)` still matches the task's scope, handling list, and done bar,
and it adds the round-1 fix list. No misread.

## Issues

None.
