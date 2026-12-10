# Round 2 — merged findings
**Date:** 2026-12-10
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: .template.config/template.json:67
- Description: Round 1: the round-trip test exclude sat in the `(!postgres)` list, so the default generated app (postgres defaults to true) still compiled `agent-identity-client-round-trip-tests.cs` against pinned TimeWarp.Identity 2.0.0-beta.37, which has no `AgentIdentityClient`. Round 2 re-read the post-fix file. The path is in the unconditional `(true)` exclude list beside `tests/libraries/timewarp-identity-tests/**`, and it is absent from the `(!postgres)` list. The test file remains at `tests/container-apps/web/web-server-integration-tests/features/identity/agent-identity-client-round-trip-tests.cs`, and that project remains in `timewarp-architecture.slnx`.
- Suggestion: (carried) Move the exclude to the unconditional `(true)` list. Done in commit `96982e390`.
- Source: general
- Disposition notes: fixed. Verified on the round 2 delta by reading `.template.config/template.json`. The recorded `./bin/dev template-smoke` says the generated SmokeDefault and Contoso.Shop apps have no copy of the test. This round did not re-run the gate.

## Duplicates / conflicts

- One reviewer. Nothing to collapse. No new findings on the fix delta.

## Evidence

The review prompt listed no screenshots under `evidence/`. The task kitchen has no `evidence/` directory. No page screenshots were viewed. The fix delta does not change a product page.
