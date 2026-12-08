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

- [x] Add `Link` response header middleware in `source/container-apps/web/platform/agent-discovery/`
- [x] Add dynamic `GET /.well-known/api-catalog` (`application/linkset+json`)
- [x] Add dynamic `GET /.well-known/ai-catalog.json` (`Access-Control-Allow-Origin: *`) and HTML `<link rel="ai-catalog">`
- [x] Serve dynamic `GET /robots.txt` with absolute `Sitemap:` and `Agentmap:` URLs
- [x] Update `sitemap.xml`, `llms.txt`, `host-discovery/SKILL.md` (+ `index.json` sha256 digest), and `web-server-open-api-excluded-routes.cs`
- [x] Add in-repo agent-readiness integration test suite (including skill digest verification)
- [x] Gates: `./bin/dev build` (0 warnings/0 errors), targeted `./bin/dev test`, `./bin/dev template-smoke` (`ganda repo audit` is the walk's host audit step)

## Results

The web-server now publishes the three app-side discovery surfaces the isitagentready scanner scores. `GET /` (HTML and the `Accept: text/markdown` twin) sends RFC 8288 `Link` headers for `api-catalog`, `service-desc` (OpenAPI), `service-doc` (llms.txt), `describedby` (Agent Skills index), and `ai-catalog`. `GET /.well-known/api-catalog` serves an RFC 9727 linkset (`application/linkset+json`) anchored at `<origin>/api`, and `GET /.well-known/ai-catalog.json` serves an ARD catalog (`application/json`, `Access-Control-Allow-Origin: *`) whose entries are only the live surfaces: OpenAPI, the Agent Skills index, the A2A card, and the WebMCP document. There is no `/mcp` entry while the MCP card is a stub. `robots.txt` is now generated per request (the static wwwroot file is removed). It keeps the 12 AI bot groups plus `*`, with 13 Content-Signal lines, and adds absolute `Sitemap:` and `Agentmap:` lines. Every absolute URL comes from `LinkPreview.ResolveOrigin`, which uses `SiteMetadata.BaseUrl` when set, otherwise the forwarded proto and host, otherwise the request. No document names a deployment host. The three generated documents answer GET and HEAD (RFC 9727 section 2 asks for HEAD on the catalog; robots.txt answered HEAD as a static file before), and the API Catalog response carries `Link: </.well-known/api-catalog>; rel="api-catalog"` on both methods. The new routes are listed in `WebServerOpenApiExcludedRoutes`, one row per method. sitemap.xml, llms.txt, index.md, and the host-discovery skill describe them, and the skill's sha256 in index.json is updated. A new agent-readiness integration suite (`agent-readiness-tests.cs`, 12 tests) fetches every discovery surface and checks status, media type, all five home Link headers, HEAD on the three generated documents, the catalog's self Link header, CORS, the RFC 9727 and ARD fields, skill digests against the served bytes, the forwarded origin, and that no body contains `arch.timewarp.work`.

Follow-ups, not in scope: the ARD spec (v0.91) also names `/.well-known/ard.json` with `rel="ard"`. The scanner's skill points at `ai-catalog.json`, which is what ships here. `575-006` adds the `/mcp` ARD entry once MCP is live.

Gates:

- `./bin/dev build` — PASS, 0 errors, 0 warnings
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs` — PASS (10/10, new suite)
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/open-api-served-route-coverage-tests.cs` — PASS (3/3; the new routes are listed)
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/open-api-discovery-coverage-tests.cs` — PASS (8/8; llms.txt and the skill still name the exclusions)
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/link-preview-tests.cs` — PASS (10/10; `ResolveOrigin` is now internal)
- `./bin/dev test source/container-apps/web/platform/agent-discovery/markdown-content-negotiation-tests.cs` — PASS (6/6 runfile)
- (all five above ran in one `./bin/dev test` call)

Fix pass (review round 1):

- `./bin/dev build` — PASS, 0 errors, 0 warnings
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs` — PASS (12/12; adds HEAD and the catalog Link header)
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/open-api-served-route-coverage-tests.cs` — PASS (3/3; the HEAD rows are listed)
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/open-api-discovery-coverage-tests.cs` — PASS (8/8)
- (the three above ran in one `./bin/dev test` call)
- `./bin/dev template-smoke --matrix` — OK for SmokeDefault, SmokeNoPostgres, SmokeNoApi, SmokeNoWeb, SmokeNoGrpc (the matrix run was stopped by the harness time limit after these five), then `./bin/dev template-smoke --variant SmokeNoYarp` and `--variant SmokeWebOnly` — OK; all seven variants build
- `./bin/dev deps check` — not run, no package reference changed
- `./bin/dev template-smoke` — SUCCEEDED (default variant)
- `./bin/dev deps check` — not run, no package reference changed
- Evidence: [evidence/app.png](evidence/app.png) (App.razor, route `/`) (see [evidence/readme.md](evidence/readme.md)). `dev run` could not bind here because another worktree's Aspire held ports 63610-63613, so the screenshot comes from the Release web-server run alone, captured with playwright-cli after the page finished loading (`ASPNETCORE_ENVIRONMENT=Development`, `http://127.0.0.1:5197`). On that host, curl showed the five Link headers on `/`, absolute `Sitemap:`/`Agentmap:` in robots.txt, and `did:web:example.org` / `https://example.org/...` in ai-catalog.json when `X-Forwarded-Proto: https` and `X-Forwarded-Host: example.org` were sent.

Review:

- Round 1 (effort 3, roster: general): 4 findings, all open — bug 1 (M1), suggestion 2 (M2, M3), nit 1 (M4). No disposition yet; a fix pass is needed, then round 2.
- M1: the three generated routes are GET only, so HEAD does not reach them (RFC 9727 section 2 asks for HEAD on the catalog with a `rel="api-catalog"` Link header; robots.txt answered HEAD as a static file). M2: the `ai-catalog` Link header has no test. M3: `template-smoke --matrix` is not recorded for the new `#if(api)` region. M4: the forwarded-host consumer list in two Design regions does not name the discovery documents.
- Fix pass: M1 fixed (GET and HEAD mapped on the three routes, self `Link` on the catalog, HEAD rows in `WebServerOpenApiExcludedRoutes`, two new tests). M2 fixed (the `ai-catalog` Link value is asserted; the redundant relation loop is gone). M3 fixed (`template-smoke --matrix` recorded above). M4 fixed (`HttpRequestHostAccessor` point 3 and `PublicRequestOrigin` Purpose and Design name the discovery documents).
- Round 2 (effort 2, roster: general): reviewed the fix-pass delta (`101794f0f` and the updated record). M1, M2, M3, and M4 re-verified as fixed. No new findings.
- Final counts: bug 0 open / 1 fixed / 0 wontfix; suggestion 0 open / 2 fixed / 0 wontfix; nit 0 open / 1 fixed / 0 wontfix.
- Disposition: `clean` after 2 rounds, 0 open, no wontfix, no escalation. Not verified in either round: the RFC 9727 section 2 wording behind M1 (web fetch denied); the scanner run after deploy settles it.
- Paths: [review/review-framework.md](review/review-framework.md), [review/round-1/general.md](review/round-1/general.md), [review/round-1/merged.md](review/round-1/merged.md), [review/round-2/general.md](review/round-2/general.md), [review/round-2/merged.md](review/round-2/merged.md), [review/disposition.md](review/disposition.md).

### How to validate

Smoke (against a running web-server, `<host>` = its origin):

```bash
curl -sI https://<host>/ | grep -i '^link'
curl -sI -H 'Accept: text/markdown' https://<host>/ | grep -i '^link'
curl -si https://<host>/.well-known/api-catalog
curl -sI https://<host>/.well-known/api-catalog
curl -sI https://<host>/.well-known/ai-catalog.json
curl -sI https://<host>/robots.txt
curl -si https://<host>/.well-known/ai-catalog.json
curl -s https://<host>/robots.txt | tail -3
curl -s -H 'X-Forwarded-Proto: https' -H 'X-Forwarded-Host: example.org' https://<host>/.well-known/api-catalog
./bin/dev test tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs
```

Expect:

- `/` (both Accept variants) has `Link` values for `api-catalog`, `service-desc` (`application/openapi+json`), `service-doc` (`text/markdown`), `describedby` (`application/json`), and `ai-catalog`.
- HEAD on api-catalog, ai-catalog.json, and robots.txt: 200 with the same headers as GET and no body. api-catalog (GET and HEAD) carries `Link: </.well-known/api-catalog>; rel="api-catalog"`.
- api-catalog: 200, `Content-Type: application/linkset+json; profile="https://www.rfc-editor.org/info/rfc9727"`, one `linkset` entry with `anchor` `<origin>/api`, `service-desc`, two `service-doc` links (Scalar, llms.txt), and `status` (`/api/health`).
- ai-catalog.json: 200, `application/json`, `Access-Control-Allow-Origin: *`, `specVersion` `1.0`, `host.identifier` `did:web:<host>`, four entries with `urn:air:<host>:…` ids, a `url` each, and 2-5 `representativeQueries`. No `/mcp` entry.
- robots.txt ends with absolute `Sitemap: <origin>/sitemap.xml` and `Agentmap: <origin>/.well-known/ai-catalog.json`.
- With forwarded headers, every href starts with `https://example.org/`.
- The test file passes 12/12.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
## Notes

- Scanner validation criteria from Cloudflare `isitagentready.com` skills:
  - `checks.discoverability.linkHeaders.status == "pass"`
  - `checks.discovery.apiCatalog.status == "pass"`
  - `checks.discovery.ard.status == "pass"`
- Respect `#if` template preprocessor flags (TWA0008 / TWA0010) and C# comment rules (TWA0004 / TWA0053 / TWA0054).

## Session

- Created: 635345 (2026-12-06)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d1e9aecd-52e6-4b85-9bba-ef2926b64e08, max-turns 500, Done — 2026-12-08T14:57:02Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 40ca9c62-27b6-4812-8f78-d0991e601362, max-turns 500, Done — 2026-12-08T15:01:18Z
- Review oracle round 1: reviewer (claude, vendor anthropic, model claude-fable-5-2), roster general, effort 3, turn cap 200, Blocked on open findings M1 M2 M3 M4 — 2026-12-08
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-fable-5-2, response model claude-fable-5-2), session ef7bbbc3-cc4b-4505-b558-ed399cfaba11, max-turns 200, artifacts general.md, merged.md — 2026-12-08T15:06:23Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 6df5fff5-a772-45f1-b6f8-698cbc244acb, max-turns 500, Done — 2026-12-08T15:47:39Z
- Review oracle round 2: reviewer (claude, vendor anthropic, model claude-fable-5-2), roster general, effort 2, turn cap 120, Done with 0 open findings, disposition clean — 2026-12-08
