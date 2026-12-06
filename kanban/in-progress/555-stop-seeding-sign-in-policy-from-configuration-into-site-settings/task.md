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

## Checklist

- [ ] Seeder, hosted service, seed-on-read store, drift warnings
- [ ] `AllowBootstrap` and `ReseedSiteSettings` removed; validator messages
- [ ] Home tenant read from configuration; fixed row on the page
- [ ] `SignInOptions` removed; passkey always on; `entra` scheme keyed on client id
- [ ] Aspire parameters and `dev entra` commands
- [ ] Setup checklist items re-checked
- [ ] Tests that set `SignInOptions:Methods` or assert a seed are rewritten or removed
- [ ] `auth.md`
- [ ] `dev build`, `dev template-smoke --matrix`, `ganda repo audit`; version and pins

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
