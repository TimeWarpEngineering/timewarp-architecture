# Round 1 — merged findings
**Date:** 2026-12-02
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupChecklistPoint.razor:11
- Description: the checklist sentence link `href="#@Anchor"` sends the administrator to the Home
  page. `<base href="/">` (App.razor:37) makes Blazor resolve it to `/#anchor`. The same-page
  check in `blazor.web.js` 11.0.0 compares pathnames, fails, and runs an internal navigation to
  `/`. The Design region's "does not change the route" claim is false, and the page test asserts
  the broken href.
  Targeted check: one read-only grep of the .NET 11 `blazor.web.js` for the href resolver
  (`bt`) and the same-page test (`ft`), to confirm the base-URI resolution.
- Suggestion: use a base-relative href that includes the page path
  (`Admin/Authentication#@Anchor`, or a path passed from the page). Update the page test and the
  Design region.
- Source: general
- Disposition notes:

### M2 — Severity: bug — Status: open
- File: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:55
- Description: the rows `microsoft-365-bootstrap-open` and `any-microsoft-365-tenant` show while
  Microsoft 365 is not offered, and then their sentences are false. The evidence shows "Anyone in
  an accepted Microsoft 365 organization can create an account." with "Offer Microsoft 365
  sign-in" unchecked. When Microsoft 365 is configured and not offered, the bootstrap row also
  contradicts "wired up, but nobody can use it".
- Suggestion: gate both conditions on `settings.EntraSignInEnabled` (row 3 already does). Cover
  offered and not offered in the handler runfile, and record in `## Results` that these
  conditions are narrower than the spec's list and why.
- Source: general
- Disposition notes:

### M3 — Severity: nit — Status: open
- File: source/container-apps/web/features/settings/update-site-settings/update-site-settings-handler-application.cs:616
- Description: the optional `IOptions<SignInOptions>?` with a `new SignInOptions()` fallback
  drops the configured-not-offered mark without any error when the options are missing. The Mark
  handler takes the same dependency as required.
- Suggestion: make it required, and pass options in the tests.
- Source: general
- Disposition notes:

### M4 — Severity: nit — Status: open
- File: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor.css:863
- Description: the page's `::deep` rule repeats `color`, `min-width`, and `overflow-wrap`
  from `SetupChecklistPoint.razor.css`.
- Suggestion: keep only the flex sizing in the page rule.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

Viewed as product pages:

- `evidence/authentication-page.png`: the page title "Authentication" matches the content. The
  "Setup checklist" card sits above the app-registration line and the Microsoft 365 form. That
  meets "a card above the existing settings form" and is not a separate page or a wizard. Each
  row is one plain sentence with no setting names, and "This is intended" sits on the right.
  The copy is wrong in one place: "Anyone in an accepted Microsoft 365 organization can create
  an account." shows while "Offer Microsoft 365 sign-in" is unchecked (M2). The sentences are
  styled as links, but the link target leaves the page (M1; not visible in a still capture).
- `evidence/setup-checklist-point.png`: close-up of the card. The section title, two rows, and
  the buttons line up, and the copy is one sentence per row. The same M2 row appears.
- `evidence/admin-authentication.png` is listed in the evidence readme but was not in the
  required list. Not opened.

## Goal restatement check

The `## Goal (implementer restatement)` matches the task: same five rows, same exit paths,
the card is omitted when empty, the read rides `settings.read`, the mark needs `settings.write`,
and the identity package change carries the migration and the pins. No misread.
