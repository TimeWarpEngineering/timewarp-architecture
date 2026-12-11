# Bind agent tokens to the agent key and keep the key in the OS keychain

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

- [ ] A bound token used without a proof, with a proof from another key, or with a replayed proof returns 401.
- [ ] `agent-identity-cli` performs register, token, and an authenticated call end to end with a bound token.
- [ ] On a platform with a keychain the CLI stores the key there; the file fallback is tested.
- [ ] `tools/list` and the server card list `agent_authentication`; calling it returns the register, token, skill, `auth.md`, and OpenAPI URLs as absolute links and describes the proof header.
- [ ] Tests cover issuance binding, proof validation, replay, and clock skew; `./bin/dev build`, targeted tests, `dev lint-skills`, `dev template-smoke` green.
