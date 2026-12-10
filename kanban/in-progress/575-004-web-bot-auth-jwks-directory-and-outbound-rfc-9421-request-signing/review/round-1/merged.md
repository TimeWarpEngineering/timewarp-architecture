# Round 1 — merged findings
**Date:** 2026-12-10
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/platform/web-bot-auth/web-bot-auth-directory-server.cs:51
- Description: The directory signs `"@authority";req` with the configured `SiteMetadata` base URL (via `LinkPreview.ResolveOrigin`), not the authority of the request the verifier sent. The verifier fetches the directory at the `Signature-Agent` origin (`WebBotAuthOptions:AgentOrigin`, a separate setting). When the two hosts differ, the directory signature does not verify and Cloudflare will not use the key. No test configures a base URL.
- Suggestion: Sign the request's own public authority (`HttpAppBaseUrlAccessor.GetRequestOrigin` / `PublicRequestOrigin`). Add a test with a `SiteMetadata` base URL on a different host from the request.
- Source: general
- Disposition notes: Fixed. `WebBotAuthDirectory.Render` no longer takes `SiteMetadata`. It signs the authority from `HttpAppBaseUrlAccessor.GetRequestOrigin` (first forwarded host, else Host). Test `Directory_Render_Should_Sign_The_Public_Authority_The_Verifier_Requested`: Host `web-server:8080` with `X-Forwarded-Host: agent.example` verifies over `agent.example` and not over the internal host. Render has no base-URL input, so a different `BaseUrl` host cannot change the signed authority.

### M2 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/platform/web-bot-auth/web-bot-auth-signature-server.cs:58
- Description: With no `AgentOrigin` and no base URL, outbound `Signature-Agent` comes from the inbound request's forgeable `Host` / `X-Forwarded-Host`. The repo's trust note accepts that selector only because a forged value goes back to the forger; here it goes to a third party in a request signed with this app's key.
- Suggestion: Outside Development and Testing, require `AgentOrigin` (or the configured base URL) and throw before send; or record the trade-off in the handler Design region.
- Source: general
- Disposition notes: Fixed. `ResolveAgentOrigin` takes `allowRequestOrigin`. The handler (which now takes `IHostEnvironment`) passes true only in Development and Testing. Order: `AgentOrigin`, then `SiteMetadata:BaseUrl`, then the request origin only when that is allowed. Otherwise the handler throws before send. Tests: `Handler_In_Production_Should_Not_Take_Signature_Agent_From_The_Inbound_Host`, `Handler_In_Production_Should_Use_The_Site_Base_Url_When_AgentOrigin_Is_Unset`, `Handler_In_Development_May_Use_The_Inbound_Origin`. Design regions and `skills/tw-deploy/references/web-bot-auth.md` are updated.

### M3 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/platform/web-bot-auth/web-bot-auth-options-validator-server.cs:35
- Description: A custom `KeyId` replaces the RFC 7638 thumbprint in both `kid` and `keyid`. The Web Bot Auth profile and task requirement 1 treat the key id as the thumbprint, so a verifier that recomputes it will not match.
- Suggestion: Drop `KeyId`, or reject a value that is not the configured key's thumbprint. Update the Design region and `skills/tw-deploy/references/web-bot-auth.md`.
- Source: general
- Disposition notes: Fixed. `KeyId` is removed from `WebBotAuthOptions`, from the validator, and from the key factories. `WebBotAuthKey.KeyId` is the thumbprint. The Design regions and `skills/tw-deploy/references/web-bot-auth.md` are updated.

### M4 — Severity: nit — Status: fixed
- File: tests/container-apps/web/web-server-integration-tests/web-bot-auth-directory-http-tests.cs:28
- Description: New `#if(api)` region; the record has only default-variant `template-smoke`, while AGENTS.md asks for `--matrix` on `#if` changes.
- Suggestion: Run `./bin/dev template-smoke --matrix` on the fix pass and record it, or record why default is enough.
- Source: general
- Disposition notes: Fixed. `template-smoke --matrix`: SmokeDefault and SmokeNoPostgres OK, then the 10-minute command cap. SmokeNoApi and SmokeWebOnly (the `api` off variants that cover the new `#if(api)`) were run with `--variant` and both SUCCEEDED. Recorded in task Results.

## Duplicates / conflicts

- None. One reviewer.

## Verified without findings

- Requirement 2: anonymous GET/HEAD, 200, `application/http-message-signatures-directory+json`, public-only JWK (`kty`, `crv`, `x`, `kid`, `use`, `alg`), no `d` (separate `WebBotAuthPublicJwk` type), never 402; 503 when no key.
- Requirement 3: `Signature-Agent`, `Signature-Input` (`@authority`, `signature-agent`, `created`, `expires`, `keyid`, `alg="ed25519"`, `tag="web-bot-auth"`), RFC 8941 byte-sequence `Signature`; signature base format per RFC 9421 section 2.5; `.AddWebBotAuthSigning()` opt-in; throws before send on missing key, origin, or relative URI.
- Requirement 4: OpenAPI exclusion, `llms.txt`, `host-discovery/SKILL.md`; `index.json` digest matches the served skill (checked with `sha256sum`); readiness HEAD path and hosted signed-directory test.
- Recorded gates: build 0/0, four targeted test files, lint-skills, default template-smoke. No product page changed.
- Goal restatement matches the task; no misread.

## Evidence

No screenshots were listed for this review and no page, Razor, CSS, or script file changed, so no screenshot was viewed.
