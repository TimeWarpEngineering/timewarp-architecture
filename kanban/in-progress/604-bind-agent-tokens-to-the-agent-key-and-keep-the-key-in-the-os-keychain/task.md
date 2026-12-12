# Bind agent tokens to the agent key and keep the key in the OS keychain

## Goal (implementer restatement)

Issued agent bearer tokens are bound to the ECDSA P-256 key that requested them (RFC 9449 DPoP: `DPoP` header, `ath` claim, JWK thumbprint on the grant). Every authenticated request with a bound token must present a fresh proof over method, URL, `iat`, and `jti`; missing, stale, replayed, or mismatched proofs are 401 with a `WWW-Authenticate` DPoP hint. **Rollout: binding is required for every agent token immediately** — this template has no production fleet of unbound agents, and leaving the default unbound would keep stolen tokens usable until expiry. `tools/agent-identity-cli` signs those proofs and prefers the OS keychain (Windows CNG non-exportable, macOS Keychain, Linux Secret Service) with a 0600 PEM file fallback and a warning. MCP gains a hand-written `agent_authentication` tool that returns absolute ceremony URLs, the proof-header rule, and the instruction that authenticated calls go to REST with Bearer plus DPoP, not through MCP. `auth.md`, the `timewarp-identity` skill (and `index.json` digest), and `llms.txt` describe proof and key custody.

Acceptance: bound token without proof / wrong key / replay → 401; CLI register → token → authenticated call with a bound token; keychain path on a platform that has one, file fallback tested; `tools/list` and the server card list `agent_authentication` with absolute links; tests cover issuance binding, proof validation, replay, and clock skew; `./bin/dev build`, targeted tests, `dev lint-skills`, and `dev template-smoke` green.

## Description

After the agent-key ceremony, `POST /api/identity/agent/token` returns a short-lived opaque bearer token. Whoever holds it can use it until it expires. The server already holds the agent's ECDSA P-256 public key, so it can require proof of key possession on each request, making a stolen token useless (DPoP-style, RFC 9449 shape). The CLI side should also keep the private key out of the agent's readable files where the platform allows. (Steven, 2026-12-11, archived 575-005 `## Declined`.)

## Depends on

- 603

## Requirements

- Token binding: issued agent tokens carry the thumbprint of the agent key that requested them. A request with a bound token must also carry a proof header signed by that key over method, URL, a timestamp, and a nonce or jti; the server rejects a missing, stale, replayed, or mismatched proof with 401 and a `WWW-Authenticate` hint. Follow RFC 9449 (`DPoP` header, `ath` claim) unless there is a recorded reason not to.
- Rollout: decide whether binding is required for all agent tokens immediately or opt-in at issuance with a site setting to require it; record the choice. The template's own tests and `tools/agent-identity-cli` use bound tokens.
- `tools/agent-identity-cli`: sign proofs; store the private key in the OS keychain or secure store where available (macOS Keychain / Secure Enclave, Windows CNG/TPM, Linux Secret Service or TPM), non-exportable where possible, falling back to the current `~/.config/timewarp/agent-identity/default.pem` file with 0600 permissions and a warning.
- MCP ceremony tool (folded in from archived 602): add a hand-written `agent_authentication` tool to `McpTools.All` (575-006's list in `mcp-tools-server.cs`) that returns the ceremony with absolute URLs: the register and token endpoints, the `timewarp-identity` skill, `auth.md`, the OpenAPI document, the proof-header rule from this task, and a statement that authenticated calls go to the REST API with `Authorization: Bearer <token>` plus the proof, not through MCP. The generated server card and `tools/list` pick it up from the same list.
- `auth.md`, the `timewarp-identity` skill (and its `index.json` digest), and `llms.txt` describe the proof header and key custody.

## Acceptance criteria

- [x] A bound token used without a proof, with a proof from another key, or with a replayed proof returns 401.
- [x] `agent-identity-cli` performs register, token, and an authenticated call end to end with a bound token.
- [x] On a platform with a keychain the CLI stores the key there; the file fallback is tested.
- [x] `tools/list` and the server card list `agent_authentication`; calling it returns the register, token, skill, `auth.md`, and OpenAPI URLs as absolute links and describes the proof header.
- [x] Tests cover issuance binding, proof validation, replay, and clock skew; `./bin/dev build`, targeted tests, `dev lint-skills`, `dev template-smoke` green.

## Results

Issued agent tokens are bound to the proving key immediately (RFC 9449 DPoP: `DPoP` header, `ath`, JWK thumbprint on the opaque grant). Web and api bearer handlers reject a missing, stale, replayed, or mismatched proof with 401 and `WWW-Authenticate: DPoP error="invalid_dpop_proof" algs="ES256"`. `tools/agent-identity-cli` signs those proofs and prefers the OS keychain (Windows CNG non-exportable, macOS Keychain, Linux Secret Service), falling back to `~/.config/timewarp/agent-identity/default.pem` at 0600 with a warning. MCP `tools/list` and the server card include hand-written `agent_authentication` with absolute ceremony URLs and the proof rule. `auth.md`, `llms.txt`, and the `timewarp-identity` skill (digest updated) describe DPoP and key custody.

Gates (run once on this tree):

- `./bin/dev build` — PASS, 0 errors, 0 warnings (earlier runs failed on TW0007/TWA0023/IDE/RCS naming; identifiers and usings fixed, rerun green).
- `./bin/dev test --no-build <files>` — PASS after one runfile compile fix:
  - `tests/libraries/timewarp-identity-tests/tokens/dpop-proof-tests.cs` — passed (not a standalone runfile; project-filtered)
  - `tests/libraries/timewarp-identity-tests/tokens/in-memory-agent-token-store-tests.cs` — passed (Issue_And_Validate, Expiry, CapEviction; not a standalone runfile)
  - `tests/tools/agent-identity-cli-tests/agent-key-custody-tests.cs` — passed (file fallback 0600 and fake OS store; not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/identity/agent-protected-endpoint-tests.cs` — passed (missing/wrong-key/replay DPoP → 401; not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/identity/agent-token-tests.cs` — passed (not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/identity/agent-identity-client-round-trip-tests.cs` — passed (not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/identity/credential-add-tests.cs` — passed (not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/identity/credential-list-tests.cs` — passed (not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/identity/credential-rename-tests.cs` — passed (not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/identity/credential-revoke-tests.cs` — passed (not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/program-104-sunny-paths-tests.cs` — passed (not a standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/features/feedback/admin-feedback-authorization-agent-tests.cs` — passed (not a standalone runfile)
  - `source/container-apps/api/features/agent-bearer-sample/get-agent-bearer-identity/get-agent-bearer-identity-tests.cs` — passed (standalone runfile)
  - `source/container-apps/web/features/metered-capability/invoke-metered-capability/invoke-metered-capability-tests.cs` — first run FAILED (IDE0007/CA2000); after ToAgentKeyPair PEM copy, rerun passed (standalone runfile)
  - `source/container-apps/web/platform/agent-discovery/mcp-endpoint-tests.cs` — passed (standalone runfile)
  - `source/container-apps/web/platform/agent-discovery/markdown-content-negotiation-tests.cs` — passed (standalone runfile)
  - `tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs` — first run FAILED (server card still expected 3 tools); after count 4 + `agent_authentication` in llms, rebuild+rerun passed (not a standalone runfile)
- `./bin/dev deps check` — not run; no package reference changed.
- `./bin/dev lint-skills` — PASS, 17 skills linted.
- `./bin/dev template-smoke` — first run FAILED (rebrand hit `TIMEWARP_AGENT_KEY_CUSTODY` in the packed skill); after dropping that env-var name from SKILL.md, SUCCEEDED (SmokeDefault; Rebrand smoke 23 files).

### How to validate

Smoke: `./bin/dev test tests/libraries/timewarp-identity-tests/tokens/dpop-proof-tests.cs tests/container-apps/web/web-server-integration-tests/features/identity/agent-protected-endpoint-tests.cs tests/tools/agent-identity-cli-tests/agent-key-custody-tests.cs source/container-apps/web/platform/agent-discovery/mcp-endpoint-tests.cs`

Expect: all pass. DPoP unit tests cover happy path, missing proof, wrong key, replay, stale iat, clock skew, method mismatch, and ath. Agent protected endpoint returns 401 without DPoP, with another key's proof, and on a replayed jti. Custody tests write a 0600 PEM when the OS store is unavailable and skip the file when a fake keychain is available. MCP `tools/list` names `agent_authentication`; calling it returns absolute register, token, skill, `auth.md`, and OpenAPI URLs plus the DPoP rule.

## Session

- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high), session 80d65da2-fc78-4d44-b848-a332037499fd, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-12T00:24:59Z
