# Round 1 — merged findings
**Date:** 2026-12-02
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: source/container-apps/web/features/settings/site-settings-entity-type-configuration-infrastructure.cs:61
- Description: `AllowNewPasskeyAccounts` is mapped with `.HasDefaultValue(true)` and no sentinel. EF Core treats the CLR default `false` as "not set" on INSERT, so the database default `true` wins. `SiteSettings.Create(allowNewPasskeyAccounts: false)` (public API on `TimeWarp.Identity`) saved through `EfSiteSettingsStore.AddAsync` is therefore stored as open: the switch fails open without any error. EF Core also logs `BoolWithDefaultWarning` for this mapping in every generated app's startup log. No production path inserts `false` today. Update is correct because `UpdateAsync` marks the entity `Modified`.
- Suggestion: `.HasDefaultValue(true).HasSentinel(true)`, so an explicit `false` is written and existing rows still get the migration default. Regenerate the snapshot if that adds an annotation. Record the reason in the Design region. Optionally add an EF-backed test where a row added with `false` reads back `false`.
- Source: general
- Disposition notes:

### M2 — Severity: nit — Status: open
- File: source/container-apps/web/projects/web-spa/features/identity/components/SignInChoices.razor:6
- Description: Stray run of spaces in the Design comment ("declaration order.   Passkey").
- Suggestion: Use a single space.
- Source: general
- Disposition notes:

### M3 — Severity: nit — Status: open
- File: kanban/in-progress/553-site-setting-to-allow-or-refuse-new-passkey-accounts/evidence/readme.md:4
- Description: `evidence/login.png` is byte-identical to `evidence/login-page.png`. `evidence/admin-authentication.png` repeats `authentication-page.png`, and its readme line says "principal Member". `## Results` lists the evidence twice. No shot shows the closed `/Login` state, although the render test covers it.
- Suggestion: Remove the duplicate shots, their readme lines, and the trailing duplicate list in `## Results`. Optionally capture `/Login` with the switch off.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

Each screenshot was opened and judged as a product page.

- `evidence/authentication-page.png` (`/Admin/Authentication`, administrator): the shot is scrolled past the page heading. Admin → Authentication is highlighted in the navigation, and the content is the Microsoft 365 tenant policy followed by the Passkey prompt, so the page matches its navigation title. The new "Passkey accounts" section is placed after the Microsoft 365 policy, divided from it by a rule, with its own heading and description and the checked "Allow new passkey accounts" checkbox. Save and Cancel sit below it as the shared form actions. The copy is plain and accurate ("Visitors can create an account with a passkey only while this is on. Signing in with an existing passkey, and adding a passkey to an account that is already signed in, stay available."). It meets the "own section, not inside Microsoft 365" requirement. The header chip reads "Member" for an administrator. That chip comes from earlier work and is not part of this change.
- `evidence/sign-in-choices.png` (`/Login`, anonymous): a crop of the sign-in choices: the primary "Sign in with a passkey" button, then "Don't have an account? Create account". This is the default open state and is correct.
- `evidence/login-page.png` (`/Login`, anonymous): the full login card titled "Sign in" under the brand logo, with the same two actions. The title matches the content and the placement is centred and uncluttered. It shows the open state only; the closed state is covered by the render test, not by a shot (M3).

## Verification notes

- No gate was re-run, and no targeted command was needed. M1 rests on documented EF Core behaviour for a bool with a store default (the CLR default is the sentinel), and on reading `EfSiteSettingsStore.AddAsync`/`UpdateAsync`.
- Server ordering checked: `PasskeySignInMethodGateBehavior` runs before the handler, and the integration test `Unlisted_Passkey_Should_Still_Refuse_When_Registration_Is_Closed` asserts sign-in-method-disabled.
- The other SPA entry points do not reach the new-account path. Settings "Create a passkey" and `AddPasskey` send `ForCurrentAccount = true`. "Create a new account" on the Microsoft 365 choose page creates no passkey. `passkey-ceremony-client.cs:85` is the login new-account path and is gated by the hidden button and the server 403.
