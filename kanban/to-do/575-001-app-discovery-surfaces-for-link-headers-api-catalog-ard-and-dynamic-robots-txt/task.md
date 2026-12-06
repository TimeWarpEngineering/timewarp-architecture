# App discovery surfaces for Link headers API Catalog ARD and dynamic robots txt

## Description

Implement the three app-side scored `isitagentready.com` discovery checks missing from `timewarp-architecture` — HTTP `Link` response headers (RFC 8288), API Catalog (`/.well-known/api-catalog`, RFC 9727), and ARD (`/.well-known/ai-catalog.json`) — plus dynamic `robots.txt` with an absolute `Sitemap:` directive and an in-repo agent-readiness integration test suite. Together with `575-002` (DNS-AID), this raises `arch.timewarp.work`'s headline score from **67** to **100**.

## Propagation

likely

## Parent

575

## Requirements

1. **HTTP `Link` response headers (RFC 8288 / RFC 9727 §3):**
   - Add middleware in `source/container-apps/web/platform/agent-discovery/` (wired in `source/container-apps/web/projects/web-server/program.cs`) emitting `Link` headers on `/` (both `text/html` and `Accept: text/markdown` responses):
     - `</.well-known/api-catalog>; rel="api-catalog"`
     - `</openapi/v1.json>; rel="service-desc"; type="application/openapi+json"`
     - `</llms.txt>; rel="service-doc"; type="text/markdown"`
     - `</.well-known/agent-skills/index.json>; rel="describedby"; type="application/json"`
2. **API Catalog (`GET /.well-known/api-catalog`, RFC 9727):**
   - Serve anonymous `GET /.well-known/api-catalog` returning HTTP `200`, `Content-Type: application/linkset+json`, and never HTTP `402`.
   - Build absolute URLs dynamically from the incoming request origin (`Scheme://Host`, honoring forwarded headers; never hardcode `arch.timewarp.work`).
   - Emit a valid RFC 9727 `linkset` array with an entry anchored at `<origin>/api` linking:
     - `service-desc` → `<origin>/openapi/v1.json` (`type: "application/openapi+json"`)
     - `service-doc` → `<origin>/scalar/v1` (`type: "text/html"`) and `<origin>/llms.txt` (`type: "text/markdown"`)
     - `status` → `<origin>/api/health` (`type: "text/plain"`)
3. **ARD — Agentic Resource Discovery (`GET /.well-known/ai-catalog.json`):**
   - Serve anonymous `GET /.well-known/ai-catalog.json` returning HTTP `200`, `Content-Type: application/json`, `Access-Control-Allow-Origin: *`, and never HTTP `402`.
   - Dynamically populate:
     - `specVersion`: `"1.0"`
     - `host`: `{ "displayName": "<BrandOptions name>", "identifier": "did:web:<host>" }`
     - `entries`: non-empty array where each entry has `identifier` (`urn:air:<fqdn>:<namespace>:<name>`), `displayName`, IANA `type`, **exactly one** of `url` or `data`, and 2–5 `representativeQueries`.
   - **Honesty rule:** Include only genuinely live capabilities — OpenAPI REST surface (`/openapi/v1.json`), Agent Skills index (`/.well-known/agent-skills/index.json`), A2A Agent Card (`/.well-known/agent-card.json`), and WebMCP discovery catalog (`/.well-known/webmcp.json`). Omit `/mcp` while `server-card.json` is a stub (`575-006` adds `/mcp` once live).
   - Emit `<link rel="ai-catalog" href="/.well-known/ai-catalog.json">` in the HTML `<head>` (`App.razor` / `LinkPreviewMeta.razor`).
4. **Dynamic `robots.txt` with absolute `Sitemap:` and `Agentmap:`:**
   - Replace or augment static `web-spa/wwwroot/robots.txt` so `GET /robots.txt` resolves absolute `Sitemap: <origin>/sitemap.xml` and `Agentmap: <origin>/.well-known/ai-catalog.json` from request origin while preserving all 12 AI bot `User-agent` rules and 13 `Content-Signal` directives (`ai-train=yes, search=yes, ai-input=yes`).
   - Add `/.well-known/api-catalog` and `/.well-known/ai-catalog.json` to `sitemap.xml`.
5. **OpenAPI coverage & discovery docs:**
   - Add `/.well-known/api-catalog` and `/.well-known/ai-catalog.json` to `source/container-apps/web/projects/web-server/web-server-open-api-excluded-routes.cs` so `open-api-discovery-coverage-tests.cs` stays green.
   - Update `web-spa/wwwroot/llms.txt` and `web-spa/wwwroot/.well-known/agent-skills/host-discovery/SKILL.md` (and update its `sha256` digest in `/.well-known/agent-skills/index.json`).
6. **In-repo agent-readiness integration test suite:**
   - Add an integration test suite under `tests/container-apps/web/web-server-integration-tests/` that fetches `/` (HTML + `Accept: text/markdown`), `/robots.txt`, `/sitemap.xml`, `/llms.txt`, `/auth.md`, `/.well-known/api-catalog`, `/.well-known/ai-catalog.json`, `/.well-known/mcp/server-card.json`, `/.well-known/agent-card.json`, `/.well-known/agent-skills/index.json` (verifying every listed skill's `sha256` digest against served bytes), and `/.well-known/webmcp.json`.
   - Assert status codes, content types, `Link` headers, `Access-Control-Allow-Origin: *`, RFC 9727 / ARD required fields, and absence of hardcoded `arch.timewarp.work` literals.

## Checklist

- [ ] Add `Link` response header middleware in `source/container-apps/web/platform/agent-discovery/`
- [ ] Add dynamic `GET /.well-known/api-catalog` (`application/linkset+json`)
- [ ] Add dynamic `GET /.well-known/ai-catalog.json` (`Access-Control-Allow-Origin: *`) and HTML `<link rel="ai-catalog">`
- [ ] Serve dynamic `GET /robots.txt` with absolute `Sitemap:` and `Agentmap:` URLs
- [ ] Update `sitemap.xml`, `llms.txt`, `host-discovery/SKILL.md` (+ `index.json` sha256 digest), and `web-server-open-api-excluded-routes.cs`
- [ ] Add in-repo agent-readiness integration test suite (including skill digest verification)
- [ ] Gates: `./bin/dev build` (0 warnings/0 errors), targeted `./bin/dev test`, `./bin/dev template-smoke`, `ganda repo audit`

## Notes

- Scanner validation criteria from Cloudflare `isitagentready.com` skills:
  - `checks.discoverability.linkHeaders.status == "pass"`
  - `checks.discovery.apiCatalog.status == "pass"`
  - `checks.discovery.ard.status == "pass"`
- Respect `#if` template preprocessor flags (TWA0008 / TWA0010) and C# comment rules (TWA0004 / TWA0053 / TWA0054).

## Session

- Created: 635345 (2026-12-06)
