# Live Streamable HTTP MCP server with 3-tool discovery v1

## Description

Replace the honest `/mcp` stub in `timewarp-architecture` with a working **Streamable-HTTP MCP server** exposing 3 genuinely useful read-only discovery tools for MCP-only clients (`site_overview`, `list_api_operations`, and `search_site`), then promote `/.well-known/mcp/server-card.json` from stub to active and advertise `/mcp` in ARD (`/.well-known/ai-catalog.json`), API Catalog, and DNS-AID docs.

## Propagation

likely

## Parent

575

## Depends on

- 575-001
- 575-002
- 575-003

## Requirements

1. **Streamable-HTTP MCP endpoint (`/mcp`):**
   - Mount an anonymous Streamable-HTTP MCP server at `/mcp` on `web-server` (never HTTP `402`; excluded from REST OpenAPI in `web-server-open-api-excluded-routes.cs`).
   - Support standard MCP lifecycle (`initialize`, `notifications/initialized`, `tools/list`, `tools/call`, `ping`).
2. **Three live v1 discovery tools:**
   - **`site_overview`**: Returns the host's `/llms.txt` content and structured links to discovery surfaces (`/.well-known/api-catalog`, `/openapi/v1.json`, `/auth.md`, `/.well-known/agent-skills/index.json`, `/.well-known/ai-catalog.json`, `/.well-known/webmcp.json`).
   - **`list_api_operations`**: Reads the app's live OpenAPI v1 specification and returns available operations (method, path, `operationId`, summary, auth requirements, and x402 payment markers) with optional filter parameter. Derived dynamically from OpenAPI, never hand-maintained.
   - **`search_site`**: Delegates to the shared `IAgentSiteSearchService` from `575-003` with a required `query` string argument and returns ranked Markdown excerpts and paths.
3. **Promote discovery cards & manifests from stub to live:**
   - Update `/.well-known/mcp/server-card.json` (and alias `/.well-known/mcp.json`) so `capabilities.tools` is `true`, `status` is active (remove stub disclaimer), and `tools` lists the 3 live tools (kept in sync with the registered MCP server tools via code/generation or test assertion).
   - Add the live MCP server entry (`type: "application/mcp-server-card+json"`) to ARD `/.well-known/ai-catalog.json` (from `575-001`) and `Link` headers / `/.well-known/api-catalog`.
   - Update `llms.txt`, `auth.md`, `host-discovery/SKILL.md` (+ `index.json` `sha256` digest), `source/foundation/foundation-server/open-api-discovery-coverage.cs` (`SharedRoutes` `server-card.json` description), and `skills/tw-deploy/references/dns-aid-and-dnssec.md` (adding `_mcp._agents.<host>` SVCB guidance now that `/mcp` is live).
4. **Tests:**
   - Update the stub `server-card.json` assertions in `source/container-apps/web/platform/agent-discovery/markdown-content-negotiation-tests.cs` to reflect the live card.
   - Add integration tests exercising Streamable-HTTP `/mcp` (`initialize`, `tools/list`, and `tools/call` for `site_overview`, `list_api_operations`, and `search_site`), verifying the listed tools match `/.well-known/mcp/server-card.json` exactly.
   - Extend the agent-readiness integration test suite from `575-001`.

## Goal (implementer restatement)

Turn `/mcp` on web-server from a documented stub into a real, anonymous, read-only
Streamable-HTTP MCP endpoint, and make every discovery document say so.

Acceptance:

- `POST /mcp` speaks JSON-RPC 2.0 over Streamable HTTP (single JSON response, stateless, no
  session id): `initialize` (version negotiation), `notifications/initialized` (202),
  `ping`, `tools/list`, `tools/call`. Bad JSON or an unknown method answers a JSON-RPC error,
  never 402. `GET /mcp` is 405 (no server-initiated SSE stream). `/mcp` is listed in
  `WebServerOpenApiExcludedRoutes`, not in the REST OpenAPI paths.
- Three tools, each read-only:
  - `site_overview`: the host's `/llms.txt` text plus absolute links to the API Catalog,
    OpenAPI, `auth.md`, the Agent Skills index, the ARD catalog, and `webmcp.json`.
  - `list_api_operations`: built at call time from the live OpenAPI v1 document (method, path,
    operationId, summary, security schemes, x402 marker from a documented 402 response),
    optional `filter` substring.
  - `search_site`: required `query`, delegates to `IAgentSiteSearchService` and returns ranked
    Markdown hits.
- `/.well-known/mcp/server-card.json` and `/.well-known/mcp.json` are generated from the same
  tool definitions the server registers (no second hand-written list): `capabilities.tools`
  true, `status` active, the three tools listed, no stub disclaimer. The static stub files are
  removed.
- `/mcp` is an ARD entry (`application/mcp-server-card+json`, url = the card) and an API Catalog
  link. `llms.txt`, `auth.md`, `index.md`, the host-discovery skill (+ `index.json` digest), the
  WebMCP document's backend note, `SharedRoutes` description, and the DNS-AID reference all
  describe the live server; DNS-AID gains `_mcp._agents.<host>` guidance.
- Tests: the stub assertions flip to the live card; a new integration test drives `/mcp`
  (`initialize`, `tools/list` equal to the card's tools, `tools/call` for all three tools, error
  paths); the agent-readiness suite expects the `/mcp` ARD entry and the API Catalog link.
- `./bin/dev build` 0 warnings / 0 errors, targeted tests green.

## Checklist

- [x] Mount Streamable-HTTP MCP server at `/mcp`
- [x] Implement `site_overview`, `list_api_operations`, and `search_site` tools
- [x] Promote `/.well-known/mcp/server-card.json` (and `/.well-known/mcp.json`) to live (`capabilities.tools: true`)
- [x] Register live `/mcp` in `/.well-known/ai-catalog.json`, `/.well-known/api-catalog`, `llms.txt`, `auth.md`, `host-discovery/SKILL.md`, and `skills/tw-deploy/` DNS-AID docs
- [x] Update `web-server-open-api-excluded-routes.cs` and `/.well-known/agent-skills/index.json` digest
- [x] Add MCP Streamable-HTTP protocol integration tests and extend readiness test suite
- [ ] Gates: `./bin/dev build` (0 warnings/0 errors) done, targeted `./bin/dev test` done, `./bin/dev lint-skills` done; `./bin/dev template-smoke` left to PR CI; `ganda repo audit` is the host audit step

## Review

- Round 1: Done

## Notes

- **Follow-on task (out of scope here):** After this 3-tool discovery v1 ships, create a follow-on task to source-generate Streamable-HTTP MCP tools directly from `[Operation]`-annotated contracts (`TimeWarp.Contracts.OperationAttribute`), completing the `tw-web-api-contracts` single-contract binding across HTTP, CLI, and MCP (including bearer auth and x402 propagation).
- Keep Browser WebMCP (`/.well-known/webmcp.json`, `document.modelContext`) clearly separated from backend Streamable-HTTP `/mcp`.

## Session

- Created: 635345 (2026-12-06)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session a1cb1c24-a2f5-48e8-b40f-29831e4a69ca, max-turns 500, Done — 2026-12-11T13:07:25Z
- Review oracle: reviewed by reviewer-grok (grok, vendor xAI, model grok-4.7), session 01a26537-3d7e-7013-8d1e-9aa0decf8161, max-turns 200, effort 3, roster general, round 1, disposition clean — 2026-12-11
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a26537-3d7e-7013-8d1e-9aa0decf8161, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-11T13:16:22Z

## Results

`POST /mcp` on web-server is now a live, anonymous, read-only Streamable-HTTP MCP server (JSON-RPC 2.0, stateless, one `application/json` response per POST, no `Mcp-Session-Id`). It answers `initialize` (negotiates `2025-11-25`, `2025-06-18` preferred, `2025-03-26`), `notifications/initialized` (202), `ping`, `tools/list`, and `tools/call`; `GET` and `DELETE /mcp` are 405 with `Allow: POST`, and nothing on it returns 402. It is hand-written (`mcp-endpoint-server.cs`) rather than the ModelContextProtocol SDK, so no package pins changed. The three tools live in one list (`McpTools.All`, `mcp-tools-server.cs`): `site_overview` returns `/llms.txt` plus absolute links to the API Catalog, OpenAPI, `auth.md`, the Agent Skills index, the ARD catalog, and `webmcp.json`; `list_api_operations` reads the host's live OpenAPI v1 document through the keyed `IOpenApiDocumentProvider` (method, path, operationId, summary, security schemes, x402 marker from a documented 402, optional `filter`); `search_site` delegates to `IAgentSiteSearchService` and renders the same Markdown as `/.well-known/search`. The static stub card files are deleted: `/.well-known/mcp/server-card.json` and `/.well-known/mcp.json` are now generated (`mcp-server-card-server.cs`) from that same tool list, with `capabilities.tools` true, `status` `active`, serverInfo title from `BrandOptions.ProductName`, and version from the web-server assembly. The ARD catalog gains an `mcp` entry (`application/mcp-server-card+json`, url = the card), and the API Catalog gains a second linkset entry anchored at `<origin>/mcp`. `/mcp` (POST, GET, DELETE) and the card's HEAD rows are in `WebServerOpenApiExcludedRoutes`; the shared GET row description says the card is live. `llms.txt`, `auth.md`, `index.md`, and the host-discovery skill (new digest in `index.json`) describe the backend server in its own section, kept out of the WebMCP sections; the WebMCP document's `backendMcp.capabilitiesTools` is now true. `skills/tw-deploy/references/dns-aid-and-dnssec.md` now publishes `_mcp._agents.<host>` (`SVCB 1 <host>. alpn="mcp" port=443 mandatory=alpn,port`) with its `cf` command and DoH check, and `tw-brand` notes the card is generated. `agent-readiness-tests.cs` crossed the 500-line limit (TWA0038), so its Link/meta/API-Catalog assertions moved to `agent-readiness-assertions.cs`.

Follow-ups (not in this task): the `[Operation]`-contract source-generated MCP tools task named in Notes; publishing the `_mcp._agents.arch.timewarp.work` SVCB record after this deploys (operator step, `575-002` runbook).

Gates (tree as committed):

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test` (one call, six files): PASS 6/6.
  - `source/container-apps/web/platform/agent-discovery/mcp-endpoint-tests.cs` (new runfile): passed, 9/9.
  - `source/container-apps/web/platform/agent-discovery/markdown-content-negotiation-tests.cs` (runfile): passed.
  - `tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs`: passed, 21/21.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/navigation-destinations-tests.cs`: passed, 10/10.
  - `tests/container-apps/web/web-server-integration-tests/open-api-served-route-coverage-tests.cs` (covers the excluded-routes change): passed, 3/3.
  - `tests/container-apps/web/web-server-integration-tests/open-api-discovery-coverage-tests.cs` (covers the `SharedRoutes` change): passed, 8/8.
- `./bin/dev lint-skills`: PASS, 17/17 (skills/ changed).
- `./bin/dev deps check`: not run, no package reference changed.
- `./bin/dev template-smoke`: not run here; PR CI runs the default variant. No `#if` flag regions were added to product code.

### How to validate

Smoke (with `./bin/dev run`, `<host>` = the web-server origin):

```bash
curl -sS https://<host>/mcp -H 'Content-Type: application/json' -H 'Accept: application/json, text/event-stream' \
  -d '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{}}}'
curl -sS https://<host>/mcp -H 'Content-Type: application/json' -d '{"jsonrpc":"2.0","id":2,"method":"tools/list"}'
curl -sS https://<host>/mcp -H 'Content-Type: application/json' \
  -d '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"list_api_operations","arguments":{"filter":"tip"}}}'
curl -sS https://<host>/mcp -H 'Content-Type: application/json' \
  -d '{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"search_site","arguments":{"query":"passkey"}}}'
curl -sSi https://<host>/mcp
curl -sS https://<host>/.well-known/mcp/server-card.json
curl -sS https://<host>/.well-known/ai-catalog.json
curl -sS https://<host>/.well-known/api-catalog
```

Expect: initialize returns `protocolVersion` `2025-06-18` and serverInfo title = the brand product name, with no `Mcp-Session-Id` header; `tools/list` returns `site_overview`, `list_api_operations`, `search_site`, the same array as the card's `tools`; the tip filter lists `GET`/`POST /api/tip` with `x402` true; the search returns `# Search results for: "passkey"` with absolute links; `GET /mcp` is 405 with `Allow: POST`; the card has `capabilities.tools` true and `status` `active`; the ARD catalog has an entry of type `application/mcp-server-card+json`; the API Catalog has a second entry anchored at `<origin>/mcp`. Tests: `./bin/dev test source/container-apps/web/platform/agent-discovery/mcp-endpoint-tests.cs tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs`.

### Review

Round 1, effort 3, roster general. The implementer restatement matches the original task; no misread is recorded. Counts: bug 0 open / 0 fixed / 0 wontfix; suggestion 0 open / 0 fixed / 0 wontfix; nit 0 open / 0 fixed / 0 wontfix. Disposition: clean. No wontfix and no escalation. Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/disposition.md`. Gates were not re-run; the implementer's `## Results` record covers the diff.
