# Round 4 — merged findings
**Date:** 2026-12-04
**Sources:** general (single orchestrator pass, effort 3; detail in `general.md`)
**Scope:** CI fix commits `1c02219c5` and `477f34d37` against `7f2bc871c`, plus the OpenAPI
text the round-1 strip removed from other foundation and library types.

## Counts

Statuses across all rounds (M1–M8):

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 3 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1–M7 — Status: fixed
- Disposition notes: Fixed and verified in rounds 2 and 3 (`review/round-3/merged.md`). The CI
  fix does not touch those sites.

### M8 — Severity: bug — Status: open
- File: `source/libraries/timewarp-identity/` (authenticator-attachment, credential-type,
  registered-with, principal-kind, trust-tier, entra-accepted-tenant,
  entra-tenant-acceptance-mode, passkey-prompt-mode, xai-byok-mode);
  `source/foundation/foundation-contracts/base/list-response.cs`
- Description: The CI fix put `[Description]` back only on PrincipalId and CredentialId, the
  two components a test pins. Nine more TimeWarp.Identity component schemas (and the four
  RegisteredWith property descriptions) had published descriptions in the web OpenAPI document.
  So did `totalCount` and `items` on the GetRoles, ListPrincipals, and ListFeedback responses
  (from `ListResponse<T>`). Evidence: the task-458 `openapi-v1.snapshot.json`. All of that text
  came from `///` this task removed, and none of it has an attribute now, so the document lost it.
  That breaks the Goal's "behavior does not change" and the decision that tool-consumed text
  lives in an attribute. 562-002 cannot recover it, because its move step and its before/after
  comparison start after the text is already gone.
- Suggestion: Move each removed summary into `[System.ComponentModel.Description]` on the type,
  on the RegisteredWith properties, and on `ListResponse<T>.TotalCount` and `Items`. Make sure it
  reaches the document: generalize the transformer copy beyond typed ids, or confirm ASP.NET
  applies `[Description]` itself and say which path applies in Design. Pin at least one enum, one
  record, and one ListResponse property in an OpenAPI test. Record the build and that test in
  `## Results`.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None (single reviewer).

## Evidence

No screenshots were listed for this review.

## Plan alignment

The CI-fix paragraph of `## Goal (implementer restatement)` matches the task: the failing test
needed the typed-id descriptions back, and the id types did not change. No misread. The
restatement's narrower scope (only the two test-pinned ids) is where M8 comes from, but the task
itself does not name the OpenAPI text, so this is a gap the review found, not a misread.

## Targeted commands

None. M8 was checked by reading the task-458 OpenAPI snapshot JSON (`python3 -I` over the
checked-in file) and `git diff 1f04aa6fc HEAD` on each listed file. No build, test, or audit was
run.
