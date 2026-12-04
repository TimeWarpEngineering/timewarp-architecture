# Round 2 — merged findings
**Date:** 2026-12-04
**Sources:** general
**Scope:** fix delta 3563b21ca since round 1. Round 1 IDs are carried forward with updated status.

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 2 | 1 | 0 |
| nit | 1 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agent-chat/complete-agent-chat/complete-agent-chat-contracts.cs:18
- Description: (round 1) Six why/constraint comments were deleted instead of folded into Design.
- Source: general
- Disposition notes: Fixed in 3563b21ca. All six are in Design under real member names
  (`MatchesSignature`, `FitsBudget`, `PrincipalIdOf`, `Handler`, `System.Net`, the postgres usings
  block). More SPA-state folds were added and checked against the code.

### M2 — Severity: suggestion — Status: open
- File: source/container-apps/web/projects/web-server/program.cs:59
- Description: Partly fixed. The round 1 examples are repaired, but folded `Member:` lines still
  carry ids, against the Goal ("without a round or finding id", and no task number):
  `program.cs:59` `Main: R2-1:`; `web-server-authentication.cs:24` `ConfigureServices: /003/006:`;
  `web-server-authentication.cs:39` `AddAuthenticationSchemes: RFC 219 D10:`;
  `web-server-authentication.cs:44` `task-153 client flow`.
- Suggestion: Remove the ids and state the current rule. Details in `general.md` Issue 1.
- Source: general
- Disposition notes: Round 2: still open for the four lines above.

### M3 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/agent-chat/transcribe-agent-audio/transcribe-agent-audio-contracts.cs:44
- Description: (round 1) Type-level `[Description]` was on non-schema types.
- Source: general
- Disposition notes: Fixed in 3563b21ca. The only `[Description]` the branch now adds are on `Entry` and
  `IUserXaiApiKeyStatus`. Text that is not schema moved to Design where it was not already there.

### M4 — Severity: nit — Status: open
- File: source/container-apps/web/platform/abuse/abuse-rate-limiting-tests.cs:21
- Description: Partly fixed. Stray `Word :` spaces, status codes, and list indents are repaired. Strip
  artifacts remain: an orphan ` .` in `abuse-rate-limiting-tests.cs:21`,
  `principal-role-assignment-entity-type-configuration-infrastructure.cs:6`,
  `entra-account-linker-application.cs:8`, and `permission-requirement-authorization-server.cs:9`;
  `get-profile-tests.cs:14` `(/149)`; `identity-progressive-profile-gate-tests.cs:13`
  `Pins locked 104 decision 1 /:`; and the broken wrap in
  `passkey-sign-in-method-gate-application.cs:6-7`.
- Suggestion: Remove the fragments and re-flow. Details in `general.md` Issue 2.
- Source: general
- Disposition notes: Round 2: still open for the items above.

### M5 — Severity: nit — Status: fixed
- File: source/container-apps/web/features/agent-chat/complete-agent-chat/complete-agent-chat-tests.cs:20
- Description: (round 1) Design lines over 120 characters; `FindRepoRoot` wording.
- Source: general
- Disposition notes: Fixed in 3563b21ca. No added `//` line is over 120 characters (max 119).
  `FindRepoRoot` says "current working directory".

### M6 — Severity: suggestion — Status: open
- File: source/container-apps/web/features/browser-logs/forward-browser-logs/forward-browser-logs-contracts.cs:11
- Description: New in the fix delta. `fail-closed outside Development/Testing (404)` became "fail-closed
  outside Development and Testing, where it returns 404". Read plainly, that says the anonymous
  endpoint returns 404 in Development and Testing. That inverts the posture the sentence records.
- Suggestion: "Outside Development and Testing the handler returns 404 (fail-closed), and it is rate
  limited, so the anonymous surface is dev-only."
- Source: general
- Disposition notes:

## Duplicates / conflicts

- `identity-progressive-profile-gate-tests.cs:13` is both a leftover task id and a strip artifact. It
  is filed once, under M4.
- Pre-existing Design text that still names tasks (`Task 328.`, `Task 160:`) is not counted. Round 1
  scoped those out as text this change did not fold. M2 covers only `Member:` lines this task added.

## Not findings (checked)

- The fix-pass gate record covers the delta: `dev build` passed, the touched standalone runfiles
  passed, and `ganda repo audit` reported 0 failed. `template-smoke --matrix` was not re-run. No
  fix-pass edit touches or sits next to a `#if` line, and CI runs the default smoke, so this is not a
  finding.
- The `Q1 (2026-12-04, review)` Open Question matches the `tw-agent-context-regions` format.
- The Goal restatement now matches the parent handling list. The round 1 misread is already recorded
  under Learnings, and this round found no new misread.
- No gate and no targeted command was run by this review.

## Evidence

Each screenshot was opened and judged as a product page. This change is comments only, so the pages
should match round 1, and they do.

- `evidence/home-page.png` — route `/`. The title "TimeWarp.Architecture" matches the welcome card,
  breadcrumb, "Built with" list, and Account card. The header has search (Ctrl-K), Ask Akili, the theme
  toggle, and the avatar. The nav (Home, External) and the footer (Site map, 2.0.0.0) are in place. The
  copy reads correctly.
- `evidence/login-page.png` — route `/Login`. A centered brand logo over a "Sign in" card with "Sign in
  with a passkey" and "Don't have an account? Create account". The title matches the content.
- `evidence/logout-page.png` — route `/Logout`. A "Signed out" card reading "You have been signed out."
  The title matches the content.
- `evidence/settings-page.png` — route `/Settings`, anonymous. This is the Sign in card, the expected
  redirect, and the Results and `evidence/readme.md` disclose it.
- `evidence/passkeys-page.png` — route `/Passkeys`, anonymous. The same disclosed Sign in redirect.
- `evidence/ai-page.png` — route `/Admin/AI`, anonymous. The same disclosed Sign in redirect.

No page defect was found. Three of the captures show only the sign-in redirect. For a comment-only
change that is acceptable, as in round 1.
