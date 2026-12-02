# Round 1 — general
**Date:** 2026-12-02
**Scope reviewed:** branch vs master: the server catalog, Get/Update/Mark handlers, the
TimeWarp.Identity column and migration, the SPA card and state action, auth.md, tests, version
pins, and the two evidence screenshots.

## Summary

The change adds a server-computed setup checklist to `/Admin/Authentication`, a stored set of
"intended" ids on `SiteSettings` (jsonb, migration, beta.36 pins in the same commit), a
`settings.write` mark command, and a card above the form. The structure meets the spec: one
catalog entry per row, the page does not switch on ids, and stale marks are dropped on every
write and on read. The recorded `## Results` covers build, the targeted runfiles, the three
non-standalone test files, check-version, audit, and template-smoke. Two user-facing defects
remain. The sentence link leaves the page, and two rows say who can get in through Microsoft 365
while Microsoft 365 is not offered (visible in the evidence).

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupChecklistPoint.razor:11
- Description: `<a href="#@Anchor">` sends the administrator to the Home page instead of
  scrolling to the control. The app has `<base href="/">`
  (`source/container-apps/web/projects/web-server/components/App.razor:37`). Blazor's link
  interception resolves the href through an anchor element against `document.baseURI`, so
  `#setup-allow-new-passkey-accounts` becomes `https://host/#setup-allow-new-passkey-accounts`.
  Its same-page check compares pathnames (`/` against `/Admin/Authentication`), fails, and runs
  an internal navigation to `/`. The Design region on `SetupChecklistPoint.razor.cs` says the
  fragment "does not change the route", which is not what happens. The page test
  `Renders_The_Setup_Checklist_When_Items_Are_Present` asserts `href="#setup-…"`, so it locks in
  the broken form.
  Targeted check (one command, read-only): grep of
  `~/.nuget/packages/microsoft.aspnetcore.app.internal.assets/11.0.0/staticwebassets/_framework/blazor.web.js`
  for the href resolver and the same-page test. Reason: confirm .NET 11 still resolves a bare
  fragment against the base URI. It does: `function bt(e){…ot.href=e,ot.href}` and
  `function ft(e,t){…n.pathname===r.pathname…}`, and the navigator calls `ft(location.href,e)`
  before it falls back to internal navigation.
- Suggestion: build the href from the page path, for example `Admin/Authentication#@Anchor`
  (base-relative), or pass the path from the page. Update the page test to assert that href and
  correct the Design region.
- Status: open

### Issue 2 — Severity: bug
- File: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:55
- Description: `microsoft-365-bootstrap-open` ("Anyone in an accepted Microsoft 365 organization
  can create an account.") holds on `EntraAllowBootstrap` alone, and `any-microsoft-365-tenant`
  ("A Microsoft 365 account from any organization can sign in.") holds on the mode alone. When
  Microsoft 365 is not offered, nobody can sign in with it, so both sentences are false. The
  evidence `authentication-page.png` shows this. "Offer Microsoft 365 sign-in" is unchecked and
  the card still says anyone in an accepted organization can create an account. When Microsoft
  365 is configured and not offered, the card would also show "wired up, but nobody can use it"
  beside "anyone in an accepted organization can create an account". Those two sentences
  contradict each other. The spec's condition list for these two rows did not say "offered",
  but the spec also requires each sentence to say what the state means for who can get in.
- Suggestion: add `settings.EntraSignInEnabled &&` to both conditions, so the rows show only
  while the sentence is true (row 3 already gates on it). Update
  `BootstrapShowsOnlyWhileAnyoneInAnAcceptedOrganizationCanCreateAnAccount` and
  `AnyOrganizationShowsOnlyWhileThatModeIsSelected` to cover the offered/not-offered split, and
  say in `## Results` that these two conditions are narrower than the spec text and why.
- Status: open

### Issue 3 — Severity: nit
- File: source/container-apps/web/features/settings/update-site-settings/update-site-settings-handler-application.cs:616
- Description: `IOptions<SignInOptions>? signInOptions = null` falls back to `new SignInOptions()`.
  A handler built without the options treats Microsoft 365 as not listed and drops the
  "configured, not offered" mark without any error. `MarkAuthenticationSetupIntended.Handler`
  takes the same dependency as required.
- Suggestion: make the parameter required and pass options where tests construct the handler.
- Status: open

### Issue 4 — Severity: nit
- File: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor.css:863
- Description: the page's `::deep > .authentication-setup__text` rule repeats `color`,
  `min-width`, and `overflow-wrap` from `SetupChecklistPoint.razor.css`, so the same styling
  lives in two files.
- Suggestion: keep only `flex` (the layout the item row owns) in the page rule and leave the
  rest on the component.
- Status: open

## Observations (not findings)

- `GetSiteSettings` (an `IQuery`) writes when a stored mark's condition is false, which advances
  `Version`. This is documented in the Design region. The case it covers is a condition that goes
  false without a site-settings write (a `SignInOptions:Methods` change or a reseed). Update and
  Mark already drop stale marks. The only side effect is a one-time 409 on an admin form that was
  open across that config change.
- The header shows "Member" beside the avatar for the first (administrator) account. That label
  comes from outside this diff.
