# Round 4 — merged findings
**Date:** 2026-12-02
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 4 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupChecklistPoint.razor:13
- Description: a bare `#anchor` resolved against `<base href="/">` and sent the administrator Home.
- Disposition notes: fixed in d165e2b66 and verified in round 2. Not changed since then.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:58
- Description: the bootstrap and any-organization rows showed while Microsoft 365 was not offered.
- Disposition notes: fixed in d165e2b66 and verified in round 2. Not changed since then.

### M3 — Severity: nit — Status: fixed
- File: source/container-apps/web/features/settings/update-site-settings/update-site-settings-handler-application.cs:39
- Description: `SignInOptions` was optional, with a silent default.
- Disposition notes: fixed in d165e2b66 and verified in round 2. Not changed since then.

### M4 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor.css:121
- Description: the page's `::deep` rule repeated component styles.
- Disposition notes: fixed in d165e2b66 and verified in round 2. Not changed since then.

### N1 — Severity: nit — Status: fixed
- File: kanban/in-progress/554-setup-checklist-for-the-administrator-on-the-admin-authentication-page/task.md
- Description: earlier gate results were dropped from `## Results`.
- Disposition notes: restored in the kitchen in round 2. The round-3 fix pass added its own gate lines and kept every earlier one.

### N2 — Severity: nit — Status: fixed
- File: source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-contracts.cs:7
- Description: the contract's Design region said the handler ignores an id that is not on the checklist, but the handler returns 400 `NotOnChecklist`.
- Disposition notes: fixed in 256c3bbfc. The Design region now says an unknown id, or one whose condition is false, gets 400 (`NotOnChecklist`) and leaves the row unchanged. That matches the handler (`mark-authentication-setup-intended-handler-application.cs:48-51`), the problems Design region (`site-settings-problems-application.cs:11-12`), and the runfile (`mark-authentication-setup-intended-tests.cs:175`).

## Delta since round 3

- `256c3bbfc` changes one comment (the N2 fix) and the kitchen. No code, test, or page file changed. Recorded: `./bin/dev build` passed (0 warnings), the mark-intended runfile passed (11 tests), and `ganda repo audit` passed (44 checks). No new finding.
- Observation, not a finding: the commit subject reads like a behavior change ("reject an unknown checklist id instead of ignoring it"), but the commit only corrects a comment. The body says that. Changing the subject would need a history rewrite, which is not worth it here.

## Duplicates / conflicts

- None. Single reviewer.

## Gates

No build, test, or audit was run by the reviewer, and no targeted command was run. The findings come from reading the delta, the handler and test call sites, and the recorded `## Results`.

## Evidence

Viewed as product pages:

- `evidence/authentication-page.png`: the page title "Authentication" matches the content, and the breadcrumb is Home / Authentication, with Admin › Authentication selected in the nav. The "Setup checklist" card is the first block under the breadcrumb, above the app-registration line and the "Microsoft 365 sign-in policy" form, so it is part of the existing page and not a separate page or a wizard. Its one row, "Anyone can create an account with a passkey.", is a plain sentence about who can get in, with no setting names. It is a link, and "This is intended" sits on the right. "Offer Microsoft 365 sign-in" is unchecked and "Allow first-time Microsoft 365 bootstrap" is checked, and no bootstrap or any-organization row is shown, so the copy is true for the M2 gate. The controls are greyed and a spinner shows in the footer because the capture was taken while the page was busy. That is capture timing, not a defect. No page file changed in this delta, so the capture is still current.
- `evidence/setup-checklist-point.png`: close-up of the card. The title "Setup checklist", the linked sentence, and an enabled "This is intended" button line up, one sentence per row.

## Goal restatement check

`## Goal (implementer restatement)` has not changed and still matches the task's Description and Requirements (card above the form, five server-computed rows, mark by stable id dropped when the condition goes away, card omitted when empty, `settings.read` / `settings.write`, `auth.md`, Identity column with migration and pins). No misread.
