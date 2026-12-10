# Web Bot Auth JWKS directory and outbound RFC 9421 request signing

## Description

Implement **Web Bot Auth** (IETF WebBotAuth / RFC 9421 HTTP Message Signatures) in the `timewarp-architecture` template so generated apps can cryptographically identify themselves when making outbound agent/webhook requests and publish their public verification keys at `/.well-known/http-message-signatures-directory`.

## Propagation

likely

## Parent

575

## Depends on

- 575-001

## Requirements

1. **Signing key management & configuration:**
   - Add strongly typed options (`WebBotAuthOptions`) for an Ed25519 signing key (PEM/JWK via configuration/user secrets, never committed to source control) and key identifier (`kid` / RFC 7638 JWK thumbprint).
   - In `Development` (or when configured for local template runs), generate an ephemeral in-memory Ed25519 keypair when no key is configured so `/.well-known/http-message-signatures-directory` works cleanly out of the box without shipping static private keys. Document production key provisioning clearly (e.g., `skills/tw-deploy/` or Design region).
2. **JWKS directory endpoint (`GET /.well-known/http-message-signatures-directory`):**
   - Serve anonymous `GET /.well-known/http-message-signatures-directory` returning HTTP `200`, `Content-Type: application/http-message-signatures-directory+json` (or `application/json` per IETF WebBotAuth draft / scanner compatibility — verify scanner accepts `application/http-message-signatures-directory+json` or `application/json`), and never HTTP `402`.
   - Return a valid JWKS document (`{ "keys": [ ... ] }`) containing at least one public Ed25519 JWK (`kty: "OKP"`, `crv: "Ed25519"`, `x`, `kid`, `use: "sig"`, `alg: "EdDSA"`). Never emit private key parameter `d`.
3. **Outbound RFC 9421 request signing handler:**
   - Implement an `HttpClient` `DelegatingHandler` (`WebBotAuthSigningHandler`) that signs outbound HTTP requests with:
     - `Signature-Agent`: `"https://<configured-or-request-origin>"`
     - `Signature-Input`: RFC 9421 covered components (`@authority`, `signature-agent`), `created`, `expires`, `keyid`, `alg="ed25519"`, `tag="web-bot-auth"`
     - `Signature`: Ed25519 signature bytes encoded as RFC 8941 byte sequence
   - Register the handler in DI so any outbound agent/webhook `HttpClient` in a generated app can opt in with one extension call (e.g., `.AddWebBotAuthSigning()`).
4. **OpenAPI exclusions, discovery docs, and tests:**
   - Add `/.well-known/http-message-signatures-directory` to `web-server-open-api-excluded-routes.cs`, `llms.txt`, `host-discovery/SKILL.md` (+ updated `sha256` digest in `/.well-known/agent-skills/index.json`).
   - Add unit tests verifying RFC 9421 signing + Ed25519 verification round-trip using the published JWK, and confirming private key material (`d`) is never serialized.
   - Extend the agent-readiness integration test suite from `575-001` to assert `/.well-known/http-message-signatures-directory` returns HTTP `200` and a valid public-only JWKS.

## Checklist

- [ ] Add `WebBotAuthOptions` and Ed25519 key provider (config key + safe Development ephemeral fallback)
- [ ] Map `GET /.well-known/http-message-signatures-directory` returning public-only JWKS
- [ ] Implement `WebBotAuthSigningHandler` (RFC 9421 `Signature-Agent`, `Signature-Input`, `Signature`) and DI extension
- [ ] Update `web-server-open-api-excluded-routes.cs`, `llms.txt`, `host-discovery/SKILL.md`, and `index.json` digest
- [ ] Add signing/verification round-trip unit tests and extend agent-readiness integration tests
- [ ] Gates: `./bin/dev build` (0 warnings/0 errors), targeted `./bin/dev test`, `./bin/dev template-smoke`, `ganda repo audit`

## Notes

- Scanner validation criteria: `checks.botAccessControl.webBotAuth.status == "pass"`.
- Reference: IETF WebBotAuth WG (`https://datatracker.ietf.org/wg/webbotauth/about/`) and Cloudflare Web Bot Auth docs (`https://developers.cloudflare.com/bots/reference/bot-verification/web-bot-auth/`).

## Session

- Created: 635345 (2026-12-06)
