# Round 2 — merged findings
**Date:** 2026-12-06
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: .github/actions/setup-ci/action.yml:67
- Description: The dev CLI cache key did not cover `tests/common/timewarp-testing/in-proc-test-ports.cs`, which `tools/dev-cli/Directory.Build.props` compiles into `dev`. A commit that changed only that file would restore a `dev.dll` built from the previous contents.
- Suggestion: Add that path to the `hashFiles` list.
- Source: general
- Disposition notes: Fixed in `30f9e8bf3`. The restore key now hashes `tests/common/timewarp-testing/in-proc-test-ports.cs`. The save step writes `steps.dev-cli-cache.outputs.cache-primary-key`, so it stores that same key. The file exists at that path. Round 2 found no further compile input the fix was supposed to add.

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

The review prompt listed no screenshots. This task has no `evidence/` directory. No product page was viewed.
