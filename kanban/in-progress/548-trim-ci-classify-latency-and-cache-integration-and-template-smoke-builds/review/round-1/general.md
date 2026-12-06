# Round 1 — general
**Date:** 2026-12-06
**Scope reviewed:** branch `task/548-trim-ci-classify-latency-and-cache-integration-and` vs `master` (merge-base `550c8c8bc`). Setup-ci dev CLI cache, workflow invocations, `BuildCommand.SolutionOnly`, and the shape check. Compared with `## Goal (implementer restatement)` and the original requirements.

## Summary

Setup-ci compiles `tools/dev-cli/dev.cs` once per content hash, caches that output, and puts `dev` on `PATH`. Classify, the ci-group legs, template-smoke, skill-lint, pack, and release call `dev` instead of `dotnet run --file`. `dev workflow` still builds the whole tree for the fast group and for a run with no group; the integration and publish legs build the `.slnx` only, and the test step still builds unlisted projects in the selected group. The recorded `./bin/dev build`, targeted `./bin/dev test`, `./bin/dev template-smoke`, and `./bin/dev lint-skills` results cover that change. The goal restatement matches the original task. The cache key misses a file the CLI compiles, so a later job can run a stale `dev`.

## Issues

### Issue 1 — Severity: bug
- File: .github/actions/setup-ci/action.yml:66
- Description: The dev CLI cache key does not cover every compile input. `tools/dev-cli/Directory.Build.props` compiles `tests/common/timewarp-testing/in-proc-test-ports.cs` into `dev` (the port base `dev test` and template-smoke export to child processes). `hashFiles` lists `tools/dev-cli/**`, the root props and pins, `msbuild/**`, the analyzer tree, and the editorconfig, and it does not list that file. A commit that changes only the port file restores a `dev.dll` built from the previous contents. ci (fast) still compiles the new source in its Release `dev build`, into a different output. The process already on `PATH` is the cached binary, so the port base CI exports stays old until some other hashed input changes.
- Suggestion: Add `tests/common/timewarp-testing/in-proc-test-ports.cs` to that `hashFiles` list. It is the only `Compile Include` outside `tools/dev-cli/**`.
- Status: open
