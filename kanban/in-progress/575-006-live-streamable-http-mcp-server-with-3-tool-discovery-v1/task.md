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

## Checklist

- [ ] Mount Streamable-HTTP MCP server at `/mcp`
- [ ] Implement `site_overview`, `list_api_operations`, and `search_site` tools
- [ ] Promote `/.well-known/mcp/server-card.json` (and `/.well-known/mcp.json`) to live (`capabilities.tools: true`)
- [ ] Register live `/mcp` in `/.well-known/ai-catalog.json`, `/.well-known/api-catalog`, `llms.txt`, `auth.md`, `host-discovery/SKILL.md`, and `skills/tw-deploy/` DNS-AID docs
- [ ] Update `web-server-open-api-excluded-routes.cs` and `/.well-known/agent-skills/index.json` digest
- [ ] Add MCP Streamable-HTTP protocol integration tests and extend readiness test suite
- [ ] Gates: `./bin/dev build` (0 warnings/0 errors), targeted `./bin/dev test`, `./bin/dev template-smoke`, `ganda repo audit`

## Notes

- **Follow-on task (out of scope here):** After this 3-tool discovery v1 ships, create a follow-on task to source-generate Streamable-HTTP MCP tools directly from `[Operation]`-annotated contracts (`TimeWarp.Contracts.OperationAttribute`), completing the `tw-web-api-contracts` single-contract binding across HTTP, CLI, and MCP (including bearer auth and x402 propagation).
- Keep Browser WebMCP (`/.well-known/webmcp.json`, `document.modelContext`) clearly separated from backend Streamable-HTTP `/mcp`.

## Session

- Created: 635345 (2026-12-06)
