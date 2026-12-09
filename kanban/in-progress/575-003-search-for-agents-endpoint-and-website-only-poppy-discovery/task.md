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

- [x] Implement `IAgentSiteSearchService` over public discovery docs, pages, OpenAPI ops, and skills
- [x] Map `GET /.well-known/search` returning `text/markdown`, `Accept-Query`, and `# Search results for:` heading
- [x] Emit HTML `<meta name="agent:*">` tags and Markdown `agent:` front-matter with dynamic origin
- [x] Map `GET /.well-known/poppy.json` (v0.1 website-only, dynamic brand + host)
- [x] Update `web-server-open-api-excluded-routes.cs`, `llms.txt`, `sitemap.xml`, `host-discovery/SKILL.md`, and `index.json` digest
- [x] Add unit tests and extend agent-readiness integration tests
- [x] Gates: `./bin/dev build` (0 warnings/0 errors) and targeted `./bin/dev test`. `./bin/dev template-smoke` was not run on this pass. `ganda repo audit` is the host audit step.
- [x] Audit fix: `agent-site-search-tests.cs` carries no NoWarn preamble. IDE0021 is a block-body constructor. IDE0007 is `var` on `JsonDocument.Parse`. The other six listed ids do not fire.

## Review

- Round 1: Blocked — open M1, M2, M3, M5
- Round 2: Done
## Notes

- Scanner validation criteria:
  - `checks.contentAccessibility.searchForAgents.status == "pass"`
  - `checks.discovery.personalAgentProtocol.status == "pass"` (website-only; `575-005` upgrades this to issuer-bound `issuerValidation == "verified"`).
- `575-006` reuses `IAgentSiteSearchService` to back the MCP `search_site` tool.

## Goal (implementer restatement)

Audit pass: the host rejected `agent-site-search-tests.cs` because its `#:property NoWarn` lists eight analyzer ids that are not in the per-file suppression baseline (CA1707, CA1849, IDE0007, IDE0008, IDE0021, IDE0058, IDE0161, IDE0211). Each diagnostic is fixed in the runfile. The line is not replaced with a pragma, a SuppressMessage, a NoWarn, a WarningsNotAsErrors, or an editorconfig downgrade. The search endpoint and the website-only Poppy manifest stay as they are.

Ship two anonymous discovery surfaces on the template host, and a search service later tasks can call.

An agent can `GET /.well-known/search?q={query}` without paying. A real query comes back as Markdown (`text/markdown; charset=utf-8`) with an `Accept-Query` header and a body that starts `# Search results for: "<query>"`, then ranked excerpts and links. A missing or empty `q` is a plain 400. If the index cannot be loaded, the answer is 503 with `Retry-After`, still not the Blazor HTML page, and never 402.

The index is public content only: `llms.txt`, `auth.md`, `index.md`, anonymous page summaries, OpenAPI operations that are not admin or developer, and `/.well-known/agent-skills/*/SKILL.md`. Admin, developer, debugger, and internal routes stay out, and so do secrets and private user data.

Every HTML page advertises that search API in `<head>` (`agent:instructions`, `agent:endpoint`, `agent:method`, `agent:documentation`). The endpoint meta uses the request origin and leaves `{query}` literal. The same `agent:` block is inserted into the YAML front matter when `/` is served as Markdown and when `/index.md` is fetched directly.

`GET /.well-known/poppy.json` returns Personal Agent Protocol 0.1 website-only JSON: brand product name, request host with one leading `www.` removed, and an empty `web` object. No OAuth issuer and no 402. That binding is 575-005.

Both paths are excluded from OpenAPI and named in `llms.txt`, `sitemap.xml`, and the host-discovery skill, with the skill digest updated. Unit tests cover ranking and the manifest. The 575-001 agent-readiness suite covers `?q=passkey`, the HTML metas, the Markdown front matter, and `poppy.json`.

## Session

- Created: 635345 (2026-12-06)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25942-991f-7902-91d2-413c8e635594, max-turns 500, Done — 2026-12-09T06:04:41Z
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25967-7524-79a0-bb4d-8fe1a6b538e4, max-turns 500, Done — 2026-12-09T06:12:50Z
- Review oracle round 1: reviewer claude (Opus 5.5, claude-opus-5-5), effort 3 (by-diff, 1732 lines), roster general, turn cap 200. Outcome: fix pass needed for open M1, M2, M3, M5 (M4 wontfix). 2026-12-09
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 46236e04-06de-44a3-8434-c452ee69be5e, max-turns 200, artifacts general.md, merged.md — 2026-12-09T06:16:04Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 732a7b87-5ed1-42d6-a318-ab862bd68d7e, max-turns 500, Done — 2026-12-09T06:22:07Z
- Review oracle round 2: reviewer claude (Opus 5.5, claude-opus-5-5), effort 2 (by-diff, 260 lines), roster general, turn cap 120. Outcome: 0 open; disposition accepted-exceptions (M4 wontfix). 2026-12-09
- Implement oracle: audit-fix by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2597c-7c2a-7b03-a23e-01da0262ec00, max-turns 500, Done — 2026-12-09

## Results

Agents can search the public site and read a website-only Personal Agent Protocol manifest without paying and without a Blazor HTML fallback. `GET /.well-known/search?q={query}` returns Markdown (`text/markdown; charset=utf-8`) with `Accept-Query: text/plain, application/json` and a body that starts `# Search results for: "<query>"`. A missing or empty query is plain text 400. An index that cannot be loaded is 503 with `Retry-After: 30`. The index is public content only: `llms.txt`, `auth.md`, `index.md`, anonymous pages, OpenAPI operations that are not admin or developer, and agent skills. HTML `<head>` advertises the four `agent:` metas from the request origin, leaving `{query}` literal, and the same block is inserted into the Markdown front matter of `/` and `/index.md`. `GET /.well-known/poppy.json` returns protocol 0.1 JSON with the brand product name, the public origin's host (configured base URL, else the request host) with one leading `www.` removed, and an empty `web` object. Both paths are excluded from OpenAPI and named in `llms.txt`, `sitemap.xml`, and the host-discovery skill, whose sha256 in `index.json` is updated. `575-005` adds the OAuth issuer. `575-006` reuses `IAgentSiteSearchService` for MCP `search_site`.

Gates (one `./bin/dev test` call, port base 20000):

- `./bin/dev build` — PASS, 0 errors, 0 warnings (86.5s)
- `./bin/dev test source/container-apps/web/platform/agent-discovery/agent-site-search-tests.cs` — PASS (standalone runfile, 10.8s)
- `./bin/dev test source/container-apps/web/platform/agent-discovery/markdown-content-negotiation-tests.cs` — PASS (standalone runfile, 22.2s)
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs` — PASS (`AgentReadiness_.WebServer_Given_`, 12.1s). Not a standalone runfile (no `#if !JARIBU_MULTI`); `./bin/dev test <file>` ran it by class filter. CI runs the project.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/open-api-served-route-coverage-tests.cs` — PASS (`OpenApiDiscoveryCoverage_.WebServer_Given_`, 13.1s). Not a standalone runfile; class filter. CI runs the project.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/open-api-discovery-coverage-tests.cs` — PASS (`OpenApiDiscoveryCoverage_.Document_Given_`, 10.2s). Not a standalone runfile; class filter. CI runs the project.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/link-preview-tests.cs` — PASS (`LinkPreview_.Resolve_Should`, 11.4s). Not a standalone runfile; class filter. CI runs the project.
- `./bin/dev test tests/container-apps/web/web-server-integration-tests/link-preview-meta-tests.cs` — PASS (`LinkPreviewMeta_.Serve_Given_`, 10.9s). Not a standalone runfile; class filter. Added because `LinkPreviewMeta.razor` changed. CI runs the project.
- `./bin/dev deps check` — not run, no package reference changed
- `./bin/dev template-smoke` — not run (not in this oracle's gate list; CI runs the default variant)
- `ganda repo audit` — not run (host audit step)
- Evidence: [evidence/home.png](evidence/home.png) (route `/`) and [evidence/link-preview-meta.png](evidence/link-preview-meta.png) (route `source/container-apps/web/projects/web-server/components/LinkPreviewMeta.razor`, the head component has no `@page`). See [evidence/readme.md](evidence/readme.md). Aspire ports 63610-63613 and 63621 were held, so both shots are the Debug web-server alone at `http://127.0.0.1:5197` after `/` loaded. The head shot lists the server-rendered tags, including the four `agent:` metas with endpoint `http://127.0.0.1:5197/.well-known/search?q={query}`. On that host, `?q=passkey` returned 200 Markdown beginning `# Search results for: "passkey"`, a missing `q` returned 400 `Query parameter q is required.`, and `/.well-known/poppy.json` returned protocol 0.1 with organization name `TimeWarp.Architecture` and domain `127.0.0.1`.
- Evidence-only pass: no product code change. Previous `./bin/dev build` and `./bin/dev test` results above still stand. `./bin/dev deps check` was not run.
- Fix pass for review round 1 (M1, M2, M3, M5). `AgentSiteSearch.IsPublicOperation` now derives the admin and developer prefixes from `PermissionIds.Prefix(PermissionIds.AdminAccess)` and `PermissionIds.Prefix(PermissionIds.DeveloperAccess)`. `IsPublicPage` takes a bool; the web-server corpus compares the page policy to `AuthorizationConstants.Policies.Anonymous`, because web-application cannot reference web-spa. Design regions in `markdown-content-negotiation-server.cs` and `agent-discovery-endpoints-server.cs`, and the Poppy row in `llms.txt`, now say what serves `/index.md` and where the Poppy domain and name come from. Gates:
  - `./bin/dev build` — PASS, 0 errors, 0 warnings (146.1s)
  - `./bin/dev test source/container-apps/web/platform/agent-discovery/agent-site-search-tests.cs` — PASS (standalone runfile, 6 tests, 10.2s)
  - `./bin/dev test tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs` — PASS (`AgentReadiness_.WebServer_Given_`, 21 tests, 12.1s; class filter, not a standalone runfile)
  - `./bin/dev deps check` — not run, no package reference changed
- Audit-fix pass: `agent-site-search-tests.cs` no longer lists CA1707, CA1849, IDE0007, IDE0008, IDE0021, IDE0058, IDE0161, or IDE0211 in a NoWarn preamble. Compiling the runfile without that line reported two diagnostics. `MemoryCorpus` now uses a block-body constructor (IDE0021). `JsonDocument.Parse` is `using var` because the type is apparent (IDE0007). The test class is internal, so CA1707 does not see the Jaribu underscores. CA1849, IDE0008, IDE0058, IDE0161, and IDE0211 do not fire on this file. Gates:
  - `./bin/dev build` — PASS, 0 errors, 0 warnings (141.3s). `web-jaribu-tests` compiles this file.
  - `./bin/dev test source/container-apps/web/platform/agent-discovery/agent-site-search-tests.cs` — PASS (standalone runfile, 6 tests, 10.2s, port base 20000)
  - `./bin/dev deps check` — not run, no package reference changed
  - `ganda repo audit` — not run (host audit step)

### Review

- Round 1 (effort 3, roster general): 0 bug, 2 suggestion (M1, M2), 3 nit (M3, M5, M4). M1, M2, M3, and M5 fixed in the fix pass; M4 wontfix (Requirement 5 asks for the sitemap entry).
- Round 2 (effort 2, roster general, fix delta c57a5bc35): M1, M2, M3, M5 verified fixed; no new findings.
- Final counts: bug 0; suggestion 2 fixed; nit 2 fixed, 1 wontfix (M4); 0 open.
- Disposition: **accepted-exceptions**. M4 is wontfix because Requirement 5 asks for the bare `/.well-known/search` in `sitemap.xml`.
- Paths: [review/review-framework.md](review/review-framework.md), [review/round-1/merged.md](review/round-1/merged.md), [review/round-2/general.md](review/round-2/general.md), [review/round-2/merged.md](review/round-2/merged.md), [review/disposition.md](review/disposition.md).

### How to validate

Smoke (against a running web-server, `<host>` = its origin):

```bash
curl -si "https://<host>/.well-known/search?q=passkey"
curl -si "https://<host>/.well-known/search"
curl -si -H 'X-Forwarded-Proto: https' -H 'X-Forwarded-Host: www.agents.example.test' "https://<host>/.well-known/poppy.json"
curl -s "https://<host>/" | grep 'name="agent:'
curl -s -H 'Accept: text/markdown' "https://<host>/" | head -n 20
curl -s "https://<host>/index.md" | head -n 20
./bin/dev test source/container-apps/web/platform/agent-discovery/agent-site-search-tests.cs tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs
```

Expect:

- `?q=passkey` is HTTP 200, `Content-Type: text/markdown; charset=utf-8`, `Accept-Query: text/plain, application/json`, and the body starts `# Search results for: "passkey"` with ranked excerpts and links. It is not HTML and not 402.
- A missing or empty `q` is HTTP 400, `text/plain`, body `Query parameter q is required.`
- `poppy.json` is HTTP 200, `application/json`, `protocol_version` `0.1`, `organization.name` from `BrandOptions.ProductName`, `organization.domain` the host with one leading `www.` removed (`agents.example.test` in the forwarded example), and `"web": {}`.
- HTML `<head>` has `agent:instructions`, `agent:endpoint` (`<origin>/.well-known/search?q={query}` with `{query}` literal), `agent:method` (`GET`), and `agent:documentation`.
- Markdown for `/` (`Accept: text/markdown`) and for `/index.md` includes that `agent:` front matter.
- `?q=agent-chat` lists `/api/agent-chat/…` operations and `?q=grouped%20by%20section` lists `/SiteMap`; `?q=admin`, `?q=principals`, `?q=claims`, and `?q=roles` list no `/Admin`, `/Developer`, or `/api/admin` path.
- The two test files pass. The unit runfile covers ranking, the page and operation filters (including `PermissionIds`-derived prefixes), and the manifest. The agent-readiness file covers `?q=passkey`, the operation and page parts of the index, admin and developer exclusion, the HTML metas, the Markdown front matter, and `poppy.json`.
