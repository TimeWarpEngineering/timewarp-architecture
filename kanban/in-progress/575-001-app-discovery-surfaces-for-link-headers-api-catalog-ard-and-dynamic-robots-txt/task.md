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

## Goal (implementer restatement)

Make the web-server pass the three app-side isitagentready discovery checks it fails today
(Link headers, API Catalog, ARD) and make robots.txt carry absolute discovery URLs.

Acceptance criteria as I read them:

- `GET /` (HTML and `Accept: text/markdown`) carries RFC 8288 `Link` headers for
  `api-catalog`, `service-desc` (OpenAPI), `service-doc` (llms.txt), and `describedby`
  (Agent Skills index).
- `GET /.well-known/api-catalog` is anonymous, 200, `application/linkset+json`, and is an RFC 9727
  linkset anchored at `<origin>/api` with service-desc, two service-doc links, and status. Every
  href is absolute and built from the request origin (forwarded headers honored), never a fixed host.
- `GET /.well-known/ai-catalog.json` is anonymous, 200, `application/json`,
  `Access-Control-Allow-Origin: *`, with `specVersion`, `host` (brand name, `did:web:<host>`), and
  entries only for live surfaces (OpenAPI, Agent Skills index, A2A card, WebMCP catalog), each with
  one of url/data and 2-5 representative queries. No `/mcp` entry. The HTML head links it with
  `rel="ai-catalog"`.
- `GET /robots.txt` is generated per request: same 12 AI bot groups plus `*` (13 Content-Signal
  lines), with absolute `Sitemap:` and `Agentmap:` lines.
- sitemap.xml lists the two new well-known paths; llms.txt and the host-discovery skill describe
  them (skill digest in index.json updated); the new routes are OpenAPI exclusions so the route
  coverage test stays green.
- A web-server integration suite fetches every discovery surface and asserts status, content type,
  Link headers, CORS, RFC 9727 / ARD fields, skill digests against served bytes, and no hardcoded
  `arch.timewarp.work`.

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
