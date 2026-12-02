# Site setting to allow or refuse new passkey accounts

## Goal (implementer restatement)

A public site can let anyone create an account with a passkey. A staff-only site cannot: after the first administrator exists, a stranger who finds the URL must not be able to create another account. I will add `AllowNewPasskeyAccounts` on the site-settings row, defaulting to on, with no configuration key and no seeder overwrite. An administrator turns it off with a checkbox on `/Admin/Authentication` that uses the existing settings read and update and the same `settings.write` permission. When it is off, starting or finishing a new-account passkey registration returns 403 titled "Registration closed", including a ceremony that started while the switch was on. Signing in with an existing passkey, adding a passkey to the signed-in account, merging an existing passkey, and the Microsoft 365 choose page stay as they are. The login page reads the flag from `GET api/identity/sign-in-methods` and hides "Create account" so it does not offer a button the server will refuse. Turning the switch off cannot lock the site out, because only a signed-in administrator can change it. The identity package version and the matching platform pins move in the same commit.

Acceptance: the column and property default to true and a migration fills existing rows; the admin checkbox is its own section; start and complete of a new account return 403 when the switch is off; `ForCurrentAccount` and passkey sign-in still succeed; the sign-in-methods response carries the flag and the login page hides create; the update contract round-trips the field; `auth.md` describes it beside the Microsoft 365 bootstrap section. An insert that sets the flag false is stored as false: the column default stays true, and the EF sentinel is true so the CLR default is not treated as unset. The sign-in choices design comment uses one space after the sentence, and the kitchen keeps one screenshot of each page.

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

- [x] `AllowNewPasskeyAccounts` on `SiteSettings`, EF mapping, migration
- [x] Site-settings read and update contracts, handlers, SPA state
- [x] Checkbox on `/Admin/Authentication`
- [x] Server refusal in start and complete registration
- [x] `GetSignInMethods` flag and login page hides the path
- [x] Tests above
- [x] `auth.md`
- [x] Version and platform pins bumped; `dev build`, `dev template-smoke`, `ganda repo audit`

## Review

- Round 1: M1, M2, and M3 addressed in the fix pass.
- Round 2: Done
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
- Implement oracle: implemented in the claim worktree (2026-12-02). Evidence used an isolated AppHost at http://localhost:19080, signed in as the first passkey account (chrome chip Member, Admin navigation visible). The AppHost was stopped after the screenshots.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-02T03:34:29Z
- Evidence pass: captured `evidence/login-page.png`, `evidence/sign-in-choices.png`, and `evidence/authentication-page.png` with playwright-cli against this worktree's web-server (http://localhost:43615). Anonymous `/Login` shows Create account. The first passkey account (chip Member, Administrator role, Admin navigation) sees the checked Allow new passkey accounts checkbox in its own section. The isolated AppHost was stopped after the shots.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-02T03:49:21Z
- Review oracle round 1: claude (claude-opus-5-5), effort 3, roster general, turn cap 200, session id not exposed (2026-12-02). Findings: M1 suggestion, M2 and M3 nits, all open. Fix pass requested.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 95552018-a93c-423d-a526-216ee7783806, max-turns 200, artifacts general.md, merged.md — 2026-12-02T03:52:11Z
- Fix pass for review round 1: `AllowNewPasskeyAccounts` uses sentinel true so an insert of false is stored as false. The SignInChoices design comment has one space. Duplicate `evidence/login.png` and `evidence/admin-authentication.png` are removed. The evidence gate still has `login-page.png`, `sign-in-choices.png`, and `authentication-page.png`. The razor edit is a comment, so those shots were not retaken.
- Review oracle round 2: claude (claude-opus-5-5), effort 1, roster general, turn cap 80, session id not exposed (2026-12-02). M1–M3 fixed, no new findings, disposition clean. Artifacts `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.
- Installed ganda changed during this walk: was 11776 bytes 7c5a5b4d704348972d35ff360fb3d439736f3f7589efbfde2fa4d7fdf51ed141; now 11776 bytes 26ce29669d43fe67654f3f0798d82652ce4959cdef12fd5571a7ffd9da943217

## Results

`AllowNewPasskeyAccounts` lives on the site-settings row, default true, with a postgres column default of true and an EF sentinel of true, so an insert of false is stored as false. There is no configuration key. The sentinel is not a store annotation: `migrations has-pending-model-changes` reports no model change, and the existing migration is unchanged. `dev entra reseed` still calls `ReplacePolicy` and does not write this flag. `/Admin/Authentication` shows "Allow new passkey accounts" in its own Passkey accounts section. When the flag is off, `StartPasskeyRegistration` with `ForCurrentAccount = false` and `CompletePasskeyRegistration` return 403 "Registration closed" (`https://timewarp.software/problems/passkey-registration-closed`). A missing settings row still allows registration. `ForCurrentAccount`, passkey sign-in, and add-existing are unchanged. The unlisted-Passkey gate still returns sign-in-method-disabled and runs first. `GET api/identity/sign-in-methods` includes `allowNewPasskeyAccounts`, and the login page hides Create account when it is false. Omitted update JSON stays open because the command property initializes to true. Turning the switch off needs a signed-in administrator, so it cannot lock the site out. Package version and platform pins are `2.0.0-beta.35`.

- [evidence/login-page.png](evidence/login-page.png) route `/Login` — anonymous sign-in card with Sign in with a passkey and Create account
- [evidence/sign-in-choices.png](evidence/sign-in-choices.png) route `/Login` — the sign-in choices component with those same actions
- [evidence/authentication-page.png](evidence/authentication-page.png) route `/Admin/Authentication` — Passkey accounts section and the checked Allow new passkey accounts checkbox, outside Microsoft 365
- [evidence/readme.md](evidence/readme.md)

### How to validate

Smoke: On a fresh site, open `/Login` and confirm "Create account" is beside "Sign in with a passkey". Sign in as an administrator, open `/Admin/Authentication`, and confirm the Passkey accounts section has "Allow new passkey accounts" checked, outside the Microsoft 365 section. Clear the checkbox, save, and reload `/Login`: Create account is gone and Sign in with a passkey remains. A new-account ceremony then returns 403 titled Registration closed. Signing in with the existing passkey, and Settings "Create a passkey" while signed in, still succeed.

Expect: the checkbox round-trips through the site-settings update; `GET api/identity/sign-in-methods` reports `allowNewPasskeyAccounts` true then false; start and complete of a new account are 403 while the flag is off, including a ceremony that started while it was on.

Automated:

- `./bin/dev build` — passed (fix pass, 143.7s; warnings are errors)
- `./bin/dev test source/container-apps/web/features/identity/get-sign-in-methods/get-sign-in-methods-tests.cs` — passed, 6 tests
- `./bin/dev test source/container-apps/web/features/settings/get-site-settings/get-site-settings-tests.cs` — passed, 5 tests
- `./bin/dev test source/container-apps/web/features/settings/update-site-settings/update-site-settings-tests.cs` — passed, 14 tests
- `./bin/dev test source/container-apps/web/features/identity/site-settings-seeder-tests.cs` — passed, 8 tests
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/features/identity/allow-new-passkey-accounts-tests.cs` — passed, 7 tests. Not a standalone runfile (no `#if !JARIBU_MULTI`); this command ran the class, and CI runs the project
- `./bin/dev test tests/libraries/timewarp-identity-tests/in-memory-site-settings-store-tests.cs tests/container-apps/web/web-spa-integration-tests/features/identity/sign-in-choices-render-tests.cs tests/container-apps/web/web-spa-integration-tests/features/identity/sign-in-state-tests.cs tests/container-apps/web/web-spa-integration-tests/features/application/catalog-agent-relay-tests.cs` — 4 of 4 passed: `SiteSettingsStore_.InMemory_Given_`, `SignInChoicesRender_.SignInChoices_Should_`, `SignInState_.SignInActions_Should_`, `CatalogAgent_.CatalogAgent_Should`. None of these files is a standalone runfile (no `#if !JARIBU_MULTI`); CI runs the projects
- `./bin/dev check-version` — source `2.0.0-beta.35` is one prerelease ahead of NuGet `2.0.0-beta.34`
- `./bin/dev template-smoke` — Template smoke SUCCEEDED (default variant)
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/identity-model-mapping-tests.cs` — passed, 5 tests (`Identity_Model_Mapping_.Map`), including `AllowNewPasskeyAccounts_default_and_sentinel_are_true`. Not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs the project
- `./bin/dev test tests/container-apps/web/web-infrastructure-tests/ef-site-settings-store-tests.cs` — passed, 2 tests (`SiteSettingsStore_.Ef.Round_Trip`), including an insert of `AllowNewPasskeyAccounts` false that reads back false on Postgres. Not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs the project
- `dotnet tool run dotnet-ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext` — no model change since the last migration
- `ganda repo audit` — 43 passed, 0 failed, 1 warning (`vscode-window-icon`)

The ceremony tests use the real handlers and the software authenticator on the integration host. A hardware passkey in a browser was used only for the screenshots above.

### Review

- Disposition: **clean**. 2 rounds, roster general. Final counts: 0 bug, 1 suggestion fixed, 2 nit fixed, 0 open, 0 wontfix.
- Round 1 (effort 3, roster general): 0 bug, 1 suggestion, 2 nit. The fix pass (34850e4d9) addressed all three.
- Round 2 (effort 1, roster general): re-verified M1, M2, and M3 as fixed from the fix diff and the recorded test runs; no new findings. No gate was re-run.
- M1: `AllowNewPasskeyAccounts` is `.HasDefaultValue(true).HasSentinel(true)`. The Design region records why. An EF insert of false reads back false. The model test asserts the default and the sentinel. The snapshot is unchanged because the sentinel is not a migration annotation.
- M2: the SignInChoices design comment now has one space after "declaration order."
- M3: removed `evidence/login.png` and `evidence/admin-authentication.png` and their readme lines. `## Results` has one link per remaining shot. Those three names are the ones the evidence gate derives from the changed razor files. The closed `/Login` shot stays optional; the render test covers that state.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.
