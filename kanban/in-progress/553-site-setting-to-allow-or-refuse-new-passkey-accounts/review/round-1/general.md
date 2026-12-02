# Round 1 — general
**Date:** 2026-12-02
**Scope reviewed:** `git diff master...HEAD` (all 46 files), plus the surrounding call sites: `EfSiteSettingsStore`, `SignInChoices.razor`, `passkey-ceremony-client.cs`, `credentials-state.add-passkey.cs`, `SettingsPage.razor`, `ChooseMicrosoft365Page.razor`; the evidence screenshots; task.md `## Results` and `### How to validate`.

## Summary

The change adds `AllowNewPasskeyAccounts` to the `SiteSettings` singleton (default true, migration with database default true). It is carried on the site-settings read and update contracts and shown as its own "Passkey accounts" section on `/Admin/Authentication`. `PasskeyRegistrationPolicy` refuses new-account start (`ForCurrentAccount` false) and every complete with 403 "Registration closed", before any challenge is issued or consumed. `GET sign-in-methods` reports the flag and the login card hides Create account. The server logic, the ordering against the unlisted-Passkey gate, and the test coverage match the task. `ForCurrentAccount` true, sign-in, add-existing, and the Microsoft 365 choose page are untouched. The version and all platform pins moved together to 2.0.0-beta.35. One risk is in the EF mapping: a bool with a database default and no sentinel fails open on insert. The rest is polish.

Recorded gates: `## Results` lists `dev build` (0/0), targeted `dev test` runs for every changed test file (including the new 7-test integration class), `dev check-version`, `dev template-smoke`, and `ganda repo audit` (43 passed, 1 unrelated warning). That record covers the change. No gate was re-run.

Goal restatement vs task: they match. No misread.

## Issues

### Issue 1 — Severity: suggestion
- File: source/container-apps/web/features/settings/site-settings-entity-type-configuration-infrastructure.cs:61
- Description: `AllowNewPasskeyAccounts` is mapped `.IsRequired().HasDefaultValue(true)` with no sentinel. For a `bool` with a configured database default, EF Core treats the CLR default `false` as "not set" and leaves the column out of the INSERT, so the database writes `true`. `SiteSettings.Create(allowNewPasskeyAccounts: false)` is public API on the `TimeWarp.Identity` package. A row created that way and saved through `EfSiteSettingsStore.AddAsync` is stored as open. For a switch whose job is to close registration, that fails open without any error. EF Core also logs `BoolWithDefaultWarning` for this mapping when the model is built, so every generated app that has `postgres` gets that warning in its startup log. Today no production path calls `Create` with `false` (the seeder uses the default, and `UpdateAsync` marks the entity `Modified`, which writes `false` correctly). The new tests cover `false` only through `InMemorySiteSettingsStore` (`get-sign-in-methods-tests.cs:122`) and through update, so the insert path is not covered. The existing `XaiByokMode` mapping does not have this problem because its database default equals the enum's zero value.
- Suggestion: Configure the sentinel so that only `true` is treated as "use the database default", for example `.HasDefaultValue(true).HasSentinel(true)`. Then the migration's default still fills existing rows, and an explicit `false` is written on insert. Regenerate the snapshot or Designer if that adds an annotation. Note the reason in the Design region. Optionally add an EF-backed assertion that a row added with `false` reads back `false`.
- Status: open

### Issue 2 — Severity: nit
- File: source/container-apps/web/projects/web-spa/features/identity/components/SignInChoices.razor:6
- Description: The rewritten Design comment has a stray run of spaces: "Buttons follow SignInMethod declaration order.   Passkey, when offered, …".
- Suggestion: Use a single space.
- Status: open

### Issue 3 — Severity: nit
- File: kanban/in-progress/553-site-setting-to-allow-or-refuse-new-passkey-accounts/evidence/readme.md:4
- Description: The evidence set has duplicates from two capture passes. `evidence/login.png` is byte-identical to `evidence/login-page.png`. `evidence/admin-authentication.png` repeats `evidence/authentication-page.png`, and its line labels the administrator as "principal Member". `## Results` lists the shots twice: once as links and again as a trailing bullet list. No shot shows the closed state, which is the behaviour this task adds: `/Login` with Create account hidden. The render test `SignInChoices_Should_.Render_Passkey_Without_New_Accounts` covers that state, so the screenshot is optional.
- Suggestion: Drop `login.png` and `admin-authentication.png`, their readme lines, and the duplicate trailing bullet list in `## Results`. Optionally add `evidence/login-page-closed.png`: `/Login` after the switch is cleared, showing Sign in with a passkey with no Create account.
- Status: open
