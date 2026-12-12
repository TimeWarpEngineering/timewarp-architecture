---
name: timewarp-identity
description: Register an ECDSA P-256 agent public key and issue short-lived scoped opaque bearer tokens on a TimeWarp.Architecture host. Use when onboarding a machine agent without a browser or human sponsor.
---

# TimeWarp.Identity — agent onboarding

This host is **passkey / agent-key first**. Agents do not use email/password.
Algorithm: **ECDSA P-256** (ES256). Public key wire format: base64url **SPKI DER**.
Signatures: **DER** (RFC 3279), not P1363. Key id = base64url SHA-256(SPKI).

Full auth story: [/auth.md](/auth.md). Discovery index: [/llms.txt](/llms.txt).
Browser WebMCP tools are a separate transport from the MCP card: [/llms.txt](/llms.txt) and [/.well-known/webmcp.json](/.well-known/webmcp.json).

## Ceremony (no browser)

| Step | Method | Route | Body → response |
|------|--------|-------|-----------------|
| Start register | `POST` | `/api/identity/agent/register/options` | → one-time `challenge` |
| Complete register | `POST` | `/api/identity/agent/register` | `publicKey`, `challenge`, `signature`, optional `nickname` → `principalId`, `keyId` |
| Start token | `POST` | `/api/identity/agent/token/options` | → fresh `challenge` |
| Complete token | `POST` | `/api/identity/agent/token` | `keyId`, `challenge`, `signature`, `scopes` → bearer + expiry |
| Who am I | `GET` | `/api/identity/agent/me` | Headers `Authorization: Bearer <token>` and `DPoP`, scope `identity:read` |

## Proof-of-possession domains

Do not invent the signed payload prefix. Prefer `AgentKeyProof.BuildSignedData` from **TimeWarp.Identity**:

- Registration: UTF-8 `TimeWarp.Identity.AgentKey.Register.v1:` ‖ challenge
- Token: UTF-8 `TimeWarp.Identity.AgentKey.Token.v1:` ‖ challenge

Signing cannot be pure curl. Use one of the two clients below; both run the ceremony exactly as the server checks it.

## Known scopes (v1)

| Scope | Purpose |
|-------|---------|
| `identity:read` | `/api/identity/agent/me` and similar reads |
| `credential:manage` | List / add / revoke own credentials |
| `demo:invoke` | `GET /api/demo/metered-capability` (credit or x402) |

Unknown scopes are rejected with a machine-readable problem response. Tokens are short-lived opaque store-backed grants (not JWTs in v1). There is no refresh token: when a token expires, run the token ceremony again. Every token is bound to the proving key's JWK thumbprint (RFC 9449 DPoP). Authenticated REST calls must send `Authorization: Bearer <token>` and a `DPoP` header: compact ES256 JWT, `typ` `dpop+jwt`, public JWK in the header, claims `htm`, `htu`, `iat`, `jti`, and `ath` (SHA-256 of the access token). A missing, stale, replayed, or mismatched proof is 401 with `WWW-Authenticate: DPoP error="invalid_dpop_proof" algs="ES256"`.

## Your key stays yours

The CLI prefers the OS keychain (Windows CNG, non-exportable when the platform allows; macOS Keychain; Linux Secret Service). With no `--key-file` and no keychain, it writes `~/.config/timewarp/agent-identity/default.pem` with owner-only permissions and warns. `--key-file` always uses that PEM path (PKCS#8 or SEC1 P-256), or `-` to pipe a key from a secret manager so nothing is written to disk. Neither the .NET client nor MCP stores your private key.

## Any language: the agent CLI

From a repo checkout. `--server` / `-s` defaults to `https://localhost:63611`.

```bash
agent() { dotnet run tools/agent-identity-cli/agent.cs -- "$@"; }

openssl ecparam -name prime256v1 -genkey -noout -out agent.pem   # or: agent keygen --key-file agent.pem
agent key-id --key-file agent.pem                                # key id; no server call
agent register --key-file agent.pem --nickname build-bot --json
# {"principalId":"…","keyId":"…"}
TOKEN=$(agent token --key-file agent.pem --scopes identity:read --raw)
agent whoami --key-file agent.pem
# whoami sends Authorization: Bearer plus a DPoP proof. A raw curl of the token without DPoP is 401.

# key from a secret manager, nothing written to disk:
my-secret-tool get agent-key | agent token --key-file - --raw
```

Without the CLI, the key id is the openssl SPKI SHA-256:

```bash
openssl ec -in agent.pem -pubout -outform DER | openssl dgst -sha256 -binary | basenc --base64url | tr -d '='
```

| Command | Options | Prints |
|---------|---------|--------|
| `keygen` | `--key-file, -k <path>`, `--force, -f` | Writes a new PKCS#8 PEM and prints its key id. `--force` overwrites. |
| `key-id` | `--key-file, -k <path or ->`, `--json` | The key id. `--json`: `{"keyId","publicKey"}`. No server call. |
| `register` | `--server, -s`, `--key-file, -k <path or ->`, `--nickname, -n <name>`, `--json`, `--no-store` | `principalId`, `keyId`. `--json`: one `{"principalId","keyId"}` object. |
| `token` | `--server, -s`, `--key-file, -k <path or ->`, `--scopes a,b` (default `identity:read`), `--json`, `--raw`, `--no-store` | The bearer. `--raw`: the token only. `--json`: `{"accessToken","tokenType","expiresInSeconds","scopes","principalId"}`. |
| `whoami` | `--server, -s`, `--key-file, -k <path>` | `/api/identity/agent/me`, called with the token `token` saved. |
| `demo` | `--server, -s`, `--key-file, -k <path>`, `--force, -f` | Narrated keygen, register, token, and whoami in one run. |

With `--json` or `--raw`, stdout is that one line only. Errors go to stderr with the HTTP status and the server's problem details, and the exit code is 1. `token` does not need the key id from `register`: the key derives it.

Without `--key-file`, commands try the OS keychain, then `~/.config/timewarp/agent-identity/default.pem`. `register` and `token` also save what they print in a `<key>.store.json` file beside the default key path (no private key in it); `whoami` reads the token from there and signs DPoP with the same key. `--no-store`, or a key read from stdin, skips that file; storing the token is then your job.

## .NET: AgentIdentityClient

Reference **TimeWarp.Identity**. You own the `HttpClient`; set its `BaseAddress` to the identity host.

```csharp
using TimeWarp.Identity;

using AgentKeyPair agentKeyPair = AgentKeyPair.FromPem(pemYouLoaded);   // or AgentKeyPair.Generate()
var agentIdentityClient = new AgentIdentityClient(httpClient);        // BaseAddress = identity host

AgentKeyRegistration agentKeyRegistration = await agentIdentityClient.RegisterAsync(agentKeyPair, nickname: "build-bot");
AgentAccessToken agentAccessToken = await agentIdentityClient.IssueTokenAsync(agentKeyPair, [AgentScopes.IdentityRead]);
using var dPoPDelegatingHandler = new DPoPDelegatingHandler(agentKeyPair, agentAccessToken.AccessToken)
{
  InnerHandler = new HttpClientHandler()
};
using var boundHttpClient = new HttpClient(dPoPDelegatingHandler) { BaseAddress = httpClient.BaseAddress };
boundHttpClient.DefaultRequestHeaders.Authorization =
  new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", agentAccessToken.AccessToken);
// agentAccessToken.AccessToken is the bearer. Authenticated calls need DPoP on the same HttpClient.
// A failed request throws AgentIdentityRequestException with StatusCode and ResponseBody (problem details).
```

`AgentKeyPair.FromPem` accepts PKCS#8 or SEC1 P-256 and rejects any other curve or algorithm before a request is sent. `agentKeyPair.KeyId` is the key id; `agentKeyPair.ExportPkcs8Pem()` saves a generated key.

## Revocation

A token stops working as soon as the key that issued it is revoked, not only at expiry: the next call gets **401**. Revoking one of your own keys (`credential:manage`) does that, and so can a human you linked to.

If you requested a link to a human (`POST /api/agent-links`) and they approved it, that human can revoke the link from their Agent links page. After that `GET /api/agent-links/{agentHumanLinkId}/human-ux` returns **409**; request the link again if you need it. When you have no other approved human, that person can also revoke **all** of your keys. Your tokens then get **401** and you must register a new key. Details: [auth.md](/auth.md), section *Optional human link*.

## Humans (browser)

WebAuthn passkeys: UI at [/Passkeys](/Passkeys) and [/Login](/Login); ceremony under `/api/identity/passkey/*`. Session cookie after complete.

## Payment

Identity answers *who*. **x402** (TimeWarp.402) answers *did they pay* on paid routes only. Free and discovery routes **never** return HTTP **402**.
