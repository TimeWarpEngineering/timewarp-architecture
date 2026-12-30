# auth.md — TimeWarp.Architecture template host

**Honest agent/human auth story.** This host does **not** use email/password
registration. An account is an accepted public key (passkey or agent key), not a
form filled with an email address.

Content usage preferences: `ai-train=yes, search=yes, ai-input=yes`
(see [/robots.txt](/robots.txt)). Discovery index: [/llms.txt](/llms.txt).
Agent skill for this ceremony: [timewarp-identity](/.well-known/agent-skills/timewarp-identity/SKILL.md)
(index: [/.well-known/agent-skills/index.json](/.well-known/agent-skills/index.json)).

You are an agent. Register by enrolling a public key. There is no email form.

## Agent registration

An agent registers itself. A human does not fill in an email form first. There is no email form.

Registration endpoints:

- `POST /api/identity/agent/register/options`
- `POST /api/identity/agent/register`

## Supported methods

- **Agent key.** ECDSA P-256 public-key enrollment. No human sponsor and no email.
- **Browser passkey.** A person enrolls a WebAuthn public key in the browser at [/Login](/Login). Passkey is always available: it is how the first administrator gets in, and how an administrator recovers when Microsoft 365 sign-in is broken. Who may use a passkey is the site's passkey audience (see "Who can use passkeys").

This host does not accept ID-JAG, verified-email, or anonymous OAuth claim registration. It does not publish an OAuth `agent_auth` block or a `register_uri`.

## Credential use

After agent-key enrollment, `POST /api/identity/agent/token/options` and `POST /api/identity/agent/token` return a short-lived opaque bearer token **bound to the proving key** (RFC 9449 DPoP). Send it as `Authorization: Bearer <token>` **and** a `DPoP` header: a compact ES256 JWT (`typ` `dpop+jwt`) with the public JWK in the header and claims `htm`, `htu`, `iat`, `jti`, and `ath` (SHA-256 of the access token). `htu` is the public URL you called, without query or fragment. `Authorization: DPoP <token>` (RFC 9449 §7.1) is accepted as well as `Bearer`. A missing, stale, replayed, or mismatched proof is **401** with `WWW-Authenticate: DPoP error="invalid_dpop_proof" algs="ES256"`. A completed browser passkey ceremony sets an HTTP-only session cookie instead. Read the session with `GET /api/identity/session` or the bearer with `GET /api/identity/agent/me` (scope `identity:read`).

## Backend MCP

`POST /mcp` is a live Streamable-HTTP MCP server with four read-only discovery tools (`site_overview`, `list_api_operations`, `search_site`, `agent_authentication`). It is anonymous: it needs no bearer token or cookie and never returns HTTP 402. It does not sign anyone in. `agent_authentication` returns the ceremony as absolute URLs and the DPoP proof-header rule. Authenticated calls go to the REST API with `Authorization: Bearer <token>` plus `DPoP`, not through MCP. The card is [`/.well-known/mcp/server-card.json`](/.well-known/mcp/server-card.json) (`capabilities.tools` true).

## WebMCP

Browser WebMCP and backend MCP are separate transports. The MCP card at `/.well-known/mcp/server-card.json` lists the backend tools, not the browser ones. WebMCP tools register in the page with `document.modelContext` (fallback `navigator.modelContext`). The generated list is [`/.well-known/webmcp.json`](/.well-known/webmcp.json). `/` registers `navigate` on page load. `/Settings` adds route-scoped tools that run only on that SPA route. Inspector: `typeof navigator.modelContext`, Chrome Canary flag `#enable-webmcp-testing` or the MCP-B polyfill, then Copy trace.

---

## Mental model

| Who | How you prove who you are | Session shape |
|-----|---------------------------|---------------|
| Human (browser) | WebAuthn **passkey** | HTTP-only cookie session after ceremony |
| Agent (machine) | **ECDSA P-256** agent public key + proof-of-possession | Short-lived **opaque scoped bearer** token |
| Paid power | **x402** (TimeWarp.402) on paid routes only | Elevates trust / credits — not identity itself |

Identity answers *who*. Payment answers *did they pay*. Free and discovery routes
**never** return HTTP **402**. If payment is disabled or misconfigured, paid
routes respond **503**, not 402.

---

## Humans — passkeys first

1. Browser runs a WebAuthn registration or authentication ceremony.
2. Server verifies the assertion and issues an **identity-session cookie**.
3. Optional progressive profile comes later — not required to exist as a principal.

### Endpoints (anonymous ceremony; session after complete)

| Step | Method | Route |
|------|--------|-------|
| Start register | `POST` | `/api/identity/passkey/register/options` |
| Complete register | `POST` | `/api/identity/passkey/register` |
| Start authenticate | `POST` | `/api/identity/passkey/authenticate/options` |
| Complete authenticate | `POST` | `/api/identity/passkey/authenticate` |
| Current session | `GET` | `/api/identity/session` |

Product CTA: [/Login](/Login) (Continue with passkey). Technical ceremony demo: [/Passkeys](/Passkeys).

Additional passkeys can be attached to an existing principal once signed in
(`POST /api/identity/credentials/passkey` — session required). Settings also offers
**Add an existing passkey** (`POST /api/identity/credentials/passkey/existing/options`
then `POST /api/identity/credentials/passkey/existing`): assert a passkey that belongs
to another **active human** account and merge the other
principal into the current one. Proof is the assertion itself. A passkey already on
this account is **409**; a merged or locked source is **403**. After merge the
source cannot sign in; a stale identity-session cookie for it is rejected. Signing in
with the moved passkey authenticates as the surviving principal (lookup is by
credential handle, not authenticator user handle).

**Not offered:** email register, password reset, magic-link-only accounts as the
primary path. Microsoft 365 is offered when it is wired (`Authentication:Entra:ClientId` is
set) and an administrator has not switched it off, and is not the agent- or human-priority
story. When wired it is a named OIDC scheme (`entra`); identity-session stays DefaultScheme. The SPA “Continue with Microsoft 365”
button is a BFF `Challenge(“entra”)` — no WASM MSAL session. Default non-mock SPA
auth projects the identity-session cookie via `GetCurrentSession`.

### Microsoft 365 bootstrap choice

When Microsoft 365 is offered and site settings `EntraAllowBootstrap` is on, an **unknown**
Microsoft 365 handle does **not** mint a principal on the OIDC ticket. The server
parks the validated claims (10-minute, single-use, HttpOnly cookie) and redirects to
[/Login/Microsoft365/Choose](/Login/Microsoft365/Choose):

| Choice | What happens |
|--------|----------------|
| **Create a new account** | `POST /api/identity/entra/choice/create` — original bootstrap (principal + EntraAccount + session) |
| **I already have an account** | Passkey assertion, then `POST /api/identity/entra/choice/existing` — attach the parked EntraAccount onto that principal (link semantics; **409** if the handle is owned elsewhere) |

Expired? Sign in with Microsoft 365 again. Known handles skip the choice page.

In [Settings](/Settings), click **Link Microsoft 365** for each account, even within one organization.
Check the username, organization and fingerprint. Names and email never link accounts. Each sign-in checks tenant policy and opens the same local profile with the same roles and permissions.
**Unlink** permanently revokes only that row. Its handle stays reserved. Add another sign-in method before removing the last one.

If the account belongs to another principal, check the username and organization. **Cancel** leaves both accounts unchanged. Choose **Merge into my current account** only if you control both.

Both linking methods require two active human accounts. The current account receives
all active credentials, roles, credit, feedback and open agent links. Existing grants
are limited to their previous permissions. The current profile and personal chat key
take precedence. The other account fills missing values. History keeps its original
authors. PostgreSQL commits the transfer and retirement together.

### Who can use passkeys

Site settings `PasskeyAudience` decides who may hold and use a passkey. It is not a
configuration key. An administrator sets it on
[/Admin/Authentication](/Admin/Authentication), in its own section, with `settings.write`.

| Value | What it allows |
|-------|----------------|
| `Anyone` (default) | Anyone may create an account with a passkey, add one, and sign in with one. |
| `ExistingAccounts` | Nobody creates an account with a passkey. A signed-in person may add one, and existing passkeys sign in. |
| `AdministratorsOnly` | Only an administrator may add a passkey or sign in with one. Everyone else signs in with Microsoft 365. |

**Administrator** means the principal holds `admin.access`, the same permission that opens the
Admin pages (Administrator role, or a bootstrap administrator id).

**What a passkey skips.** A passkey sign-in never touches Microsoft 365. It does not go through
conditional access, Microsoft 365's own multi-factor rules, or the immediate refusal of a
disabled Microsoft 365 account. For a staff site that signs in through Microsoft 365, that is a
hole when every staff member can hold a passkey.

**Why `AdministratorsOnly` keeps a passkey for the administrator.** When Microsoft 365 sign-in
breaks (an expired client secret, a bad redirect URI), the administrator still needs a way in to
fix it. `AdministratorsOnly` closes passkeys to everyone else and keeps that one door open.

Server enforcement:

- New account (`POST /api/identity/passkey/register/options` with `forCurrentAccount` false, and
  `POST /api/identity/passkey/register`): allowed only under `Anyone`. Otherwise **403**
  `Registration closed`, including a ceremony that started while the audience was `Anyone`.
- Adding a passkey to the signed-in account (register options with `forCurrentAccount` true,
  `POST /api/identity/credentials/passkey`, and both add-existing-passkey endpoints): under
  `AdministratorsOnly`, **403** `Passkeys are for administrators` for a non-administrator.
- Passkey sign-in (`POST /api/identity/passkey/authenticate`): under `AdministratorsOnly`, **403**
  `Sign in with Microsoft 365` for a non-administrator. The check runs after the passkey is
  verified, so the answer reveals nothing to someone who cannot prove a passkey.
- Saving `AdministratorsOnly` is **400** unless Microsoft 365 sign-in is offered by that save
  (wired by `Authentication:Entra:ClientId` with **Offer Microsoft 365 sign-in** checked and at least one accepted organization). Without it,
  everyone who is not an administrator has no way to sign in. When Microsoft 365 is off, the page hides
  this choice unless it is selected, in which case it explains why the combination cannot be saved.

A stored passkey is never deleted or revoked by this setting. A person who loses the
Administrator role keeps the passkey and is refused at sign-in; regaining the role makes it
work again.

What the app shows:

- `GET /api/identity/sign-in-methods` returns `passkeyAudience`. The login page shows passkey
  sign-in and **Create account** under `Anyone`, passkey sign-in only under `ExistingAccounts`,
  and under `AdministratorsOnly` no passkey button but a small **Administrator sign-in** link.
- `GET /api/identity/credentials` returns `canAddPasskey`. Settings hides **Create a passkey**
  and **Add an existing passkey** when it is false; existing passkeys stay listed and can be
  renamed or revoked. The add-passkey banner and the `Required` passkey prompt do not apply
  while it is false.
- The setup checklist on /Admin/Setup keeps the passkey row open while the audience is
  `Anyone`.

The Microsoft 365 choose page is governed by `EntraAllowBootstrap`, not by this setting.
“Create a new account” there creates no passkey. Narrowing the audience cannot lock the site
out: only a signed-in administrator can change it, and an administrator keeps passkey access
under every value.

### Configured vs enabled

**Configured** is wiring, and it lives in `Authentication:Entra:*`: client id, secret,
authority tenant, and `PublicOrigin`. Microsoft 365 is wired when
`Authentication:Entra:ClientId` is set; that registers the named `entra` scheme.
`dev entra setup` writes those user secrets.

**Enabled** is the administrator's choice, and it lives on the site-settings singleton
(`/Admin/Authentication`). Nothing is copied from configuration into it, so the two cannot
disagree. A new site starts from defaults: Microsoft 365 offered (once wired), bootstrap off,
no extra accepted tenants, passkeys for anyone. From then on only the admin page changes it.
Turning off Microsoft 365 blocks new and ongoing sign-ins and pending merges. Existing credentials and sessions stay.
Bootstrap returns 403 (`Sign-in disabled`). Link refusals return to Settings.

`SignInOptions`, `Authentication:Entra:AllowBootstrap`, and
`Authentication:Entra:ReseedSiteSettings` are not configuration keys. Web.Server refuses to
start while any of them is present, and the message names the key and what replaces it.

`/Admin/Authentication` is the policy editor. The setup checklist is its own page,
[/Admin/Setup](/Admin/Setup), first under Admin and gated by `settings.write`. It lists each
setup state that is still open. Each line says what that state means for who can get in and
links to the control that changes it, on the admin page that holds that control (today every
line links to a control on `/Admin/Authentication`). Microsoft 365 offered only because it is
wired is one such line: nobody chose it, so it stays until it is marked intended or switched
off. The list is computed from the current settings. An administrator can mark a line "this is
intended"; that mark stays on the site-settings row and the line stays off the list only while
the same state remains. When the state goes away and later comes back, the line returns. A line
that is not dismissable has no "this is intended" button and cannot be marked; it stays until
its condition clears. When nothing is left, the page says "Nothing is waiting." and stays in
the Admin menu.

**Tenant acceptance** combines the admin list and the home organization.
Keep the home GUID in `Authentication:Entra:TenantId`. Restricted mode includes it as a fixed row.
Legacy `organizations` and `common` deployments retain their configured authority and use
`RegistrationHomeTenantId` when set. The issuer must match the token’s own `tid`.

| Mode | Token `tid` |
|------|-------------|
| Restricted | Must be the home tenant or in the accepted-tenant list. With no home tenant, an empty list refuses every tenant (403 `Untrusted tenant`). |
| Any | Any non-empty GUID. |

Apply the site-settings migration before deploying. `dev entra setup` creates `AzureADMultipleOrgs` registrations.
For existing registrations, review and approve the change in `dev entra status` or setup.
Alternatively, open the registration from **Admin → Authentication**, choose **Accounts in any organizational directory** and save at Microsoft.
Confirm this on Authentication only after verification. A single-directory app can reject even home users at the wider address.

Add a partner or choose **Any organization** and save. Each instance uses `organizations` for the next sign-in or link.
Removing the last partner in restricted mode restores the home address without restarting.

Any tenant means any account that can finish OpenID Connect against this app
registration can sign up or link, still subject to the bootstrap and link
toggles. There is no tenant blocklist. Personal Microsoft accounts use tenant
`9188040d-6c67-4c5b-b112-36a304b66dad`. They reach the app only when the
authority is `common` or `consumers`. `organizations` never issues those tokens.
Restricted mode accepts that id only when an administrator lists it.

On `/Admin/Authentication`, set up Microsoft 365 or turn it on to choose who can join, which organizations can sign in and when to remind people to add a passkey.
Turning it off or accepting any organization keeps the list. Setup and the editor report loss of access under Administrators only.

For specific organizations, look up a domain or ID, review the preview, choose Add and save.
Domain lookup reads the OpenID discovery issuer. With home registration credentials and existing
[CrossTenantInformation.ReadBasic.All](https://learn.microsoft.com/en-us/graph/api/tenantrelationship-findtenantinformationbytenantid?view=graph-rest-1.0)
application permission, Graph can supply the name and domain. Otherwise verify a matching domain before adding the ID. A successful sign-in can also fill a missing domain after discovery confirms the same ID.
Sign-in matches only the token `tid`. Admin → Setup also links to the registration guide.

A stored list that already names the home tenant is left as it is, and the page
shows that tenant once. A database row that stored only GUID strings becomes
entries with no domain; which tenants may sign in does not change.
The first human passkey registration becomes Administrator
(`TryClaimFirstAdministratorAsync`) and can open `/Admin/Authentication`.


### Local Entra setup

From a repo checkout, with Azure CLI logged in (`az login`):

```bash
dev entra setup
# when more than one tenant is visible:
dev entra setup --tenant contoso.com
# optional: --name “My App Dev” --public-origin https://app.example.com
#           --redirect-uri https://extra.example/signin-oidc --new-secret --dry-run
dev entra status
dev entra disable   # clears ClientId and ClientSecret from user secrets; does not change Azure
```

`dev entra setup` finds or creates the app registration, unions redirect URIs
(`https://localhost:63611/signin-oidc`, `https://localhost:63610/signin-oidc`, plus
`--public-origin` when given), ensures a service principal, mints a client secret on
first write, when the stored tenant or app registration differs from the one setup is
writing, or with `--new-secret`, and writes Web.Server user secrets. Switching tenants
(or otherwise changing `ClientId` / `TenantId`) re-mints automatically; `--new-secret`
is only for rotating a secret on the same app. The secret is never printed. Setup also
removes the retired `SignInOptions:*`, `AllowBootstrap`, and `ReseedSiteSettings` keys from
user secrets. Microsoft 365 sign-in is offered on the next start; an administrator turns it
off on `/Admin/Authentication`. Then
`dev run`, browse the app, and click **Continue with Microsoft 365** when offered.

Pass `--tenant <id|domain|name>` to select which organisation the registration belongs
to. When more than one tenant is visible, setup refuses with a candidate table and
requires `--tenant` (non-interactive; it does not guess). `az account list` only shows
tenants that have a subscription; `az account tenant list` also lists subscription-less
tenants the identity can access. Sign in with an account from that tenant's default
domain (for example `@contoso.com`); other tenants' accounts must be invited as
guests first.

### Manual Entra configuration (redirect URIs and PublicOrigin)

Register **all three** redirect URIs on the Entra app registration for a given
environment, then set `Authentication:Entra:PublicOrigin` to the origin the
browser actually uses:

| Path | Redirect URI | `PublicOrigin` |
|------|----------------|----------------|
| Direct Web.Server | `https://localhost:63611/signin-oidc` | unset (request-derived) |
| Aspire YARP ingress | `https://localhost:63610/signin-oidc` | `https://localhost:63610` |
| Shared hostname (Caddy → YARP) | `https://<public-host>/signin-oidc` | `https://<public-host>` |

Any proxied deployment — for example, Azure Container Apps — **must**
set `PublicOrigin`. Web.Server is reached over **http** behind YARP/ACA and
does not consume `X-Forwarded-*` (passkey RP-ID must not trust spoofable
forwarded headers). Unset `PublicOrigin` would send Entra `http://…/signin-oidc`.
The named `entra` scheme always writes Secure correlation/nonce cookies.

User-secrets example (Web.Server project):

```bash
dotnet user-secrets set “Authentication:Entra:Instance” “https://login.microsoftonline.com/” --project source/container-apps/web/projects/web-server
dotnet user-secrets set “Authentication:Entra:TenantId” “<tenant-id>” --project source/container-apps/web/projects/web-server
dotnet user-secrets set “Authentication:Entra:ClientId” “<app-id>” --project source/container-apps/web/projects/web-server
dotnet user-secrets set “Authentication:Entra:ClientSecret” “<secret>” --project source/container-apps/web/projects/web-server
dotnet user-secrets set “Authentication:Entra:CallbackPath” “/signin-oidc” --project source/container-apps/web/projects/web-server
dotnet user-secrets set “Authentication:Entra:PublicOrigin” “https://app.example.com” --project source/container-apps/web/projects/web-server
```

`Ingress:PublicUrl` (AppHost) is dashboard display only — do not treat it as a
substitute for `PublicOrigin`.

---

## Agents — public key + scoped token (no human sponsor)

Agents register a public key without a browser and without a human sponsor.
Algorithm: **ECDSA P-256** (ES256). Wire: base64url **SPKI DER** public key;
signatures are **DER** (RFC 3279), not P1363. Key id = SHA-256(SPKI).

Proof of possession uses a one-time challenge and domain-separated signed data:

- Registration: UTF-8 `TimeWarp.Identity.AgentKey.Register.v1:` ‖ challenge
- Token: UTF-8 `TimeWarp.Identity.AgentKey.Token.v1:` ‖ challenge

(Use `AgentKeyProof.BuildSignedData` from **TimeWarp.Identity** — do not invent
a private prefix string.)

### Ceremony

| Step | Method | Route | Notes |
|------|--------|-------|-------|
| Start register | `POST` | `/api/identity/agent/register/options` | Returns one-time `challenge` |
| Complete register | `POST` | `/api/identity/agent/register` | Body: `publicKey`, `challenge`, `signature`, optional `nickname` → `principalId`, `keyId` |
| Start token | `POST` | `/api/identity/agent/token/options` | Fresh challenge (Token.v1 domain) |
| Complete token | `POST` | `/api/identity/agent/token` | Body: `keyId`, `challenge`, `signature`, `scopes` → Bearer + expiry |
| Who am I | `GET` | `/api/identity/agent/me` | Headers: `Authorization: Bearer <token>` and `DPoP`; needs scope `identity:read` |

Default token lifetime is short (minutes; configurable). There is **no** refresh
token: refresh means re-running the token ceremony. Tokens are **opaque**
store-backed grants (not JWTs in v1) so they can be cut off when a principal is
locked or the key that issued them is revoked. Every token is bound to the
proving key's JWK thumbprint. The CLI (`tools/agent-identity-cli`) signs DPoP
proofs and stores the private key in the OS keychain when available (Windows CNG
non-exportable, macOS Keychain, Linux Secret Service), otherwise
`~/.config/timewarp/agent-identity/default.pem` with owner-only permissions and a
warning.

### Known scopes (v1)

| Scope | Purpose |
|-------|---------|
| `identity:read` | Call `/api/identity/agent/me` and similar identity reads |
| `credential:manage` | List / add / revoke credentials on the caller's own principal |
| `demo:invoke` | Call `GET /api/demo/metered-capability` (credit or x402) |

Unknown scopes are rejected with a machine-readable problem response.

### Onboarding tools

You do not have to write the ceremony yourself. Two supported clients run it and match
the server exactly, and neither stores your private key:

- **.NET agents:** reference **TimeWarp.Identity** and call `AgentIdentityClient` with an
  `AgentKeyPair`.
- **Agents in any other language:** shell out to the agent CLI
  (`tools/agent-identity-cli`), which signs the DPoP proof; or send
  `Authorization: Bearer <token>` plus a `DPoP` header yourself.

Commands, flags, the openssl key path, and the .NET snippet are in the
[timewarp-identity skill](/.well-known/agent-skills/timewarp-identity/SKILL.md).

**Manual HTTP:** same routes as above; full curl-oriented smoke sequence lives in
kanban task **104-004** Results (openssl keygen + register/token/me). Signing
cannot be pure curl — the agent must ECDSA-sign the domain-separated challenge.

Credential management (list/add/revoke) uses `/api/identity/credentials*` under a
policy that accepts either an identity-session cookie **or** a bearer token with
scope `credential:manage`.

### Optional human link

An agent can ask to be linked to a human account. The link is optional; paid service
never needs it. The agent calls with a bearer that has scope `identity:read`, and the
human approves or denies the request on the **Agent links** page.

| Step | Method | Route | Notes |
|------|--------|-------|-------|
| Request link | `POST` | `/api/agent-links` | Body: `humanPrincipalId` (**required** uuid) → `agentHumanLinkId`, `status` (`Pending`) |
| List links | `GET` | `/api/agent-links` | The caller's own links (agent bearer or human session) |
| Approve / deny | `POST` | `/api/agent-links/{agentHumanLinkId}/approve`, `/deny` | Human session only |
| Revoke | `POST` | `/api/agent-links/{agentHumanLinkId}/revoke` | Human session only; body: optional `revokeAgentKeys` (bool) |
| Human handoff | `GET` | `/api/agent-links/{agentHumanLinkId}/human-ux` | Agent bearer; only after approval |

`humanPrincipalId` is the human's account id, which the Agent links page shows to the
signed-in human. It has no default. The server never links an agent to itself or
guesses a human. An omitted or empty id is **400**. A request with no valid agent
bearer gets **401**. A bearer whose principal is not an agent gets **403**. An id that
is not a human account gets **404**. A pending or approved link for the same pair
already existing is **409**. A denied link can be requested again.

**Revocation.** The linked human can revoke an approved link at any time from the
Agent links page. Only that human can: another human gets **403**, an agent bearer
gets **401** (the route takes a session only), an unknown link **404**, and a link
that is not approved **409**. After revocation `human-ux` returns **409** for that
link. A revoked link can be requested again, like a denied one.

With `revokeAgentKeys: true` the human also revokes every active key of the agent.
Its current bearer tokens then get **401** on the next call, because a token stops
working once the key that issued it is revoked. The agent must register a new key.
This is allowed only when no other human has an approved link to the agent;
otherwise the call is **409** and nothing changes. The other human can revoke
their own link first, or an administrator can act.

```json
{ "humanPrincipalId": "3f2504e0-4f89-41d3-9a0c-0305e82c3301" }
```

---

## Payment — x402 and MPP (not identity)

- Package: **TimeWarp.402** (challenge, verify, settle). Two rails on the same paid
  routes: x402 (`PAYMENT-REQUIRED` / `PAYMENT-SIGNATURE` / `PAYMENT-RESPONSE`) and,
  where enabled, the Machine Payment Protocol (`WWW-Authenticate: Payment` /
  `Authorization: Payment` or `Payment-Authorization` / `Payment-Receipt`, method
  `evm` with the `authorization` credential, and method `lightning` with a BOLT11 invoice per
  402 and the `preimage` credential). One 402 offers every rail that is on; the
  client picks one. The server holds no spending key: the server checks the EVM receipt.
  For `lightning` the server asks its own
  receive-only wallet (Alby Hub over Nostr Wallet Connect, `make_invoice` and
  `lookup_invoice` only) for the invoice and checks `sha256(preimage)` against the
  payment hash itself.
- MPP `evm` uses payload type `authorization`. Only native USDC on Base Sepolia is offered.
  Never send funds first. Manual transfers, exchange withdrawals, relayed transfers and
  contract-wallet signatures cannot pay. Sign EIP-3009 `TransferWithAuthorization` for this
  challenge. Include `from`, `to`, `value`, `validAfter`, `validBefore` (challenge expiry in
  Unix seconds), `nonce` (Keccak-256 of the UTF-8 challenge ID followed by the realm) and
  `signature` in the payload. Every payload value must be a JSON string. Use the EIP-712 domain with name `USDC`, version `2`, chainId `84532` and verifyingContract `0x036CbD53842c5426634e7929541eC2318f3dCF7e`. The facilitator submits the signed authorization.
- **Free / discovery surfaces never 402** (this file, `/llms.txt`, OpenAPI, health,
  identity register/token ceremonies, SPA pages, etc.).
- The OpenAPI document lists **402** and **503** on the paid paths in the table below.
  Fetching `/openapi/v1.json` or `/openapi.json` never returns 402. `/openapi.json`
  is the MPP payment-discovery path (`x-payment-info` on paid operations).
- Disabled or misconfigured payment configuration → **503** on paid routes only.
- Paying is enough for an agent to buy service; a human sponsor is not required.
- Trust tiers (Keyed → Funded, etc.) separate cheap identity from expensive power.

### Live paid paths (web-server)

| Path | Role | Auth | Unpaid (enabled) | Disabled |
|------|------|------|------------------|----------|
| **`GET\|POST /api/tip`** | Voluntary tip jar (canonical) | Anonymous | **402** + `PAYMENT-REQUIRED` | **503** |
| **`GET\|POST /api`** | Discovery alias → tip | Anonymous | same as `/api/tip` | same |
| **`GET /api/demo/metered-capability`** | Pay-for-capability demo | Bearer `demo:invoke` | **402** + challenge (or 200 if prepaid credit); MPP credential goes in `Payment-Authorization` because `Authorization` holds the bearer | **503** |

Challenge resource for tips is always **`/api/tip`** (even when called via the
`/api` alias). See [/llms.txt](/llms.txt) Payment section for curl examples.

---

## Machine-readable API catalog

- OpenAPI: [/openapi/v1.json](/openapi/v1.json) (also [/openapi.json](/openapi.json), the MPP payment-discovery path)
- Scalar: [/scalar/v1](/scalar/v1)

Errors for agent APIs prefer **problem+json** (and RFC 6750 `WWW-Authenticate`
on bearer failures).

---

## What we deliberately do not claim

- No email/password “register” or “forgot password” as the primary auth model.
- No requirement that an agent find a human to create an account before calling APIs.
- No blanket block of AI training crawlers (agent-welcome Content Signals).
- MCP, A2A, and Agent Skills cards are published. The MCP card describes a live, anonymous, read-only server at `/mcp` (`capabilities.tools` true); it does not authenticate or charge. Browser WebMCP is a separate transport; see the WebMCP section above and [/llms.txt](/llms.txt).

## Lock or unlock an account

In **Admin → Principals**, select a person or agent and confirm **Lock account** or **Unlock account**.
History shows the actor and UTC time. Locking blocks sign-in, existing sessions and agents acting for the account.
Unlocking preserves roles, links, credentials and data. Signed-out browsers must sign in again.

With `admin.principals.manage`, send `PUT /api/admin/principals/{PrincipalId}/lock` with
`{"isLocked":true}` to lock or `{"isLocked":false}` to unlock. Only changes add history.
Self-lock requires another active human administrator. For a merged account, open its survivor.

A trusted server job can resolve the scoped `AccountLockService` and call
`SetFromSyncAsync(principalId, isLocked, "Directory sync", cancellationToken)`.
Use a stable job name for history. The result is null on success or a problem on refusal.
