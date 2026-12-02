# Site setting to allow or refuse new passkey accounts

## Description

The login page lets anyone create a new account with a passkey. A public app wants that. A
staff-only app does not: once the first administrator exists, a stranger who finds the URL can
still create an account as an ordinary member.

Microsoft 365 has a switch for this (`EntraAllowBootstrap`). Passkeys have none. Add one: a site
setting the administrator turns off on `/Admin/Authentication` when registration should close.

It closes only the creation of a **new** account by passkey. Signing in with an existing passkey,
and adding a passkey to an account that is already signed in, are not affected.

## Requirements

- New site setting `AllowNewPasskeyAccounts` on the `SiteSettings` singleton
  (`source/libraries/timewarp-identity/settings/site-settings.cs`). Default **true**, so a fresh
  deployment still lets the first person create a passkey and become administrator.
- No configuration key and no seeding for it. The database default is the only starting value and
  the admin page is the only place it changes. Do not add it to `dev entra reseed`.
- A postgres migration adds the column with default true for existing rows.
- `/Admin/Authentication` shows it as a checkbox labelled "Allow new passkey accounts", in its own
  section, not inside the Microsoft 365 section. It rides the existing site-settings read and
  update contracts (`features/settings/`) and the same `settings.write` permission.
- The server refuses new-account passkey registration when the setting is off:
  - `StartPasskeyRegistration` with `ForCurrentAccount = false` returns 403 with a named problem
    (for example "Registration closed").
  - `CompletePasskeyRegistration` refuses too, so a ceremony started before the switch was turned
    off cannot finish.
  - `ForCurrentAccount = true` (Settings "Create a passkey" and `AddPasskey`) is unchanged.
  - Passkey sign-in (`start`/`complete-passkey-authentication`) is unchanged.
  - The add-existing-passkey merge path is unchanged.
- The Microsoft 365 choose page is governed by `EntraAllowBootstrap`, not by this setting. "Create
  a new account" there creates no passkey. Leave it alone.
- The login page hides the create-account-by-passkey path when the setting is off.
  `GET api/identity/sign-in-methods` is the anonymous read the login page already makes; add the
  flag to its response. The page must not show a button that will 403.
- The existing gate for `Passkey` not being listed in `SignInOptions:Methods`
  (`passkey-sign-in-method-gate-application.cs`) keeps its behaviour. When both apply, either one
  refuses.
- The setting cannot lock the site out: turning it off needs a signed-in administrator, who by
  definition already has an account. No extra lockout guard is needed. Say so in the Design region.
- `web-spa/wwwroot/auth.md` describes the setting next to the Microsoft 365 bootstrap section.
- `site-settings.cs` is in the `TimeWarp.Identity` package, so this changes a platform package:
  bump `<Version>` and the platform package pins in the same commit (`dev check-version`).

## Tests

Jaribu and Shouldly, integration over the real handlers and store (no mocks of first-party code):

- Setting on: new-account passkey registration starts and completes.
- Setting off: start returns 403; complete returns 403 for a ceremony started while it was on.
- Setting off: `ForCurrentAccount = true` still starts for a signed-in caller.
- Setting off: passkey sign-in with an existing passkey still works.
- `GetSignInMethods` reports the flag in both states.
- Update site settings round-trips the new field; the contract serialization test covers it.

## Checklist

- [ ] `AllowNewPasskeyAccounts` on `SiteSettings`, EF mapping, migration
- [ ] Site-settings read and update contracts, handlers, SPA state
- [ ] Checkbox on `/Admin/Authentication`
- [ ] Server refusal in start and complete registration
- [ ] `GetSignInMethods` flag and login page hides the path
- [ ] Tests above
- [ ] `auth.md`
- [ ] Version and platform pins bumped; `dev build`, `dev template-smoke`, `ganda repo audit`

## Notes

- Source: Steven 2026-12-02, while preparing crunchit task 008 (staff-only portal). First account by
  passkey becomes administrator and then configures the site; closing registration is one of those
  steps.
- Kept deliberately small. A first-run setup checklist for the administrator, and whether
  configuration should stop seeding sign-in policy into site settings, are separate questions that
  are still open. Do not start either here.
- Do not open tasks or pull requests in other repositories from this task. If something upstream
  blocks it, stop and report.

## Session

- Created: e88c2717-b6a6-4937-98b3-0bb332150619 (2026-12-02)
