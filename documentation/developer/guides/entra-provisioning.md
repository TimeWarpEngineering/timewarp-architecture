# Entra provisioning and recovery

## Current wiring

Web.Server starts with WebApplication.CreateBuilder. For the same key, command-line
arguments win over environment variables, then Development user secrets, environment
appsettings and base appsettings. Inspect each key separately. The last provider
that supplies a value wins, including an empty value. Never dump configuration.

Local Aspire run leaves the Entra section to Web.Server. The CLI checks the Azure
session and tenant, locates or creates the app, merges redirects, ensures a service
principal, optionally adds a password and writes Web.Server user secrets. Published
Aspire injects TenantId (default organizations), ClientId, ClientSecret and PublicOrigin
through Authentication__Entra__ environment variables in WebServerResource.
Those values supersede JSON. The default secret placeholder is unusable. Confirm
the browser-facing origin behind ingress. Scheme registration depends on ClientId
at startup, so restart all replicas after changing wiring.

Keep a working local passkey administrator session and test a second passkey login
before changing Microsoft 365. Record the previous deployment revision for rollback.
For a single-tenant installation leave Authentication:Entra:TenantId at its GUID.
For an upgrade, verify the directory and app ID first. Set
Authentication:Entra:RegistrationHomeTenantId to that directory GUID while the
old authority is still active. A contradictory GUID fails startup validation.
Verify the home tenant on Authentication before switching TenantId to organizations.
Only switch after Graph reports AzureADMultipleOrgs on that same registration.
Changing the authority or adding a tenant locally cannot fix AADSTS50020 if
the registration itself still admits only home accounts.

Restricted includes the configured home implicitly. Review the additional tenants
in SiteSettings, keeping Restricted selected. Add and remove additional tenants
there without restarting. Test new sessions because existing cookies survive.
Omitting the explicit home on organizations or common preserves the existing
list-only behavior. Remove stale home settings when replacing the app.

## Provisioning design pending server integration

The deployment operator must supply a separate confidential provisioning client
before the target exists. Register an exact HTTPS provisioning callback on the
trusted public origin in the home directory. Pin that tenant, client ID and callback
in deployment configuration. Keep its credential in a secret vault readable by
the server identity, rotate before expiry and revoke on retirement. Never reuse
the target credential. Require a local SettingsWrite administrator and an interactive
work account allowed to manage the target. Resolve tenant approval separately
through the home tenant administrator's enterprise application permissions review.
If policy blocks approval, keep passkey access and resume only after explicit approval.

Use authorization code with PKCE, validated issuer, nonce and state bound to the
local session. The combined delegated grant is Application.ReadWrite.All for
[application updates](https://learn.microsoft.com/en-us/graph/api/application-update?view=graph-rest-1.0),
[password creation](https://learn.microsoft.com/en-us/graph/api/application-addpassword?view=graph-rest-1.0)
and [service principal creation](https://learn.microsoft.com/en-us/graph/api/serviceprincipal-post-serviceprincipals?view=graph-rest-1.0).
Use Application.Read.All for a separate [read-only session](https://learn.microsoft.com/en-us/graph/api/application-get?view=graph-rest-1.0).
Check granted scopes at redemption. Keep tokens server-side until the earlier
of expiry or ten minutes, discard on cancellation and request no refresh token.
Normal sign-in retains openid and profile only. An external organization's admin
approves the target's sign-in permissions in their own tenant if required. Never
grant directory consent through the provisioning operation.

Bind confirmation to the local administrator, home, app ID, object ID, desired
callback and observed audience. Re-read before writing. Stop on drift, unknown
audience, authorization loss or policy denial. Patch only signInAudience on an
upgrade with an existing callback. Preserve credentials, redirects and principals.
For creation, persist a unique operation identifier before sending a write.
Reconcile ambiguous responses before retrying. Never match on display name.
Use a versioned Key Vault secret for the target password and stage its reference
in the deployment revision. Verify Graph readback and effective provider values
on each new replica before reporting active. On failure retain the prior revision,
reconcile any orphaned password by key ID and resume from the last verified step.
Record only operation IDs, stages and sanitized error categories.
