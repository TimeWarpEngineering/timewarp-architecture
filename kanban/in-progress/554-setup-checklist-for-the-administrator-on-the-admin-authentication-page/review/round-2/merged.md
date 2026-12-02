# Round 2 — merged findings
**Date:** 2026-12-02
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 3 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupChecklistPoint.razor:13
- Description: a bare `#anchor` resolved against `<base href="/">` and sent the administrator Home.
- Disposition notes: the href is now `PagePath.TrimStart('/') + "#" + Anchor`, and `PagePath` comes from the generated `GetPageUrl()`. The page test asserts `Admin/Authentication#setup-allow-new-passkey-accounts`. The Design region gives the reason. Verified on the d165e2b66 diff.

### M2 — Severity: bug — Status: fixed
- File: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:58
- Description: the bootstrap and any-organization rows showed while Microsoft 365 was not offered.
- Disposition notes: both conditions now require `EntraSignInEnabled`. The runfile tests cover offered and not offered for both rows. `## Results` records that this is narrower than the task list and why. The recaptured page shows bootstrap checked, the offer unchecked, and only the passkey row.

### M3 — Severity: nit — Status: fixed
- File: source/container-apps/web/features/settings/update-site-settings/update-site-settings-handler-application.cs:39
- Description: `SignInOptions` was optional, with a silent default.
- Disposition notes: it is now required, with `ThrowIfNull`. All `UpdateSiteSettings.Handler` constructions in the tests pass options.

### M4 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor.css:121
- Description: the page's `::deep` rule repeated component styles.
- Disposition notes: the rule keeps only the flex sizing.

### N1 — Severity: nit — Status: fixed
- File: kanban/in-progress/554-setup-checklist-for-the-administrator-on-the-admin-authentication-page/task.md:110
- Description: the fix pass's rewrite of `### How to validate` dropped earlier gate results that still cover untouched parts of the change: get-site-settings tests, the checklist endpoint tests, the identity mapping tests, `dev check-version` (Identity `2.0.0-beta.36`), and `dev template-smoke`.
- Suggestion: keep those lines, labelled with the commit they ran on.
- Source: general
- Disposition notes: the reviewer fixed this in the kitchen only. The lines were copied verbatim from `task.md` at fd713aedc, under a label that names that commit. No product file changed, and no gate was run.

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

Viewed as product pages:

- `evidence/authentication-page.png`: the title "Authentication" matches the content, and the breadcrumb is Home / Authentication. The "Setup checklist" card sits above the app-registration line and the "Microsoft 365 sign-in policy" form, as a card on the existing page. It is not a separate page and not a wizard. The only row is "Anyone can create an account with a passkey.", one plain sentence with no setting names, shown as a link, with "This is intended" on the right. "Offer Microsoft 365 sign-in" is unchecked and "Allow first-time Microsoft 365 bootstrap" is checked, and the bootstrap sentence no longer appears, so the copy is now true (M2 fixed). The capture was taken while the page was busy: every control is greyed and a spinner shows in the footer. That is about capture timing, not a defect.
- `evidence/setup-checklist-point.png`: close-up of the card. The section title, the linked sentence, and an enabled "This is intended" button line up, and there is one sentence per row.
- `evidence/admin-authentication.png` was not in the required list and was not opened.

## Goal restatement check

The rewritten `## Goal (implementer restatement)` still matches the task: same five rows, a card on the existing page that is not a wizard, the exit paths, the card omitted when empty, `settings.read` and `settings.write`, and the Identity migration and pins. The narrower M2 conditions are recorded in `## Results` as a deliberate deviation, with the reason. No misread.
