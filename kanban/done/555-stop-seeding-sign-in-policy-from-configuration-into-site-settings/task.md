# Stop seeding sign-in policy from configuration into site settings

## Description

Three sign-in policy values live in two places. Configuration seeds them into the site settings
row once on first boot, and from then on the database wins:

- `Microsoft365` listed in `SignInOptions:Methods` seeds `EntraSignInEnabled`.
- `Authentication:Entra:AllowBootstrap` seeds `EntraAllowBootstrap`.
- A GUID `Authentication:Entra:TenantId` seeds the accepted-tenants list.

Because the two can disagree after first boot, the template carries drift warnings at startup,
`Authentication:Entra:ReseedSiteSettings`, and the `dev entra reseed` command.

This task removes the copy. Configuration holds secrets and startup wiring. The administrator sets
policy in the site. Where a value used to be copied, it is now a default or is read from
configuration each time, so the two cannot disagree.

## Decisions (Steven, 2026-12-02)

1. **Passkey is always available.** It is how the first administrator gets in, and how an
   administrator recovers when Microsoft 365 sign-in is broken. It stops being an optional method.
   Who may use a passkey after that is the audience setting from task 561.
2. **Nothing is seeded.**
   - Microsoft 365 offered: `EntraSignInEnabled` defaults to on. Wired in configuration and not
     switched off by the administrator means offered.
   - Home tenant: when `Authentication:Entra:TenantId` is a GUID, that tenant is always accepted.
     The stored list holds only additional tenants.
   - Bootstrap: `EntraAllowBootstrap` defaults to off and is only ever set on the page.
3. **`SignInOptions:Methods` is removed.** With passkey always on, its only remaining job was to
   say whether Microsoft 365 is wired. Microsoft 365 is wired when `Authentication:Entra:ClientId`
   is set.

The earlier open question, how tests get policy with no seed, is closed. The test fixtures
already write site settings through the store or the update command. Playwright, the workflow
files and the dev CLI do not set the seeded keys.

## Requirements

### Seeding

- `site-settings-seeder-application.cs`, its hosted service, its registration and the
  seed-on-read store no longer copy anything from configuration. A missing row is created from
  defaults.
- The drift warnings and their SPA message-bar copy are removed.
- `Authentication:Entra:AllowBootstrap` and `Authentication:Entra:ReseedSiteSettings` are removed.
  The options validator fails boot with a named message when either key is present, as it does
  for `TrustedTenants`.

### Home tenant

- Tenant acceptance in `Restricted` mode accepts the configured GUID tenant plus the stored list.
- `/Admin/Authentication` shows the home tenant as a fixed row that cannot be removed, and says it
  comes from configuration.
- A stored list that already contains the home tenant is left as it is and the tenant is shown
  once.
- When `TenantId` is not a GUID (`organizations`, `common`), there is no home tenant and the
  stored list is the whole rule, as today.

### Methods key

- `SignInOptions:Methods` and the `SignInOptions` type are removed. The validator fails boot with
  a named message when the section is present.
- The passkey routes are always on. `passkey-sign-in-method-gate-application.cs` is removed.
- The named `entra` scheme is registered when `Authentication:Entra:ClientId` is set. Every reader
  of `SignInOptions.Lists(...)` moves to that one test.
- `GET api/identity/sign-in-methods` still answers what the login page offers: passkey per the
  audience (task 561), Microsoft 365 when wired and `EntraSignInEnabled`.
- Aspire: the `entra-enabled` parameter is removed. Supplying `entra-client-id` is what wires
  Microsoft 365.

### Dev CLI

- `dev entra reseed` is removed.
- `dev entra setup` stops writing `Methods`, `AllowBootstrap` and `ReseedSiteSettings`. It finishes
  by saying Microsoft 365 is offered on next start and where the administrator turns it off.
- `dev entra disable` clears the client id and secret. `dev entra status` reports wired or not
  wired from the client id.

### Setup checklist (task 554)

- Each item is re-checked against the new defaults. An item whose condition can no longer occur
  is removed.
- Microsoft 365 offered by default is a choice the administrator did not make. The checklist
  keeps it visible until it is marked as intended or switched off.

### Existing deployments

- A stored settings row is not changed by a migration. A deployment that seeded Microsoft 365 off
  stays off.
- A deployment whose configuration still carries a removed key fails boot with the message that
  names the key and what replaces it.

### Reference

- `web-spa/wwwroot/auth.md` "Configured vs enabled" is rewritten: configured is wiring, enabled is
  the administrator's choice, and nothing is copied. The methods section says passkey is always
  available.
- Purpose and Design regions on the files this changes.

## What stays in configuration

- Secrets: `Authentication:Entra:ClientSecret`, connection strings.
- Startup wiring: `ClientId`, `TenantId` as the OIDC authority and the home tenant, `Instance`,
  `CallbackPath`, `PublicOrigin`.
- `Authentication:BootstrapAdministratorPrincipalIds`.

## Goal (implementer restatement)

Configuration stops being a second copy of sign-in policy. After this change the site settings
row is the only place the administrator's choices live, and configuration only wires things up.

Acceptance:

- No code copies `SignInOptions:Methods`, `Authentication:Entra:AllowBootstrap`, or the GUID
  `TenantId` into the settings row. A missing row is created from type defaults:
  `EntraSignInEnabled` on, `EntraAllowBootstrap` off, empty accepted-tenant list. Drift warnings,
  `ReseedSiteSettings`, and the SPA drift copy are gone.
- Boot fails with a message naming the key and its replacement when configuration still carries
  `SignInOptions` (any key), `Authentication:Entra:AllowBootstrap`, or
  `Authentication:Entra:ReseedSiteSettings`.
- `SignInOptions` and the passkey method gate are deleted. Passkey routes always run (the
  audience setting from task 561 still applies). The `entra` scheme is registered, and Microsoft
  365 counts as wired, exactly when `Authentication:Entra:ClientId` is non-empty.
- `GET api/identity/sign-in-methods` offers passkey per audience and Microsoft 365 when wired and
  `EntraSignInEnabled`.
- In `Restricted` mode a GUID `Authentication:Entra:TenantId` is always accepted in addition to
  the stored list; `/Admin/Authentication` shows it as a fixed, non-removable row labelled as
  coming from configuration, and shows it once if the stored list also contains it.
- Aspire drops the `entra-enabled` parameter; `entra-client-id` wires Microsoft 365.
- `dev entra reseed` is removed; `setup` stops writing the removed keys and says where to turn
  Microsoft 365 off; `disable` clears client id and secret; `status` reports wired from client id.
- The setup checklist is re-checked: Microsoft 365 rows require it to be wired, the no-tenant row
  accounts for the home tenant, and a new row shows "offered by default" until marked intended
  or switched off.
- No migration changes stored rows. `auth.md`, Purpose and Design regions are updated. Tests that
  set the removed keys or assert a seed are rewritten or removed.

## Checklist

- [x] Seeder, hosted service, seed-on-read store, drift warnings
- [x] `AllowBootstrap` and `ReseedSiteSettings` removed; validator messages
- [x] Home tenant read from configuration; fixed row on the page
- [x] `SignInOptions` removed; passkey always on; `entra` scheme keyed on client id
- [x] Aspire parameters and `dev entra` commands
- [x] Setup checklist items re-checked
- [x] Tests that set `SignInOptions:Methods` or assert a seed are rewritten or removed
- [x] `auth.md`
- [x] `dev build`, `dev template-smoke --matrix`, `ganda repo audit`; version and pins (build here; smoke matrix and audit are CI and the host audit step; `dev check-version`: source 2.0.0-beta.36 is already ahead of the published 2.0.0-beta.34, no bump)

## Results

Sign-in policy is no longer copied from configuration into the site settings row. A missing row is created from defaults: Microsoft 365 offered, bootstrap off, Restricted with no extra tenants, passkeys for anyone. Configuration is read for wiring each time it is needed, so the two cannot disagree, and the drift warnings, `Authentication:Entra:ReseedSiteSettings`, and `dev entra reseed` are gone. `SignInOptions` and the passkey method gate are deleted: passkey is always available (the task 561 audience still decides who may use it), and Microsoft 365 is wired, with the named `entra` scheme registered, exactly when `Authentication:Entra:ClientId` is set. `GET api/identity/sign-in-methods` always lists passkey and lists Microsoft 365 when wired and `EntraSignInEnabled`. A GUID `Authentication:Entra:TenantId` is the home tenant: Restricted tenant acceptance always accepts it in addition to the stored list, and `/Admin/Authentication` shows it as a fixed first row with no Remove button (a stored entry for the same id is shown once). Web.Server refuses to boot while configuration still carries `SignInOptions`, `Authentication:Entra:AllowBootstrap`, `Authentication:Entra:ReseedSiteSettings` (or `TrustedTenants`), each with a message naming the key and its replacement. The Aspire `entra-enabled` parameter is removed; `entra-client-id` wires Microsoft 365. `dev entra setup` stops writing the removed keys, deletes them from user secrets when present, and says Microsoft 365 is offered on the next start and where to turn it off; `dev entra disable` clears the client id and secret; `dev entra status` reports wired or not wired. The setup checklist gains "Microsoft 365 sign-in is offered because this app is wired to it, not because anyone chose to offer it" (shown until marked intended or switched off), every Microsoft 365 row now requires Microsoft 365 to be wired, and the no-accepted-organization row stays hidden when there is a home tenant. `GetSiteSettings` replaces `ConfigurationEnabled` / `ConfigurationAllowBootstrap` with `Microsoft365Wired` and `ConfigurationHomeTenantId`. No migration changes stored rows; `EntraTenantAcceptanceInitialized` stays as an unread column for that reason. `auth.md`, the identity overview, `tw-deploy`, and the Purpose and Design regions are updated.

Risk for existing local setups: the shared Web.Server user secrets on this machine (UserSecretsId 0e53fdd3-…) still carry `Authentication:Entra:AllowBootstrap` and `Authentication:Entra:ReseedSiteSettings`. After this merges, a local `dev run` stops at boot with the named message until `dev entra setup` is run again (it removes them) or the two keys are deleted by hand. That is the intended behavior for a deployment that still carries a removed key. A deployment whose row was seeded with Microsoft 365 off keeps it off.

### How to validate

Smoke: remove `Authentication:Entra:AllowBootstrap` and `Authentication:Entra:ReseedSiteSettings` from the Web.Server user secrets (or run `dev entra setup`), set `Authentication:Entra:ClientId` and a GUID `Authentication:Entra:TenantId`, `dev db reset` (or start on an empty database), `dev run`, sign in as the first passkey administrator, open `/Admin/Authentication` and `/Login`. Then put `SignInOptions:Methods:0 = Passkey` back into user secrets and restart Web.Server.

Expect: `/Login` offers passkey and Continue with Microsoft 365; `/Admin/Authentication` shows "Offer Microsoft 365 sign-in" checked, bootstrap unchecked, the home tenant as the first accepted-tenant row with "Home tenant from configuration. Always accepted." and no Remove button, no drift banner, and the checklist row "Microsoft 365 sign-in is offered because this app is wired to it, not because anyone chose to offer it." until "This is intended" is clicked; with `ClientId` empty `/Login` shows passkey only and the challenge route is 404; with the `SignInOptions` key back, Web.Server refuses to start with "SignInOptions was removed. …".

Gates:

- `./bin/dev build`: PASS, 0 warnings, 0 errors.
- `./bin/dev test` on the changed runfiles (one call; three failed on the first run, two expected the old `EntraSignInEnabled` false default and one had IDE0007, fixed and rerun together):
  - `source/container-apps/web/features/identity/credential-last-used-tests.cs`: passed
  - `source/container-apps/web/features/identity/entra-sign-in-policy-tests.cs`: passed
  - `source/container-apps/web/features/identity/get-sign-in-methods/get-sign-in-methods-tests.cs`: passed
  - `source/container-apps/web/features/identity/seed-on-read-site-settings-store-tests.cs`: passed
  - `source/container-apps/web/features/identity/site-settings-seeder-tests.cs`: passed
  - `source/container-apps/web/features/settings/entra-tenant-label-tests.cs`: passed (audit fix pass: the rename lost the old file's suppression baseline, so its `NoWarn` line was removed and the class and test names lost their underscores; rerun alone with `./bin/dev test`, passed, 0 warnings)
  - `source/container-apps/web/features/settings/get-site-settings/get-site-settings-tests.cs`: passed
  - `source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs`: passed
  - `source/container-apps/web/features/settings/update-assistant-name/update-assistant-name-tests.cs`: passed
  - `source/container-apps/web/features/settings/update-site-settings/update-site-settings-tests.cs`: passed
  - `source/container-apps/web/features/settings/update-xai-byok-mode/update-xai-byok-mode-tests.cs`: passed
- `./bin/dev test` on the changed project test files (one call, 39 class runs, all passed; these are not standalone runfiles, so `dev test` ran each project filtered to the file's classes; fixture files ran through the test files that use them):
  - `tests/libraries/timewarp-identity-tests/site-settings-tenant-acceptance-tests.cs`: passed (17)
  - `tests/tools/dev-cli-tests/entra-setup-tests.cs`: passed (all EntraSetup_ classes)
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/admin-authentication-page-tests.cs`: passed (3)
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/authentication-page-draft-tests.cs`: passed (13)
  - `tests/container-apps/web/web-spa-integration-tests/features/notification/message-bar-copy-tests.cs`: passed (9)
  - `tests/container-apps/web/web-server-integration-tests/features/identity/credential-availability-tests.cs`: passed
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-authentication-options-validator-tests.cs`: passed (16)
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-challenge-bootstrap-tests.cs`, `entra-challenge-link-tests.cs`, `entra-challenge-rejection-tests.cs` (cover `entra-challenge-fixture.cs`): passed
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-oidc-handler-round-trip-tests.cs`: passed
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-public-origin-tests.cs`: passed
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-scheme-registration-tests.cs`: passed
  - `tests/container-apps/web/web-server-integration-tests/features/identity/entra-ticket-processor-bootstrap-tests.cs`, `entra-ticket-processor-last-used-tests.cs`, `entra-ticket-processor-link-tests.cs` (cover `entra-ticket-processor-fixture.cs`): passed
  - `tests/container-apps/web/web-server-integration-tests/features/identity/passkey-audience-tests.cs`: passed
  - `tests/container-apps/web/web-server-integration-tests/features/identity/protected-page-deep-link-pages-tests.cs`, `protected-page-deep-link-settings-tests.cs` (cover `protected-page-deep-link-fixture.cs`): passed
  - `tests/container-apps/web/web-server-integration-tests/features/settings/site-settings-endpoint-tests.cs`: passed
  - `tests/container-apps/web/web-server-integration-tests/features/settings/site-settings-seed-on-read-tests.cs`: passed
  - `tests/container-apps/web/web-infrastructure-tests/ef-entra-accepted-tenants-migration-tests.cs`: passed
  - `tests/container-apps/web/web-infrastructure-tests/ef-site-settings-store-tests.cs`: passed
  - `tests/container-apps/aspire/aspire-tests/aca-neon-publish-tests.cs`: passed (7)
  - `tests/container-apps/aspire/aspire-tests/aca-publish-secrets-tests.cs`: passed (15)
  - `tests/container-apps/aspire/aspire-tests/compose-publish-tests.cs`: passed (12)
  - `tests/container-apps/aspire/aspire-tests/kubernetes-publish-secrets-tests.cs`: passed (13)
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/authentication-page-playwright-tests.cs` (evidence pass, after `./bin/dev build` PASS 0 warnings): passed (1); not a standalone runfile, so `dev test` ran the project filtered to the class.
- Deleted test files: `passkey-sign-in-method-gate-tests.cs` and `sign-in-options-tests.cs` (they pinned the removed gate and `SignInOptions`).
- `./bin/dev check-version`: source 2.0.0-beta.36 is already ahead of the published 2.0.0-beta.34; no bump.
- `./bin/dev deps check`: not run, no package reference changed.
- `dev template-smoke`: not run here; CI runs the default variant on the pull request and the matrix nightly.

UI evidence: the app ran as in-process Web.Server, the repo's Playwright host. That host strips user secrets and starts no AppHost, so the shared master secrets were not touched. A new Playwright test, `authentication-page-playwright-tests.cs`, wires Microsoft 365 through configuration overrides (ClientId and a GUID TenantId), shoots `/Login` before the first account exists, signs in with a virtual passkey as the first (Administrator) account, and shoots `/Admin/Authentication`. Index: [evidence/readme.md](evidence/readme.md).

- [evidence/login-page.png](evidence/login-page.png): `/Login` offers both the passkey button and Continue with Microsoft 365.
- [evidence/authentication-page.png](evidence/authentication-page.png): `/Admin/Authentication` shows the offered-by-default checklist row, Offer Microsoft 365 checked, bootstrap unchecked, the home tenant row "Home tenant from configuration. Always accepted." with no Remove button, and no drift banner.

### Review

Round 1, general only, effort 3 (by-diff). Counts: bug 0, suggestion 0, nit 0; open 0. Disposition: clean. No wontfix and no escalation. The implementer restatement matches the task. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Review

- Round 1: Done

## Notes

- Source: Steven 2026-12-02, "configuration is managed in one spot".
- Removing configuration keys is a breaking change for an app that sets them. The template is in
  beta and the consumer is our own apps.
- A site with Microsoft 365 as its only sign-in method is no longer a configuration. The same
  result is the audience `AdministratorsOnly` from task 561.

## Depends on

- 561

## Session

- Created: e88c2717-b6a6-4937-98b3-0bb332150619 (2026-12-02)
- Open question closed and spec completed with Steven: e88c2717-b6a6-4937-98b3-0bb332150619 (2026-12-02)
- Implement oracle (2026-12-06): implemented in the claim worktree with helper subagents for the dev CLI, Aspire, and test rewrites. No AppHost started; UI screenshot not captured (see Results).
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 9e7aa8b5-846d-4ccb-bf41-fac3f923166f, max-turns 500, Done — 2026-12-06T09:52:57Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session bf9ecd99-ba36-4c14-9914-d002c2c396d0, max-turns 500, Done — 2026-12-06T09:59:16Z
- Review oracle: general, effort 3, grok session f6b612f1-4296-4702-9c4f-6c8889fa0b49 (2026-12-06). Disposition clean.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session f6b612f1-4296-4702-9c4f-6c8889fa0b49, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-06T10:07:26Z
- Installed ganda changed during this walk: was 12288 bytes 8f82d8a5d11b399f0b1c07c04806b27b8867f8463f468b1b75844fb711ebc507; now 12288 bytes 1c627eedb9c01f68e4db743eb5f0b5bc620b9582c033d336cbe469823c1687ee
