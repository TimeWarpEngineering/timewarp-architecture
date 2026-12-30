# Accept another organization from the admin screen alone, and show names instead of ids

## Description

An administrator who accepts a second organization on `/Admin/Authentication` expects its people
to be able to sign in. Today they cannot. Microsoft refuses them with AADSTS50020 before the app
sees them, because the app still sends everyone to the home organization's sign-in address. That
address comes from configuration: `Authentication:Entra:TenantId` has to become `organizations`,
`Authentication:Entra:RegistrationHomeTenantId` has to hold the home id, and the app has to
restart. Nothing on the screen where the organization was added says so.

Steven hit this on 2026-12-30 while linking an account of an accepted organization: "if you had
it in the admin screen that should be all we need". He also asked to see the domain that goes
with an organization id, because nobody can tell what an id is.

## Propagation

required

## Requirements

### The accepted organizations decide the sign-in address

- With only the home organization accepted, people go to the home organization's address, as today.
- With another organization accepted, or "Any organization" chosen, people go to Microsoft's
  address for all work accounts. The administrator sets nothing else and nobody restarts the app.
- The change works on the next sign-in or link after Save, on every running instance. Removing
  the last other organization goes back to the home address in the same way.
- The whole exchange uses the same address: the redirect, the metadata and signing keys, and the
  code redemption. A code from another organization cannot be redeemed at the home address.
  A sign-in that is under way while the setting changes finishes or fails with a clear message.
- The home organization stays the GUID in `Authentication:Entra:TenantId`. Existing deployments
  that set `organizations` or `common` with `RegistrationHomeTenantId` keep working unchanged.
  New ones no longer need that pair; remove it from the guidance as a normal step.
- The wider address never widens who gets in. The accepted list, the issuer check, the tenant
  check and the bootstrap rules stay as they are and are checked on every sign-in and link.
- Do not change what the provisioning journal takes its baseline from.

### The registration at Microsoft

- `dev entra setup` creates single-organization registrations (`AzureADMyOrg`). The wider address
  does not work with one, also not for the home organization's own people (AADSTS50194). Adding a
  partner must not lock out everyone who signs in today.
- Find the simplest safe answer and record it in the Design region. A likely one: new
  registrations accept accounts of any organization, since the app's own list decides, and for an
  existing single-organization registration the admin page says what to change at Microsoft, with
  a direct link to that registration, before the wider address is used. The app has to know, or
  be told by the administrator, that this is done; it must not guess. Do not ask for a broad
  directory permission only for this.
- `dev entra status` and `dev entra setup` say which kind the registration is and offer to change
  an existing one, after showing the change. Never change a registration without that approval.

### Names and domains instead of bare ids

- Wherever the app shows an organization, show its name and domain first and the id small beside
  it: the list and the preview on `/Admin/Authentication`, "Home organization" and "Accepted
  organizations" on `/admin/microsoft-365` (bare ids today), Directory sync, linked accounts in
  Settings, and the merge confirmation. Use one shared label.
- Adding by domain already gives name or domain. Adding by id shows "Domain unknown" unless the
  registration has the Graph permission `CrossTenantInformation.ReadBasic.All`. Then:
  - look it up through Graph when the permission is there, as today;
  - when it is not, say so plainly in the preview and ask for the domain, check with the existing
    lookup that this domain belongs to that id, and save both;
  - fill in a missing domain later from a successful sign-in of that organization, only after the
    existing lookup confirms that the domain belongs to that id.
- Entries saved before this change with an id only get their name and domain the same way, without
  removing and adding them again.
- Offer the Graph permission in `dev entra setup` as an option, with what it is for.
- A name or domain is only a label. Acceptance, linking and matching use the id.

### When it still fails

- On `/Admin/Authentication` and `/admin/microsoft-365`, show the address in use in plain words:
  "Only <home organization>" or "Any work account; this app accepts only the organizations listed".
- Correct the texts on `/admin/microsoft-365` that tell people to edit configuration.

## Out of scope

- Personal Microsoft accounts.
- The separate provisioning client (tasks 669, 673) and the shared public origin (task 675).
- Changing a real registration or using real accounts. Steven tests that by hand afterwards.

## Checklist

- [x] The address follows the accepted organizations without configuration or restart
- [x] The whole exchange uses one address; tested with a home and a second organization, adding,
      removing, "Any organization", and a change during a sign-in
- [x] An organization that is not accepted is still refused after the wider address is in use
- [x] A single-organization registration cannot lock out the home organization
- [x] Legacy `organizations` and `common` settings still work
- [x] `dev entra setup` and `dev entra status` show and handle the kind of registration
- [x] Names and domains shown everywhere listed, with one shared label
- [x] Adding by id without the Graph permission ends with a confirmed domain
- [x] Old entries with only an id get their label
- [x] `skills/tw-deploy`, `auth.md`, `overview.md` and Design regions agree with the change
- [x] Screenshots of the changed pages, light, dark and 390 pixels wide
- [x] `work.md` Results: the steps for Steven's test with two real accounts, in click order, and
      what an existing development registration needs before it

## Notes

- Start at `entra-authentication-registration-server.cs`, `EntraAuthenticationOptions`,
  `SiteSettingsEntraSignInPolicy`, `resolve-entra-tenant-handler-application.cs`,
  `entra-organization-application.cs`, `provisioning-status.cs`, `AuthenticationPage.razor`,
  `MicrosoftSetupPage.razor` and `tools/dev-cli/services/entra`.
- This repository is public. Use synthetic ids and example domains only.
- Page sections follow the card rule in the `tw-blazor` skill (task 720).
- Evidence: a `covers` clause may name only UI files this task changed. One other name voids it.
