# Stop seeding sign-in policy from configuration into site settings

## Description

Three sign-in policy values live in two places. Configuration seeds them into the site settings
row once on first boot, and from then on the database wins:

- Whether Microsoft 365 is offered (`Microsoft365` listed in `SignInOptions:Methods` seeds
  `EntraSignInEnabled`).
- `Authentication:Entra:AllowBootstrap` seeds `EntraAllowBootstrap`.
- A GUID `Authentication:Entra:TenantId` seeds the accepted-tenants list.

Because the two can disagree after first boot, the template carries drift warnings at startup,
`Authentication:Entra:ReseedSiteSettings`, and the `dev entra reseed` command.

The proposal: configuration holds only secrets and startup wiring, and the administrator sets
policy in the site, guided by the setup checklist (task 554). Nothing is seeded, so nothing can
drift.

This task waits on Steven deciding whether seeding goes away entirely, and if it does, how a
deployment with no human present gets its policy.

## Open question

Seeding is what gives policy to anything that starts with no administrator: the Jaribu host lanes,
the Playwright suite, `dev template-smoke`, and a scripted deployment. If seeding is removed, one
of these has to replace it:

- Tests and scripts set policy through the site-settings store or the update command.
- A development-only switch keeps a seed for tests and is refused outside Development.
- Seeding stays, and only the drift warnings and `reseed` are simplified.

## What stays in configuration either way

- Secrets: `Authentication:Entra:ClientSecret`, connection strings.
- Startup wiring: `ClientId`, `TenantId` as the OIDC authority, `Instance`, `CallbackPath`,
  `PublicOrigin`, and `SignInOptions:Methods` as the scheme-registration gate.

## Requirements (if seeding is removed)

- `site-settings-seeder-application.cs`, its hosted service and registration no longer copy the
  three values. Site settings start from their defaults.
- `Authentication:Entra:AllowBootstrap` and `ReseedSiteSettings` are removed; the options validator
  fails boot with a named message if either key is still present, as it does for `TrustedTenants`.
- `dev entra reseed` is removed. `dev entra setup` stops writing the seeded values and says where
  the administrator turns Microsoft 365 on.
- The deploy parameter `entra-enabled` only lists the method; it no longer implies the offer.
- Tests, Playwright and `dev template-smoke` get policy by the route chosen above.
- `web-spa/wwwroot/auth.md` "Configured vs enabled" is rewritten: configured is wiring, enabled is
  the administrator's choice, with no first-boot copy.
- An existing deployment keeps its stored settings; no migration changes them.

## Checklist

- [ ] Open question answered and this spec completed
- [ ] Seeder, options and validator
- [ ] `dev entra` commands
- [ ] Test and smoke policy setup
- [ ] `auth.md`
- [ ] `dev build`, `dev template-smoke --matrix`, `ganda repo audit`; version and pins

## Notes

- Source: Steven 2026-12-02, "configuration is managed in one spot".
- Removing configuration keys is a breaking change for an app that sets them.

## Depends on

- 554

## Session

- Created: e88c2717-b6a6-4937-98b3-0bb332150619 (2026-12-02)
