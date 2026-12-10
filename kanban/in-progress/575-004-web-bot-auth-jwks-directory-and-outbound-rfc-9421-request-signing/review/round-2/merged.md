# Round 2 — merged findings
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
- File: source/container-apps/web/platform/web-bot-auth/web-bot-auth-directory-server.cs:53
- Description: Directory signed `"@authority";req` with `SiteMetadata:BaseUrl` instead of the requested authority.
- Source: general (round 1)
- Disposition notes: Re-verified in round 2. Signs `HttpAppBaseUrlAccessor.GetRequestOrigin`; test verifies over the forwarded host and not the internal host; `Vary` covers the forwarded headers.

### M2 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/platform/web-bot-auth/web-bot-auth-signing-handler-server.cs:64
- Description: Outbound `Signature-Agent` could come from a forgeable inbound Host.
- Source: general (round 1)
- Disposition notes: Re-verified in round 2. `AgentOrigin`, then `SiteMetadata:BaseUrl`, then the request origin only in Development and Testing; Production with neither throws before send. Three tests cover the orders.

### M3 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/platform/web-bot-auth/web-bot-auth-options-server.cs:11
- Description: Custom `KeyId` replaced the RFC 7638 thumbprint.
- Source: general (round 1)
- Disposition notes: Re-verified in round 2. Setting, validator rule, and factory parameters removed; `KeyId => Thumbprint`; no stale callers (`rg`).

### M4 — Severity: nit — Status: fixed
- File: tests/container-apps/web/web-server-integration-tests/web-bot-auth-directory-http-tests.cs:28
- Description: No matrix template-smoke recorded for the new `#if(api)` region.
- Source: general (round 1)
- Disposition notes: Re-verified in round 2. `SmokeNoApi` and `SmokeWebOnly` recorded SUCCEEDED; unrun variants named; CI nightly runs the full matrix.

No new findings in the round-2 delta.

## Duplicates / conflicts

- None. One reviewer.

## Evidence

No screenshots were listed for this review and the delta changes no page, Razor, CSS, or script file, so no screenshot was viewed.
