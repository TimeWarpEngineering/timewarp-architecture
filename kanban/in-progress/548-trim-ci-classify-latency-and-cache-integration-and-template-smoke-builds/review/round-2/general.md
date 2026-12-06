# Round 2 — general
**Date:** 2026-12-06
**Scope reviewed:** Delta since round 1. Product change is commit `30f9e8bf3` (`.github/actions/setup-ci/action.yml`). Kitchen land `eb5c0147c` records the fix pass. Compared with `## Goal (implementer restatement)` and the original requirements.

## Summary

Round 1 M1 asked for `tests/common/timewarp-testing/in-proc-test-ports.cs` on the dev CLI cache key. That path is now an argument of the restore `hashFiles` call. The save step still stores `steps.dev-cli-cache.outputs.cache-primary-key`, so restore and save stay one key. The file is on disk, and `tools/dev-cli/Directory.Build.props` still compiles it from outside `tools/dev-cli/**` with that same relative path. Generated apps are not a second copy of the key: `.github/app-workflows/workflow.yml` calls the shared action, and template smoke requires the generated `action.yml` to match this repo byte for byte. The goal restatement matches the original task. The fix pass recorded `./bin/dev build` (pass) and `./bin/dev test` of `app-ci-workflow-shape-tests.cs` (3 passed, 0 failed), which reads setup-ci. No new defect on this delta.

## Issues

None.
