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

- [x] Add `WebBotAuthOptions` and Ed25519 key provider (config key + safe Development ephemeral fallback)
- [x] Map `GET /.well-known/http-message-signatures-directory` returning public-only JWKS
- [x] Implement `WebBotAuthSigningHandler` (RFC 9421 `Signature-Agent`, `Signature-Input`, `Signature`) and DI extension
- [x] Update `web-server-open-api-excluded-routes.cs`, `llms.txt`, `host-discovery/SKILL.md`, and `index.json` digest
- [x] Add signing/verification round-trip unit tests and extend agent-readiness integration tests
- [x] Gates on this pass: `./bin/dev build` (0 warnings/0 errors), targeted `./bin/dev test`, `./bin/dev lint-skills`, `./bin/dev template-smoke`. `./bin/dev deps check` is not a dev verb. `ganda repo audit` is the host audit step.

## Notes

- Scanner validation criteria: `checks.botAccessControl.webBotAuth.status == "pass"`.
- Reference: IETF WebBotAuth WG (`https://datatracker.ietf.org/wg/webbotauth/about/`) and Cloudflare Web Bot Auth docs (`https://developers.cloudflare.com/bots/reference/bot-verification/web-bot-auth/`).

## Goal (implementer restatement)

A generated app should be able to prove who it is when it calls another host, and publish the public key a verifier needs. That is Web Bot Auth: an Ed25519 key, a public directory, and an RFC 9421 signature on outbound agent or webhook requests.

Acceptance criteria:

- `WebBotAuthOptions` takes one Ed25519 private key (unencrypted PKCS#8 PEM, a path to that PEM, or a private JWK) and an optional key id. Nothing in source control is a private key. Development and Testing, or `AllowEphemeralKey`, create one in-memory key for the process when no key is configured. Production with no key does not invent one. How to provision a real key is written in `skills/tw-deploy/references/web-bot-auth.md` (linked from `skills/tw-deploy/SKILL.md`) and in the options Design region.
- Anonymous `GET` and `HEAD /.well-known/http-message-signatures-directory` never return HTTP 402. With a key they return 200, `Content-Type: application/http-message-signatures-directory+json`, and a JWKS document with one public Ed25519 key (`kty` OKP, `crv` Ed25519, `x`, `kid`, `use` sig, `alg` EdDSA) and no private `d`. The response is also signed over `"@authority";req` with `tag="http-message-signatures-directory"`, which is what Cloudflare requires before it will use the key. With no key the status is 503.
- `WebBotAuthSigningHandler` adds `Signature-Agent` (the quoted https origin), `Signature-Input` (`@authority`, `signature-agent`, `created`, `expires`, `keyid`, `alg="ed25519"`, `tag="web-bot-auth"`), and `Signature` (Ed25519 bytes as an RFC 8941 byte sequence). `.AddWebBotAuthSigning()` is the opt-in. The built-in service-discovery clients are not signed. If the key or the origin is missing, the handler throws and does not send the request.
- The route is listed in `web-server-open-api-excluded-routes.cs`, `llms.txt`, and `host-discovery/SKILL.md`, and the skill's sha256 in `index.json` matches the served file.
- Tests sign a request, verify it with the published JWK, prove `d` is never serialized, and the agent-readiness host gets HTTP 200 with a public-only JWKS.

## Results

Generated apps publish one public Ed25519 JWK at `GET /.well-known/http-message-signatures-directory` and can sign outbound agent or webhook requests with RFC 9421 through `.AddWebBotAuthSigning()`. Development and Testing mint an in-memory key when none is configured, so the directory works with no secret in source. Production with no key returns 503 and the handler throws before send. The private parameter `d` is never serialized. Operator provisioning (PEM, path, or JWK, plus `KeyId` and `AgentOrigin`) is in `skills/tw-deploy/references/web-bot-auth.md`, linked from `skills/tw-deploy/SKILL.md`, because that skill is already at the 500-line lint cap. The built-in service-discovery clients stay unsigned.

### How to validate

Smoke: start the app in Development with no `WebBotAuthOptions` key and `GET /.well-known/http-message-signatures-directory`. Then set one Ed25519 PKCS#8 PEM with the user-secrets command in `skills/tw-deploy/references/web-bot-auth.md` and send a request through an `HttpClient` that calls `.AddWebBotAuthSigning()`.

Expect:

- The directory returns HTTP 200, a `Content-Type` starting with `application/http-message-signatures-directory+json`, and a JWKS `keys` array with one key (`kty` OKP, `crv` Ed25519, `x`, `kid`, `use` sig, `alg` EdDSA) and no `d`. The response carries `Signature-Input` and `Signature` and does not carry `Signature-Agent`.
- With no key and the environment set to Production, the same GET returns 503 `Web Bot Auth has no signing key.` and not 402.
- A signed outbound request has `Signature-Agent`, `Signature-Input` (`@authority`, `signature-agent`, `created`, `expires`, `keyid`, `alg="ed25519"`, `tag="web-bot-auth"`), and `Signature`. Verifying with the directory public key succeeds.
- The built-in service-discovery clients send no signature headers.

Gates:

- `./bin/dev build`: PASS, 0 warnings, 0 errors (`artifacts/dev-logs/build.log`).
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/web-bot-auth-signing-tests.cs tests/container-apps/web/web-server-integration-tests/web-bot-auth-directory-http-tests.cs tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs tests/container-apps/web/web-server-integration-tests/open-api-served-route-coverage-tests.cs`: PASS, 4 files, 0 failed (`artifacts/dev-logs/test.log`).
- `tests/container-apps/web/web-server-integration-tests/web-bot-auth-signing-tests.cs`: PASS, 14 (`WebBotAuthSigning_.RoundTrip_`). Not a standalone Jaribu runfile. CI runs it with the integration project.
- `tests/container-apps/web/web-server-integration-tests/web-bot-auth-directory-http-tests.cs`: PASS, 1 (`WebBotAuthDirectoryHttp_.SignedDirectory_`). Not a standalone Jaribu runfile. CI runs it with the integration project.
- `tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs`: PASS, 21 (`AgentReadiness_.WebServer_Given_`). Not a standalone Jaribu runfile. CI runs it with the integration project.
- `tests/container-apps/web/web-server-integration-tests/open-api-served-route-coverage-tests.cs`: PASS, 3 (`OpenApiDiscoveryCoverage_.WebServer_Given_`). Not a standalone Jaribu runfile. CI runs it with the integration project.
- `./bin/dev deps check`: not a verb in this dev CLI. `BouncyCastle.Cryptography` 2.7.0 was added in `Directory.Packages.props` and `web-server.csproj`.
- `./bin/dev lint-skills`: PASS, 17 skills, including `tw-deploy`.
- `./bin/dev template-smoke`: PASS. SmokeDefault built with 0 warnings and 0 errors, and the generated dev CLI build passed.
- `ganda repo audit`: not run on this pass. The host audit step audits the pushed head.

No page, Razor, CSS, or script file changed, so there is no screenshot.

## Session

- Created: 635345 (2026-12-06)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25da4-e981-79c1-a4fa-601fad974ef5, max-turns 500, Done — 2026-12-10T02:54:43Z
