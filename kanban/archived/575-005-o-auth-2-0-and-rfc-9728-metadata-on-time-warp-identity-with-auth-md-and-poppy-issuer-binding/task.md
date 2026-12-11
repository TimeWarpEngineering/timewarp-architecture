# OAuth 2.0 and RFC 9728 metadata on TimeWarp Identity with Auth md and Poppy issuer binding

## Description

Add an honest, standards-compliant OAuth 2.0 discovery and Protected Resource Metadata layer on top of `TimeWarp.Identity` so AI agents can programmatically discover authentication, registration, and token revocation via RFC 8414, RFC 9728, WorkOS `auth.md`, and Personal Agent Protocol (Poppy) issuer binding — also preparing the template for MCP OAuth 2.1.

## Propagation

likely

## Parent

575

## Depends on

- 575-003

## Requirements

1. **Honest OAuth 2.0 endpoints backing `TimeWarp.Identity`:**
   - Ensure every endpoint advertised in RFC 8414 metadata exists and works honestly:
     - `token_endpoint`: OAuth 2.0 token issuance endpoint (backing `TimeWarp.Identity` agent credentials / PoP bearer tokens alongside existing `/api/identity/agent/token`).
     - `revocation_endpoint`: RFC 7009 token revocation endpoint revoking issued agent bearer tokens.
     - `jwks_uri`: Public JSON Web Key Set endpoint for verifying server-issued JWTs / discovery keys.
     - `authorization_endpoint`: Passkey / browser authorization entrypoint consistent with `grant_types_supported` and `response_types_supported` declared in metadata.
2. **RFC 8414 Authorization Server Metadata (`GET /.well-known/oauth-authorization-server`):**
   - Serve anonymous `GET /.well-known/oauth-authorization-server` returning HTTP `200`, `Content-Type: application/json`, never HTTP `402`.
   - Dynamically derive `issuer` (`https://<host>`) and absolute endpoint URLs from request origin / configured public origin.
   - Include:
     - `issuer`, `authorization_endpoint`, `token_endpoint`, `revocation_endpoint`, `jwks_uri`
     - `grant_types_supported`, `response_types_supported`, `scopes_supported`
     - `agent_auth` block with `skill` (`<origin>/.well-known/agent-skills/timewarp-identity/SKILL.md`), `register_uri` (`<origin>/api/identity/agent/register`), and complete registration method metadata matching our real ECDSA P-256 public-key enrollment ceremony.
     - `poppy_domains`: `["<host-without-www>"]` so Poppy issuer validation succeeds.
3. **RFC 9728 OAuth Protected Resource Metadata (`GET /.well-known/oauth-protected-resource`):**
   - Serve anonymous `GET /.well-known/oauth-protected-resource` returning HTTP `200`, `Content-Type: application/json`, never HTTP `402`.
   - Include `resource` (`<origin>`), `authorization_servers` (`["<origin>"]`, exact match to RFC 8414 `issuer`), `scopes_supported` (matching real `TimeWarp.Identity` scopes), and `bearer_methods_supported: ["header"]`.
   - On `401 Unauthorized` responses from bearer-protected API routes, emit `WWW-Authenticate: Bearer resource_metadata="<origin>/.well-known/oauth-protected-resource"`.
4. **Update `auth.md` and upgrade `/.well-known/poppy.json`:**
   - Update `web-spa/wwwroot/auth.md` to reflect the live RFC 8414 / RFC 9728 / `agent_auth` discovery endpoints while keeping the honest passkey + ECDSA P-256 agent-key story (no email/password form).
   - Upgrade `/.well-known/poppy.json` (introduced in `575-003`) to declare `auth.issuer` matching the RFC 8414 `issuer` and live API entries, so `personalAgentProtocol` passes with `details.issuerValidation == "verified"`.
5. **OpenAPI exclusions, discovery docs, and tests:**
   - Update `web-server-open-api-excluded-routes.cs`, `llms.txt`, `sitemap.xml`, `host-discovery/SKILL.md`, and `timewarp-identity/SKILL.md` (+ updated `sha256` digests in `/.well-known/agent-skills/index.json`).
   - Add unit + integration tests covering RFC 8414, RFC 9728, `WWW-Authenticate` `resource_metadata` on `401`, token revocation, Poppy issuer match, and the agent-readiness test suite.

## Checklist

- [ ] Implement real backing endpoints (`revocation_endpoint`, `jwks_uri`, and OAuth-compatible `token_endpoint` / `authorization_endpoint` alignment) on `TimeWarp.Identity`
- [ ] Map `GET /.well-known/oauth-authorization-server` (RFC 8414 + `agent_auth` + `poppy_domains`)
- [ ] Map `GET /.well-known/oauth-protected-resource` (RFC 9728) and `WWW-Authenticate` `resource_metadata` header on `401`
- [ ] Update `auth.md` and upgrade `/.well-known/poppy.json` to issuer-bound discovery
- [ ] Update `web-server-open-api-excluded-routes.cs`, `llms.txt`, `sitemap.xml`, skills, and `index.json` digests
- [ ] Add unit + integration tests and extend agent-readiness integration tests
- [ ] Gates: `./bin/dev build` (0 warnings/0 errors), targeted `./bin/dev test`, `./bin/dev template-smoke`, `ganda repo audit`

## Notes

- Scanner validation criteria:
  - `checks.discovery.oauthDiscovery.status == "pass"`
  - `checks.discovery.oauthProtectedResource.status == "pass"`
  - `checks.discovery.authMd.status == "pass"`
  - `checks.discovery.personalAgentProtocol.status == "pass"` with `details.issuerValidation == "verified"`
- Never advertise grant types, endpoints, or identity assertion types (e.g., ID-JAG or verified-email) that `TimeWarp.Identity` does not genuinely implement.

## Session

- Created: 635345 (2026-12-06)

## Declined (2026-12-11)

Archived: this site does not run an OAuth authorization server. Sign-in is a browser passkey for people and the ECDSA P-256 agent-key ceremony for agents (`auth.md`, `timewarp-identity` skill, `tools/agent-identity-cli`). An agent acts as itself with its own roles and scope grants, and may optionally link to a human who approves the link (`features/agent-links`); the link never delegates the human's authority, so OAuth's delegation job does not apply.

Reasons, from the discussion with Steven:

- Server-side surface is smaller without OAuth: a database leak yields public keys, not refresh tokens, client secrets, or auth codes; no redirect URIs, code interception, mix-up, PKCE downgrade, or consent phishing to defend.
- Client-side exposure is the same as OAuth for shell agents (a key file vs a refresh-token file), and a private key can be made non-exportable (TPM, Secure Enclave, OS keychain) where a refresh token cannot.
- MCP is the discovery and teaching channel. An agent with a shell does the ceremony and calls the public REST API (OpenAPI) directly; authenticated operations are not wrapped as MCP tools.
- Agents without a shell (chat-only connectors) are not a target audience; people who want chat use the in-app Ask feature.
- The isitagentready "Auth.md agent registration" / OAuth protected-resource checks are OPTIONAL and stay failing on purpose rather than advertising endpoints that do not exist.

Follow-ups filed instead: human-side revoke of an approved agent link, and key-bound agent tokens with keychain key custody. Task 602 is scoped to anonymous MCP tools plus a ceremony-explainer tool.
