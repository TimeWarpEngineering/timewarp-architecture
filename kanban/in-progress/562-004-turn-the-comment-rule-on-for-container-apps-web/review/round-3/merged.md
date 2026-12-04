# Round 3 — merged findings
**Date:** 2026-12-04
**Sources:** general
**Scope:** fix delta f3291fa6f since round 2. Prior IDs are carried forward with updated status.

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 2 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/agent-chat/complete-agent-chat/complete-agent-chat-contracts.cs:18
- Description: (round 1) Six why/constraint comments were deleted instead of folded into Design.
- Source: general
- Disposition notes: Fixed in 3563b21ca; verified in round 2.

### M2 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-server/program.cs:59
- Description: (round 1, partly fixed in round 2) Folded `Member:` lines carried round, finding, RFC,
  and task ids.
- Source: general
- Disposition notes: Fixed in f3291fa6f. `program.cs:59` and `web-server-authentication.cs:24,39,44`
  state the rule without ids. A branch-wide scan of added comment lines finds no remaining id of those
  forms.

### M3 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/agent-chat/transcribe-agent-audio/transcribe-agent-audio-contracts.cs:44
- Description: (round 1) Type-level `[Description]` was on non-schema types.
- Source: general
- Disposition notes: Fixed in 3563b21ca; verified in round 2.

### M4 — Severity: nit — Status: fixed
- File: source/container-apps/web/platform/abuse/abuse-rate-limiting-tests.cs:21
- Description: (round 1, partly fixed in round 2) Strip artifacts: orphan ` .`, `(/149)`, the
  `104 decision 1 /:` lead-in, and a broken wrap.
- Source: general
- Disposition notes: Fixed in f3291fa6f. All seven named spots read as sentences; the branch-wide scan
  finds no orphan ` .` in an added line.

### M5 — Severity: nit — Status: fixed
- File: source/container-apps/web/features/agent-chat/complete-agent-chat/complete-agent-chat-tests.cs:20
- Description: (round 1) Design lines over 120 characters; `FindRepoRoot` wording.
- Source: general
- Disposition notes: Fixed in 3563b21ca; verified in round 2 and again here (no added comment line over 120).

### M6 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/browser-logs/forward-browser-logs/forward-browser-logs-contracts.cs:11
- Description: (round 2) The Design sentence read as if the anonymous endpoint returned 404 in
  Development and Testing.
- Source: general
- Disposition notes: Fixed in f3291fa6f. The sentence now says the handler returns 404 outside
  Development and Testing, which matches `Handler.Handle` in
  `forward-browser-logs-handler-application.cs:37-43`.

## Duplicates / conflicts

- None this round.

## Not findings (checked)

- `permission-requirement-authorization-server.cs:9-10` (wrap after "stays") and its `Task 182-002:`
  lead are unchanged from master. Out of scope.
- `Task 328.` stays out of scope as pre-existing Design text (round 2).
- The round 2 fix-pass gate record (`dev build`, three touched standalone runfiles, `ganda repo audit`
  0 failed) covers this comment-only delta.
- The Goal restatement matches the task and the parent handling list; no new misread.
- No gate and no targeted command was run by this review.

## Evidence

Each screenshot was opened and judged as a product page. This delta is Design comment text only, so
the pages should match rounds 1 and 2, and they do.

- `evidence/home-page.png` — route `/`. The title "TimeWarp.Architecture" matches the welcome card,
  breadcrumb, "Built with" list, and Account card. The header has search (Ctrl-K), Ask Akili, the theme
  toggle, and the avatar; the nav (Home, External) and the footer (Site map, 2.0.0.0) are in place. The
  copy reads correctly.
- `evidence/login-page.png` — route `/Login`. A centered brand logo over a "Sign in" card with "Sign in
  with a passkey" and "Don't have an account? Create account". The title matches the content.
- `evidence/logout-page.png` — route `/Logout`. A "Signed out" card reading "You have been signed out."
  The title matches the content.
- `evidence/settings-page.png` — route `/Settings`, anonymous. The Sign in card, the expected redirect,
  disclosed in Results and `evidence/readme.md`.
- `evidence/passkeys-page.png` — route `/Passkeys`, anonymous. The same disclosed Sign in redirect.
- `evidence/ai-page.png` — route `/Admin/AI`, anonymous. The same disclosed Sign in redirect.

No page defect was found. Three captures show only the sign-in redirect, which is acceptable for a
comment-only change, as in rounds 1 and 2.
