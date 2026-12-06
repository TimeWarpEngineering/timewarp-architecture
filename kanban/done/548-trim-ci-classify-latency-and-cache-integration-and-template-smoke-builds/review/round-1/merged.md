# Round 1 — merged findings
**Date:** 2026-12-06
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: .github/actions/setup-ci/action.yml:66
- Description: The dev CLI cache key does not cover every compile input. `tools/dev-cli/Directory.Build.props` compiles `tests/common/timewarp-testing/in-proc-test-ports.cs` into `dev` (the port base `dev test` and template-smoke export to child processes). `hashFiles` lists `tools/dev-cli/**`, the root props and pins, `msbuild/**`, the analyzer tree, and the editorconfig, and it does not list that file. A commit that changes only the port file restores a `dev.dll` built from the previous contents. ci (fast) still compiles the new source in its Release `dev build`, into a different output. The process already on `PATH` is the cached binary, so the port base CI exports stays old until some other hashed input changes.
- Suggestion: Add `tests/common/timewarp-testing/in-proc-test-ports.cs` to that `hashFiles` list. It is the only `Compile Include` outside `tools/dev-cli/**`.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- One reviewer. Nothing to collapse.

## Evidence

The review prompt listed no screenshots. This task has no `evidence/` directory. No product page was viewed.
