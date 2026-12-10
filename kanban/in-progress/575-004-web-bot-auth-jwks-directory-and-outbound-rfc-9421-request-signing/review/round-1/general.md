# Round 1 — general
**Date:** 2026-12-10
**Scope reviewed:** branch vs `master` (all 25 files). The 8 files under `source/container-apps/web/platform/web-bot-auth/` read in full, plus wiring (`program.cs`, `web-server-settings.cs`, `web-server.csproj`, `global-usings.cs`, `Directory.Packages.props`), discovery docs (`llms.txt`, `host-discovery/SKILL.md`, `index.json`), `skills/tw-deploy/`, and the three test files. Call sites read: `LinkPreview.ResolveOrigin`, `HttpAppBaseUrlAccessor.GetRequestOrigin`, and the trust notes in `http-request-host-accessor-server.cs`.

## Summary

The change adds an Ed25519 key (BouncyCastle), a public-only JWKS directory whose response is signed per the Cloudflare directory profile, and an opt-in RFC 9421 `DelegatingHandler`. The parsing, `d`-never-serialized split, startup validation, 402/503 handling, and the outbound signature base are correct and well tested (RFC 8032 and RFC 7638 vectors, round trip, handler headers, hosted directory). The record covers build, the four test files, lint-skills, and default template-smoke. Main defect: the directory signs `"@authority";req` with the configured `SiteMetadata` base URL, not the authority the verifier requested, so verification fails whenever those differ. Secondary themes are the origin trust model for the outbound `Signature-Agent` and the custom `KeyId` escape hatch.

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/platform/web-bot-auth/web-bot-auth-directory-server.cs:51
- Description: The directory response signs `"@authority";req` with `AuthorityOf(originUri)`, where `originUri` comes from `LinkPreview.ResolveOrigin`. That method returns `SiteMetadata.BaseUrlUri` whenever it is configured and only falls back to the request. RFC 9421 defines `@authority;req` as the authority of the request's target URI, which the verifier computes from the URL it fetched. The verifier fetches the directory at the `Signature-Agent` origin, which the handler takes from `WebBotAuthOptions:AgentOrigin` — a separate setting. When `AgentOrigin`'s host differs from the `SiteMetadata` base URL's host (for example `agent.example` vs `www.example`, or an apex vs `www.` split, or the ACA default FQDN vs a custom domain), the directory signature covers the wrong authority and Cloudflare-style verification fails, so the key is not used. Every test passes `new SiteMetadata()` (no base URL), so no test covers the configured-base-URL case.
- Suggestion: Sign the request's own public authority (the forwarded-aware `PublicRequestOrigin` / `HttpAppBaseUrlAccessor.GetRequestOrigin(httpContext.Request)`), not the configured canonical origin. Keep 400 only when the request yields no host. Add a unit test that renders the directory with a `SiteMetadata` base URL on a different host than the request and verifies the signature against the request host.
- Status: open

### Issue 2 — Severity: suggestion
- File: source/container-apps/web/platform/web-bot-auth/web-bot-auth-signature-server.cs:58
- Description: With no `AgentOrigin` and no `SiteMetadata` base URL, `ResolveAgentOrigin` falls back to `LinkPreview.ResolveOrigin(..., httpContext.Request)`, which honours a client-supplied `X-Forwarded-Host` (and `Host`) when web-server is directly reachable. The repo's trust note (`http-request-host-accessor-server.cs:31-43`, `http-app-base-url-accessor-server.cs:21-23`) accepts that only because "a forged value only changes the absolute URLs in the response sent back to that requester". Here the forged value becomes the `Signature-Agent` on an outbound request to a third party, signed with this app's key. A requester can make this app's signed traffic name the requester's origin; since the public key is public, they can republish it under their own directory and have verifiers attribute the app's calls to them. The task allows a request-origin fallback, and the deploy reference says to set `AgentOrigin` in production, so this is not a spec violation, but the fallback breaks the stated trust invariant.
- Suggestion: Outside Development and Testing, do not fall back to the inbound request: require `AgentOrigin` (or the configured `SiteMetadata` base URL) and throw before send otherwise. Or, at minimum, record in the handler Design region that the request fallback is a forgeable selector and why that is acceptable.
- Status: open

### Issue 3 — Severity: suggestion
- File: source/container-apps/web/platform/web-bot-auth/web-bot-auth-options-validator-server.cs:35
- Description: `WebBotAuthOptions:KeyId` accepts any printable ASCII string, and that string becomes both the JWK `kid` and the signature `keyid`. The Web Bot Auth architecture draft and Cloudflare's verifier treat `keyid` as the base64url RFC 7638 JWK SHA-256 thumbprint, and the task's requirement 1 equates the key identifier with that thumbprint (`kid` / RFC 7638 JWK thumbprint). A custom value is consistent between directory and signature, but a verifier that recomputes the thumbprint will not match it. The deploy reference presents a custom id as safe as long as both places agree.
- Suggestion: Either drop `KeyId` and always use the thumbprint, or have the validator reject a `KeyId` that is not the thumbprint of the configured key. Update the options Design region and `skills/tw-deploy/references/web-bot-auth.md` to match.
- Status: open

### Issue 4 — Severity: nit
- File: tests/container-apps/web/web-server-integration-tests/web-bot-auth-directory-http-tests.cs:28
- Description: The new test file adds an `#if(api)` / `#else` region. AGENTS.md asks for `dev template-smoke --matrix` when `#if flag` regions change. The record lists only the default-variant `template-smoke`. The region copies the existing pattern in the sibling integration tests, and CI runs the flag-off matrix nightly, so the risk is low.
- Suggestion: Run `./bin/dev template-smoke --matrix` on the fix pass and record it in `## Results`, or record why the default variant is enough.
- Status: open

## Checks run

- `sha256sum source/container-apps/web/projects/web-spa/wwwroot/.well-known/agent-skills/host-discovery/SKILL.md` — one targeted check that the `index.json` digest matches the edited skill (requirement 4). Result `c98c840d…30f6` matches `index.json`. No issue.
- No build, test run, audit, or hook was run.
