---
name: host-discovery
description: Locate agent-facing discovery surfaces on a TimeWarp.Architecture template host (llms.txt, auth.md, OpenAPI, MCP/A2A cards, Agent Skills index, Web Bot Auth directory, UCP and ACP checkout, markdown negotiation). Use when scanning or onboarding against this host.
---

# TimeWarp.Architecture — discovery map

Stable root-relative paths. Resolve against the origin that served this skill.

## Start here

| Surface | Path |
|---------|------|
| Discovery index | `/llms.txt` |
| Auth story | `/auth.md` |
| Home (markdown twin) | `/index.md` (also `Accept: text/markdown` on `/`) |
| Crawl policy + Content Signals | `/robots.txt` (absolute `Sitemap:` and `Agentmap:`) |
| Sitemap | `/sitemap.xml` |
| OpenAPI | `/openapi/v1.json` (same document at `/openapi.json`, the MPP payment-discovery path) |
| Scalar UI | `/scalar/v1` |
| Health | `/api/health` |

`/openapi/v1.json` includes the FastEndpoints operations, `GET /api/health`, and `GET|POST /api` (rewrite alias of `/api/tip`, including `/api/`). It excludes the protocol cards below, `/.well-known/webmcp.json`, liveness (`GET /web-server/alive`), and the other web-server routes that are not REST operations. That exclusion is the document description and `x-timewarp-excluded-routes`. Scalar (`/scalar/v1`) shows the description. The index is `/llms.txt`.

## Protocol cards (v1 minimal)

| Card | Path |
|------|------|
| MCP Server Card | `/.well-known/mcp/server-card.json` (alias `/.well-known/mcp.json`); server `POST /mcp` |
| Agent Skills index | `/.well-known/agent-skills/index.json` |
| A2A Agent Card | `/.well-known/agent-card.json` (alias `/.well-known/agent.json`) |
| API Catalog (RFC 9727) | `/.well-known/api-catalog` (`application/linkset+json`) |
| ARD catalog | `/.well-known/ai-catalog.json` (`Access-Control-Allow-Origin: *`) |
| Search for Agents | `/.well-known/search` (`GET`, query `q`, `text/markdown`, `Accept-Query`) |
| Poppy manifest | `/.well-known/poppy.json` (Personal Agent Protocol v0.1, website-only) |
| Web Bot Auth directory | `/.well-known/http-message-signatures-directory` (`application/http-message-signatures-directory+json`, public Ed25519 JWK, no private parameter, never HTTP 402) |
| UCP business profile | `/.well-known/ucp` (Universal Commerce Protocol; REST checkout at `/ucp/v1`, schema `/ucp/v1/schemas/checkout-session.json`, never HTTP 402) |
| ACP discovery | `/.well-known/acp.json` (Agentic Commerce Protocol; `api_base_url` `/acp/v1`, never HTTP 402) |

`/` sends RFC 8288 `Link` headers for `api-catalog`, `service-desc`, `service-doc`, `describedby`, and `ai-catalog`. The API Catalog and ARD catalog carry absolute URLs built from the origin that served them. The ARD catalog lists only live surfaces (OpenAPI, Agent Skills index, A2A card, WebMCP document, the MCP server card, and the UCP and ACP checkout documents). The API Catalog has entries anchored at `<origin>/mcp`, `<origin>/ucp/v1`, and `<origin>/acp/v1`.

**Honesty:** the MCP card is generated from the live server's tool list (`capabilities.tools` true), so it names only tools `/mcp` runs. The A2A card is unsigned v1 discovery metadata; full A2A JSON-RPC task protocol is not hosted yet. Agent Skills listed in the index are live markdown artifacts.

## Markdown negotiation

```bash
curl -sS -H 'Accept: text/markdown' https://<host>/
curl -sS https://<host>/index.md
curl -sS https://<host>/auth.md
```

Browser `Accept: text/html` still serves the Blazor SPA.

## Content usage preferences

`ai-train=yes, search=yes, ai-input=yes` — see `/robots.txt`.

## Backend MCP (Streamable HTTP)

`POST /mcp` is anonymous, read-only, and stateless (JSON-RPC 2.0, one `application/json` response per POST, no session id; `GET` and `DELETE` are 405). It answers `initialize`, `ping`, `tools/list`, and `tools/call`, and never returns HTTP 402.

| Tool | Arguments | Returns |
|------|-----------|---------|
| `site_overview` | none | `/llms.txt` plus absolute links to the discovery documents |
| `list_api_operations` | optional `filter` | Operations from the live `/openapi/v1.json`: method, path, `operationId`, summary, security, x402 marker |
| `search_site` | required `query` | Ranked Markdown excerpts and paths (same as `/.well-known/search`) |
| `agent_authentication` | none | Agent-key ceremony as absolute URLs, DPoP proof-header rule, REST not MCP |

```bash
curl -sS https://<host>/mcp -H 'Content-Type: application/json' -H 'Accept: application/json, text/event-stream' \
  -d '{"jsonrpc":"2.0","id":1,"method":"tools/list"}'
```

## WebMCP (browser tools)

Backend MCP (`/mcp`, card `/.well-known/mcp/server-card.json`) and frontend WebMCP are separate transports. The backend tools are in that card and run over HTTP; the browser tools below run in the page.

WebMCP tools register in the browser with `document.modelContext.registerTool` (fallback `navigator.modelContext`). The generated list is `/.well-known/webmcp.json` (from the page registry, not a hand-written tool list). `/` registers `navigate` during HTML parse. `site_map` and `page_context` are on every page once it is interactive. Route-scoped tools run only on the matching SPA route: `/Feedback` and `/Settings` add their own actions, and a call from another route returns a navigate offer.

Inspector: `typeof navigator.modelContext`. Chrome Canary flag `#enable-webmcp-testing`, or the MCP-B polyfill. Then Copy trace.

```bash
curl -sS https://<host>/.well-known/webmcp.json
```

## Agentic checkout (UCP and ACP)

Digital offers only: `tip` and `metered-api-credit-pack` (catalog `GET /api/checkout/offers`). One checkout, three bindings: the OpenAPI operations under `/api/checkout/sessions`, the UCP routes under `/ucp/v1/checkout-sessions`, and the ACP routes under `/acp/v1/checkout_sessions` (create, read, update, `/complete`, `/cancel`). Complete pays the session total with x402: unpaid → 402 + `PAYMENT-REQUIRED`; payment disabled → 503, never 402. A credit pack needs the agent's bearer on complete.

```bash
curl -sS https://<host>/.well-known/ucp
curl -sS https://<host>/.well-known/acp.json
```

## Payment rails (x402 and MPP)

Paid routes (`/api/tip`, `/api/demo/metered-capability`, checkout complete) answer an unpaid call with one 402. It always carries the x402 `PAYMENT-REQUIRED` challenge. Where the deployment turns MPP on, it also carries `WWW-Authenticate: Payment` (Machine Payment Protocol, intent `charge`), one value per method: `evm` with the `hash` credential (you send the ERC-20 transfer, then retry with `Authorization: Payment …`, or `Payment-Authorization` when the challenge says `header="Payment-Authorization"`), and `lightning` with a fresh BOLT11 invoice in sats (pay it, then retry with the `{"preimage":"<64 hex>"}` payload the same way). A paid MPP call answers 200 with `Payment-Receipt`. `/openapi.json` lists `x-payment-info` offers only on operations that really offer MPP.

## What not to invent

- Do not assume email/password registration exists.
- Do not assume paid x402 tip/meter URLs until linked from `/llms.txt` / `/auth.md`.
- Free/discovery routes never return HTTP 402; disabled payment → 503 on paid routes.
