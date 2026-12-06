# Search for Agents endpoint and website-only Poppy discovery

## Description

Add two high-value optional `isitagentready.com` discovery surfaces to the `timewarp-architecture` template: an in-app **Search for Agents** Markdown endpoint (`/.well-known/search?q={query}`) and a **Personal Agent Protocol (Poppy)** website-only discovery manifest (`/.well-known/poppy.json`). The search service introduced here is also reused by `575-006` (`/mcp`), and the Poppy manifest is upgraded to full OAuth issuer binding in `575-005`.

## Propagation

likely

## Parent

575

## Depends on

- 575-001

## Requirements

1. **In-app site search service (`IAgentSiteSearchService`):**
   - Implement a lightweight, deterministic search index under `source/container-apps/web/platform/agent-discovery/` covering public site content: `llms.txt`, `auth.md`, `index.md`, public page summaries, OpenAPI operations, and agent skills (`/.well-known/agent-skills/*/SKILL.md`).
   - Exclude admin, developer-only, and internal routes; never index secrets or private user data.
2. **Search for Agents endpoint (`GET /.well-known/search?q={query}`):**
   - Serve anonymous `GET /.well-known/search` (never HTTP `402`).
   - On valid query `q`, return HTTP `200`, `Content-Type: text/markdown; charset=utf-8`, an `Accept-Query` response header, and a Markdown body beginning with `# Search results for: "<query>"` followed by ranked matching excerpts and relative/canonical links.
   - Return clear non-HTML status/problem responses (e.g., `400` on missing/empty `q`, `503` + `Retry-After` if index unavailable) — never fall back to the Blazor SPA HTML page.
3. **HTML and Markdown search advertisement:**
   - Emit `<meta>` tags in HTML `<head>` (`App.razor` / `LinkPreviewMeta.razor`) resolving `<origin>` dynamically from the request:
     - `agent:instructions`
     - `agent:endpoint` (`<origin>/.well-known/search?q={query}`)
     - `agent:method` (`GET`)
     - `agent:documentation` (`https://developers.cloudflare.com/ai-search/how-to/search-for-agents/`)
   - Emit the matching `agent:` YAML front-matter block when serving `/` as Markdown (`Accept: text/markdown` / `index.md`).
4. **Website-only Poppy manifest (`GET /.well-known/poppy.json`):**
   - Serve anonymous `GET /.well-known/poppy.json` returning HTTP `200`, `Content-Type: application/json`, and never HTTP `402`.
   - Emit Personal Agent Protocol v0.1 website-only discovery dynamically from `BrandOptions` and request host (stripping leading `www.`):
     ```json
     {
       "protocol_version": "0.1",
       "organization": { "name": "<BrandOptions name>", "domain": "<host>" },
       "web": {}
     }
     ```
5. **Catalog, OpenAPI exclusions, docs, and tests:**
   - Add `/.well-known/search` and `/.well-known/poppy.json` to `web-server-open-api-excluded-routes.cs`, `llms.txt`, `sitemap.xml`, and `host-discovery/SKILL.md` (+ updated `sha256` in `/.well-known/agent-skills/index.json`).
   - Add unit tests for `IAgentSiteSearchService` and extend the agent-readiness integration test suite from `575-001` to assert `/.well-known/search?q=passkey`, HTML `<meta name="agent:endpoint">`, Markdown `agent:` front-matter, and `/.well-known/poppy.json`.

## Checklist

- [ ] Implement `IAgentSiteSearchService` over public discovery docs, pages, OpenAPI ops, and skills
- [ ] Map `GET /.well-known/search` returning `text/markdown`, `Accept-Query`, and `# Search results for:` heading
- [ ] Emit HTML `<meta name="agent:*">` tags and Markdown `agent:` front-matter with dynamic origin
- [ ] Map `GET /.well-known/poppy.json` (v0.1 website-only, dynamic brand + host)
- [ ] Update `web-server-open-api-excluded-routes.cs`, `llms.txt`, `sitemap.xml`, `host-discovery/SKILL.md`, and `index.json` digest
- [ ] Add unit tests and extend agent-readiness integration tests
- [ ] Gates: `./bin/dev build` (0 warnings/0 errors), targeted `./bin/dev test`, `./bin/dev template-smoke`, `ganda repo audit`

## Notes

- Scanner validation criteria:
  - `checks.contentAccessibility.searchForAgents.status == "pass"`
  - `checks.discovery.personalAgentProtocol.status == "pass"` (website-only; `575-005` upgrades this to issuer-bound `issuerValidation == "verified"`).
- `575-006` reuses `IAgentSiteSearchService` to back the MCP `search_site` tool.

## Session

- Created: 635345 (2026-12-06)
