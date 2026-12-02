# Round 3 — merged findings
**Date:** 2026-12-02
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 3 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupChecklistPoint.razor:13
- Description: a bare `#anchor` resolved against `<base href="/">` and sent the administrator Home.
- Disposition notes: fixed in d165e2b66 and verified in round 2. Not changed since then.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:58
- Description: the bootstrap and any-organization rows showed while Microsoft 365 was not offered.
- Disposition notes: fixed in d165e2b66 and verified in round 2. Not changed since then. The recaptured page still shows bootstrap checked, the offer unchecked, and only the passkey row.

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
- Disposition notes: restored in the kitchen in round 2. The CI-fix pass added its own gate lines and kept the earlier ones.

### N2 — Severity: nit — Status: open
- File: source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-contracts.cs:7
- Description: the contract's Design region says the handler "ignores an id that is not on the checklist right now". The handler actually returns `SiteSettingsProblems.NotOnChecklist()`, which is 400 (`mark-authentication-setup-intended-handler-application.cs:50`, `site-settings-problems-application.cs:36`). The runfile test asserts 400 (`mark-authentication-setup-intended-tests.cs:175`). The handler and problems Design regions already say 400, so the contract is the only place with the wrong claim. Design regions are the live record in this repo, and this one tells an agent or API caller that an unknown id gets a no-op success.
- Suggestion: say that an unknown id, or one whose condition is false, gets 400 (`NotOnChecklist`) and leaves the row unchanged. Comment-only change.
- Source: general
- Disposition notes:

## Delta since round 2

- `76ec0d559` adds `SiteSettings.MarkAuthenticationSetupIntended` to `ExpectedNames` in `tests/container-apps/web/web-spa-integration-tests/features/application/action-catalog-tests.cs`. This fixes PR #739 `ci (integration)` run 46856596900 (`Enumerate_Expected_Names`). The roster is meant to be edited by hand when a `[CatalogAction]` is added. The action carries `Visibility = Agent` and `SettingsWrite`, and the commit and `## Results` give the reason, so this is not a weakened check. Recorded: `./bin/dev build` passed, the action-catalog test passed (10 tests), and `ganda repo audit` passed (44 checks). No finding.

## Duplicates / conflicts

- None. Single reviewer.

## Gates

No build, test, or audit was run by the reviewer, and no targeted command was run. The findings come from reading the diff and the recorded `## Results`.

## Evidence

Viewed as product pages:

- `evidence/authentication-page.png`: the page title "Authentication" matches the content, and the breadcrumb is Home / Authentication. The "Setup checklist" card sits above the app-registration line and the "Microsoft 365 sign-in policy" form. It is part of the existing page, not a separate page or a wizard. One row is shown: "Anyone can create an account with a passkey.", one plain sentence with no setting names, shown as a link, with "This is intended" on the right. "Offer Microsoft 365 sign-in" is unchecked and "Allow first-time Microsoft 365 bootstrap" is checked, and no bootstrap sentence appears, so the copy is true. No "Configuration drift" banner shows, so `SignInOptions:Methods` does not list Microsoft365 in this capture, and the "wired up, but nobody can use it" row is correctly absent. The controls are greyed and a spinner shows in the footer because the capture was taken while the page was busy. That is capture timing, not a defect.
- `evidence/setup-checklist-point.png`: close-up of the card. The section title, the linked sentence, and an enabled "This is intended" button line up, one sentence per row.

## Goal restatement check

`## Goal (implementer restatement)` has not changed since round 2 and still matches the task. The narrower Microsoft 365 conditions (M2) are a deliberate change recorded in `## Results`. No misread.
