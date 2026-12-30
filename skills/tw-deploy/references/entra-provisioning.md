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
Keep `Authentication:Entra:TenantId` set to the home directory GUID. Apply the
site-settings migration before deploying. `dev entra setup` creates
`AzureADMultipleOrgs` registrations. For an existing registration, review the
account type in `dev entra status` or setup and explicitly approve the change,
or open the registration from **Admin → Authentication** and set **Supported
account types** to **Accounts in any organizational directory**. Check the
confirmation for that registration only after Microsoft saves the change.
An unconfirmed registration stays on the home address because a single-directory
app can reject even home users at the work-account address.

Add an organization or choose **Any organization** and save. The next sign-in
or link on each instance uses `organizations`. Removing the last partner in
restricted mode restores the home address. No restart is needed for policy saves.
The issuer must match the token’s own `tid` and the current policy still applies.
Existing `organizations` and `common` deployments keep their configured authority
and `RegistrationHomeTenantId` when present.

Restricted includes the configured home implicitly. Review the additional tenants
in SiteSettings, keeping Restricted selected. Add and remove additional tenants
there without restarting. Test new sessions because existing cookies survive.
Omitting the explicit home on organizations or common preserves the existing
list-only behavior. Remove stale home settings when replacing the app.

## Enable server provisioning

The deployment operator must supply a separate confidential provisioning client
before the target exists. Register both HTTPS web callbacks on the trusted public origin in the home directory,
`/signin-provisioning-read` and `/signin-provisioning-write`. Pin that tenant, client ID and callback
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
Request Application.Read.All for [discovery](https://learn.microsoft.com/en-us/graph/api/application-get?view=graph-rest-1.0).
The token may also carry previously approved Application.ReadWrite.All. Discovery accepts either grant and performs only GET requests against Graph. Only confirmation binds a write grant to a plan revision.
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
The server uses the
[Graph application alternate key](https://learn.microsoft.com/en-us/graph/api/application-upsert?view=graph-rest-1.0)
for creation and the application ID for an installed target.

## Deployment and activation

The supported managed host is one Web.Server process with a persistent private
local directory outside the web root. Give only its operating system identity
access. Back up this volume and the vault separately. Do not run concurrent
replicas or use ephemeral container storage. A deployment without this volume
can keep using CLI wiring. Configure these Web.Server keys under
`EntraProvisioning` before starting the process.

| Key | Value |
| --- | --- |
| Enabled | true to enable provisioning actions and read managed wiring. The guide always serves deployment status |
| Home | Home directory GUID |
| ClientId | Independent provisioning application GUID |
| ClientSecret | Vault-provided provisioning credential |
| Origin | Canonical HTTPS origin without a trailing slash |
| Directory | Absolute path of the prepared private directory |
| Key | Vault-provided base64 encoding of 32 independent random bytes for AES-GCM |

For a new target leave Authentication:Entra:ClientId empty. For an upgrade keep
the existing confidential client, home GUID, secret and callback configured.
Verify that the target has the exact HTTPS callback. Resolve any missing redirect
with the deployment owner before applying. A different home or conflicting origin
blocks provisioning. Freeze original configuration across restart. A verified
journal adds a final in-memory provider before authentication is registered,
setting organizations, the explicit home, origin and client together. The encrypted
journal binds to the previous effective settings. Rotate an existing registration’s ClientSecret in the original provider and restart. The credential is excluded from the registration baseline. A changed baseline stops activation
and reports a conflict. Restart after any provider change. Active describes local
wiring. Rediscover to check directory state, then verify an actual sign-in.

## Browser guide

Admin → Microsoft 365 sign-in opens the guide in the app shell. Only authorizing
discovery or an approved write takes you to Microsoft. The server handles the
form post and returns you to the preview or apply step. The JSON protocol at
`/admin/entra-provisioning` without a guide query remains available.
Admin → Directory sync appears when the home directory is configured and sign-in
is offered. Review the lock group first and apply only the selected changes.

Open **Set up or upgrade Microsoft 365 sign-in** from Admin Setup or Admin
Authentication. Both open `/admin/entra-provisioning?guide=start`. In Authentication,
save Restricted mode and the intended tenants before discovery. Review the
registration, callback and proposed changes, then approve and apply in the same
browser session. A change to the saved settings version expires the guide plan.
Review the saved tenants and rediscover before approving again.

## Scripted browser protocol

Use the same HTTPS browser session throughout. GET `/admin/entra-provisioning`
returns status and a request token for an authenticated SettingsWrite administrator.
Submit form POSTs to that same path with `__RequestVerificationToken` and
`action`. Use top-level navigation for the two challenges. The interactive client
can use a separate window and retrieve a new token after the redirect.

1. Submit `discover`, complete read authorization, then submit `plan`. Review
   the audience, operation, stage and proposed change. Unknown audience requires
   directory read access and a supported organizational account audience.
2. Only on deliberate approval submit `confirm` with the returned `revision`.
   Complete the write challenge, then submit `apply` from the initiating session.
   A plan expires after ten minutes. Each grant is single-use. A renewed local
   cookie requires starting over. Submit `cancel` to discard the grant and plan.
3. After Restart required, restart Web.Server and check for Active. Keep the
   passkey login available. Check Restricted policy with home, an approved partner
   and an unlisted organization before offering Microsoft sign-in broadly.

## Recovery

On authorization loss, denial, interrupted I/O or stale state, inspect status,
correct access and rediscover. A lost create response uses the same operation
key. An existing principal is reused. A stored password is reused on retry.
The new password expires in 90 days. Arrange rotation with the deployment owner
before expiry. To return to deployment-owned wiring, provision a replacement
credential on the same application, set its complete wiring including explicit
home, disable managed provisioning and restart. Verify before retiring the old key.

If the stage is Issuing password and the response was lost, wait for directory
replication and have a tenant administrator independently inspect credentials
on the target. Identify the orphan by operation display name and verify its key
ID before revoking only that credential. After verifying absence, set
`EntraProvisioning:ReconciledOperation` to that operation, restart, rediscover,
confirm and apply. Remove the recovery setting immediately afterward. Never
delete state to retry. Restore the protected volume and key together if damaged.
Disable managed provisioning and restore the original deployment to roll back
local activation. This leaves directory changes intact. Never log tokens, directory
responses, credentials, email addresses or personal tenant identifiers.

## Optional home directory sync

No directory read runs at startup or on a schedule. To provision people before sign-in,
configure the home tenant GUID and sign-in secret as above, enable Microsoft 365
in Authentication, and apply the database migration. A generated app starts
with `dev db init` and `dev db update`. Existing apps scaffold the model change
with `dev db add-migration AddDirectorySync` and apply it before deployment.
The in-memory variant keeps its accounts and directory data only for the life of the process.

1. Run `dev entra setup` and follow its registration link, or use **Review
   administrator consent** on **Admin → Directory sync**. In the home tenant,
   open **API permissions → Add a permission → Microsoft Graph → Application
   permissions**. Select **User.Read.All** and add it. A tenant administrator
   reviews the registration's permissions and selects **Grant admin consent**.
   Neither setup nor sync makes these changes. See Microsoft's
   [application authentication guide](https://learn.microsoft.com/graph/auth-v2-service)
   and [list users permissions](https://learn.microsoft.com/graph/api/user-list).
2. With the same settings write permission as Authentication, visit
   `/admin/directory-sync` and select **Read people**. This reads every page
   of the home directory. Enabled non-guests with any licence qualify,
   including free licences. Review changed details and proposed locks.
   Microsoft may briefly omit recently changed people. Verify departures
   before accepting locks.
3. Untick exceptions, then select **Apply**. The next preview remembers
   unticked new people and proposed locks. Apply reads again and leaves
   changed selections untouched. If a preview expires or the server restarts,
   read again. Incomplete reads make no changes. Check the counts and account
   IDs in history. After an interruption, read again to finish remaining work.
4. Repeat for each arrival or departure. People who leave keep access until
   an administrator locks them or applies a lock here. A returning person
   can be unlocked here only after a lock by this directory. The last
   administrator stays active. Sign-in bootstrap can stay disabled. Unticking
   a new person does not prevent independent sign-up if bootstrap is enabled.

### Product integration

In an application handler, inject `IDirectoryProfiles` and call
`FindAsync(principalId, cancellationToken)`. A null result means no sync record.
`Included` distinguishes current membership from retained data. The read-only
snapshot includes directory name, email, job title, department and office.
Restrict access to staff data in the product. The profile retains personal
edits. Credential matching uses only the home tenant and object ID. Role
assignment remains with the app.

To customize eligibility register an `IDirectoryInclusion` implementation in
the web server before `DirectoryEndpoints.Register`. Return null from `SkipReason`
for an included person and a short administrator-facing reason otherwise.
Review a fresh preview after changing this rule.
The latest 50 run summaries retain UTC timestamps, counts, administrator and affected account
IDs. Directory attributes live separately from history.
