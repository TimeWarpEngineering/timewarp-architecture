# Round 2 — general
**Date:** 2026-12-10
**Scope reviewed:** delta since round 1. Product change is commit `96982e390`: `.template.config/template.json` moves the round-trip test exclude from the `(!postgres)` list to the unconditional `(true)` list. The kitchen record of that fix is in the same commit.

## Summary

M1 is fixed. `tests/container-apps/web/web-server-integration-tests/features/identity/agent-identity-client-round-trip-tests.cs` is now in the `(true)` exclude list at `.template.config/template.json` line 67, beside `tests/libraries/timewarp-identity-tests/**`, and it is gone from the `(!postgres)` list. Postgres still defaults to true, so the old placement left the file in the default generated app. The new placement excludes it for every symbol combination. The test file is still in the repo, and `web-server-integration-tests` is still in `timewarp-architecture.slnx`, so this repository still builds the round trip. The test Design region still says the file is template-excluded, which remains true.

The fix-pass record covers the change: `./bin/dev build` passed with 0 warnings, and `./bin/dev template-smoke` (default variant) succeeded, with no copy of the test in the generated SmokeDefault and Contoso.Shop apps. This review did not re-run those gates. No new defect on this delta.

The implementer restatement still matches the original goal, the acceptance criteria, and the custody decision the task left open. No misread, so `## Learnings` has no entry.

## Issues

No new issues. M1 stays fixed; see `merged.md`.
