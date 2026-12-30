# TimeWarp.Identity — library layout

Namespaces do not track folders (everything is `TimeWarp.Identity`); folders exist for reader
cohesion. The placement rules:

| Folder | Holds | Rule |
|--------|-------|------|
| `principals/` | Principal aggregate + its typed id and enums | Domain entity per folder |
| `credentials/` | Credential aggregate + typed id, enum, Entra handle/issuer helpers | Domain entity per folder |
| `settings/` | SiteSettings singleton aggregate + typed id + PasskeyPromptMode | Domain entity per folder — runtime admin policy, not configuration |
| `persistence/` | `IPrincipalStore`, `ISiteSettingsStore`, in-memory impls, `ConcurrencyConflictException` | The **durable domain-data seam** — what a database will hold; the port hosts swap for EF/Postgres |
| `ceremonies/webauthn/` | Passkey verifier + its challenge store | Feature cohesion: everything the ceremony needs, including its **ephemeral** protocol state |
| `ceremonies/agent-key/` | Agent-key proof + its challenge store | Same rule |
| `ceremonies/` (root) | `InMemoryChallengeStoreCore` shared by both challenge stores; `LoopbackHost` (the one "http allowed only on loopback" predicate, shared by the WebAuthn origin fallback and the host's Entra `PublicOrigin` validator) | Shared ceremony machinery |
| `tokens/` | Scopes, grants, `IAgentTokenStore`, in-memory impl | Feature cohesion; grants are ephemeral (TTL'd) |
| `clients/agent-key/` | `AgentKeyPair`, `AgentIdentityClient`, its results and exception | The agent's side of the agent-key ceremony, for .NET agents and `tools/agent-identity-cli`. Holds no key custody and touches no file. |

The store-placement distinction, stated once: **`persistence/` = what the database will hold;
feature folders = what the feature needs to run.** Challenge nonces and token grants are TTL'd
protocol state that will never be EF entities — a distributed deployment would back them with a
cache (Redis), not tables — so their stores live beside the ceremonies/tokens they serve rather
than in `persistence/`.

## Linked Microsoft 365 accounts

A human principal can hold multiple Entra credentials from one or more accepted tenants.
Each link requires a signed-in caller and a fresh Microsoft challenge. A passkey assertion
proves the local account in the bootstrap choice. The canonical tenant and object ID pair
identifies one credential globally, even after revocation. Usernames are display hints.
Every active link signs in to the same local profile and application roles under current
tenant policy. Only the credential used receives the usage stamp. Directory sync looks up
the home tenant and directory object ID together.

If a different principal owns the proved credential, Settings asks for explicit merge
confirmation. The server binds the one-use proof to both accounts and rechecks ownership,
tenant policy and the signed-in principal before merging.

## Principal merge

The web host coordinates the whole merge. Both accounts must be active humans.
The host verifies ownership of the proof credential again under lock and records
the merge alongside the transfer. Historical actions retain their original author.
Use the host operation for account linking. The store method below only handles identity.

`IPrincipalStore.MergePrincipalAsync(source, target)` re-parents every **active** credential
from source onto target (revoked rows stay on source for audit), raises target trust to
`max(source, target)`, copies `DisplayName` only when target's is empty, then
`Principal.MergeInto(target)` — `MergedIntoPrincipalId` is set and `IsActive` is false.
`Credential.ReparentTo` changes `PrincipalId` only; Type and Handle stay immutable so the
authenticator's credential id still looks up. Un-merge is out of scope. A merged principal
cannot sign in; passkey login on a moved credential authenticates as the surviving principal.

## Configured vs enabled

**Configured** (deploy-time, secret-bearing) stays in host `Authentication:Entra:*`: client id,
secret, authority tenant, and `PublicOrigin`. A non-empty client id is what wires Microsoft 365 and
registers the named `entra` scheme. `dev entra setup` writes those user secrets.

**Enabled for users** is runtime admin policy on the `SiteSettings` singleton (`ISiteSettingsStore`).
Nothing is copied from configuration into it. A missing row is created from defaults: Microsoft 365
offered, bootstrap off, no extra accepted tenants. `/Admin/Authentication` is the only writer.
Switching Microsoft 365 sign-in off blocks new challenges, sign-ins in progress and pending
merge confirmations. Bootstrap returns 403 (`Sign-in disabled`). Link refusals return to
Settings. Existing Entra credentials and sessions stay.

`IEntraSignInPolicy` is the application seam products replace in DI without
touching the named `entra` scheme. Do not fold `PublicOrigin`, client id, secret, or authority
tenant into `SiteSettings`.

## Tenant acceptance

Trust is the site-settings tenant acceptance policy, edited on `/Admin/Authentication`:

| Mode | Token `tid` |
|------|-------------|
| Restricted | Must be the home tenant or in the accepted-tenant list. With no home tenant, an empty list refuses every tenant (`403 Untrusted tenant`). |
| Any | Any non-empty GUID. |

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

**Security.** Any-tenant means any account that can finish OpenID Connect against this app registration can sign up or link, still subject to the bootstrap and link toggles. There is no tenant blocklist. Personal Microsoft accounts use tenant id `9188040d-6c67-4c5b-b112-36a304b66dad` (`EntraTenantIds.Consumers`). They reach the app only when the authority is `common` or `consumers`. `organizations` never issues those tokens. Restricted mode accepts that id only when an administrator lists it.

Each accepted tenant is a tenant id plus an optional domain. Sign-in still matches the token `tid` only. The domain is how the admin found the id: `/Admin/Authentication` looks up a primary domain (`contoso.com`) through `GET https://login.microsoftonline.com/{domain}/v2.0/.well-known/openid-configuration` and stores the GUID from the `issuer` (`https://login.microsoftonline.com/{tenant-id}/v2.0`). The same box accepts an ID. Existing Graph application permission `CrossTenantInformation.ReadBasic.All` can supply a display name and domain. Otherwise enter a domain and verify it resolves to the same ID before adding it. Older entries can be enriched in place by lookup or after a successful sign-in with a verified domain. Review the result, add it, then save. The home organization stays fixed. Switching off Microsoft 365 or allowing any organization hides and preserves the list.

Each check uses `EntraAuthenticationOptions.HomeTenantId`, the GUID in `Authentication:Entra:TenantId` or, for `organizations` and `common`, the GUID in `Authentication:Entra:RegistrationHomeTenantId`. Restricted mode always accepts the home tenant and leaves any matching stored entry intact. Without a home tenant, only the stored list applies. Rows stored as a JSON array of GUID strings are migrated to entries with a null domain; acceptance does not change.

## First administrator

The first human passkey registration calls `IPrincipalRoleStore.TryClaimFirstAdministratorAsync` from `CompletePasskeyRegistration`. On an empty deployment that claim assigns Administrator and Member. Administrator includes `settings.write` and `admin.access`, so that person can open `/Admin/Authentication` and set tenant acceptance. A later passkey stays Member. The same claim runs for the first Entra bootstrap create; whichever human row lands first wins. `Authentication:BootstrapAdministratorPrincipalIds` remains optional break-glass and is not required for this path. No second bootstrap is added.
