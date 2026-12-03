# Round 1 — merged findings
**Date:** 2026-12-04
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: tests/common/timewarp-testing/global-suppressions.cs:5 (plus the list in general.md Issue 1)
- Description: Purpose and why/guard comments were deleted instead of moved to Purpose or Design,
  against the parent 562 handling list. Verified examples: the `#if(api)` / IDE0076 reason in
  `global-suppressions.cs`; `AppHostBoot` and `CoLocatedSourceTests_Should_NotBootAnAppHost` in
  `test-parallelism-tests.cs`; the en-us@posix reason for `Locale = "en-US"` in
  `drawer-playwright-tests.cs`; the CI fail-closed reason in `profile-postgres-persistence-tests.cs`;
  the RCS1190 guard in `template-conditional-token-analyzer-tests.cs`; the pwsh escaping rule in
  `deploy-operate-container-apps-given-tests.cs`. File-level descriptions were deleted, leaving no
  region, in `profile-postgres-persistence-tests.cs`, `ef-principal-store-contract-tests.cs`,
  `ef-role-store-tests.cs`, `ef-principal-role-store-tests.cs`, `identity-model-mapping-tests.cs`,
  `role-model-mapping-tests.cs`, `role-tests.cs`, and `state-access-source-generator-tests.cs`.
  The moved entry in `agent-key-proof-tests.cs` lost its middle line and now states a different
  claim.
- Suggestion: Re-walk the deleted comments with the handling list. Purpose for "what the file is
  for", Design (naming the member) for why/constraint/guard. Repair the agent-key-proof entry.
  The heuristic flagged 40 files, so check the whole diff and not only the examples.
- Source: general
- Disposition notes:

### M2 — Severity: suggestion — Status: open
- File: tests/analyzers/timewarp-architecture-sourcegenerator-tests/contracts-generator-core-tests.cs:3
- Description: Stripping task references left broken sentences in region text:
  `contracts-generator-core-tests.cs` (missing comma, trailing ". :"), `sign-in-state-tests.cs:12`
  (". :"), `notification-copy-test-doubles.cs:7` ("(,"), `analytics-spa-test-application.cs:12`
  ("// )"), `standalone-yarp-ingress-smoke-tests.cs:16` ("— )."), and the
  `mock-authentication-registration-analyzer-tests.cs` fixture Purpose still carries "R2-2".
- Suggestion: Rewrite each sentence so it reads without the removed reference.
- Source: general
- Disposition notes:

### M3 — Severity: suggestion — Status: open
- File: tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs:18
- Description: Task numbers split across a line break survive in region text, and TWA0054 does not
  catch them: `ingress-smoke-tests.cs:18-19`, `settings-page-microsoft-365-tests.cs:8-9`,
  `open-api-delete-request-body-tests.cs:6-7`, `open-api-document-servers-tests.cs:9-10`,
  `feedback-attachment-blob-mode-tests.cs:7-8`, plus "the 087 lesson" in
  `template-flag-constants-analyzer-tests.cs:7`.
- Suggestion: Reword these six. Report the analyzer's one-line gap to the operator for
  timewarp-source-generators; do not open cross-repo work from this task.
- Source: general
- Disposition notes:

### M4 — Severity: nit — Status: open
- File: tests/common/timewarp-testing/session-host-fixture.cs:16
- Description: Text inside allowed regions was reformatted: the Design example lost its indentation,
  and empty `//` separators were removed (`session-host-fixture.cs`, `web-application-host.cs`).
- Suggestion: Restore the example's indentation.
- Source: general
- Disposition notes:

### M5 — Severity: nit — Status: open
- File: kanban/in-progress/562-005-turn-the-comment-rule-on-for-tests/task.md (Checklist)
- Description: The checklist says the affected test projects pass, but the record shows three
  runfiles and defers the rest to CI.
- Suggestion: Reword the item to match the record.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. A single reviewer.

## Evidence

- `evidence/page-registry-tests.png` (viewed). The signed-out home page, title "TimeWarp.Architecture",
  breadcrumb "Home", primary nav with Home selected, and the command palette open over the page,
  listing Home (`/`), Sign in (`/Login`), and Site map (`/SiteMap`), each tagged "Page". The title
  matches the content. The palette sits centered over the welcome card, and the sign-in card is
  still visible below it. The destinations match what an anonymous visitor can open, so the
  screenshot shows what the checklist item asks for. The screenshot carries no change from this
  diff, because the diff touches only `tests/` and `.editorconfig`. Copy note (not from this diff,
  not a finding here): the Sign in entry's subtitle reads "Log in: go to /Login", which mixes
  "Log in" with the "Sign in" used by the entry title and the page button.
