# 100 percent agent readiness and agentic commerce for isitagentready

## Description

Bring `https://isitagentready.com/arch.timewarp.work` from **67 (8/12 scored checks, Level 4 Agent-Integrated)** to **100% across all scored and optional checks** honestly — every advertised discovery document and protocol endpoint ships in the `timewarp-architecture` template and is backed by real working behavior (never fake manifests).

This umbrella task continues the unfinished scope of `kanban/done/343-max-out-the-isitagentreadycom-score-for-archtimewarpwork/` (where only `343-001` landed before `343` was closed) and adds full agent-to-agent commerce readiness (`MPP`, `UCP`, `ACP` alongside existing `x402`) plus a live Streamable-HTTP `/mcp` server.

## Propagation

likely

## Baseline (2026-12-07 scan of `https://arch.timewarp.work`)

- **Passing (9):** `robots.txt`, `Sitemap`, `Markdown Negotiation`, `AI bot rules`, `Content Signals`, `MCP Server Card` (honest stub), `Agent Skills index`, `WebMCP`, `x402 Protocol`.
- **Failing scored checks (4 — keeping score at 67 instead of 100):**
  1. `Link` response headers (RFC 8288 / RFC 9727 §3)
  2. `API Catalog` (`/.well-known/api-catalog`, RFC 9727)
  3. `ARD` (`/.well-known/ai-catalog.json`)
  4. `DNS-AID` (SVCB/HTTPS records under `_agents` + DNSSEC on `timewarp.work`)
- **Failing optional/informational checks (9):**
  - `Search for Agents` (`/.well-known/search?q={query}`)
  - `Web Bot Auth` (`/.well-known/http-message-signatures-directory`)
  - `OAuth / OIDC discovery` (`/.well-known/oauth-authorization-server`)
  - `OAuth Protected Resource` (`/.well-known/oauth-protected-resource`, RFC 9728)
  - `Auth.md agent registration` (found 2 markers; missing PRM / standalone flow match)
  - `Personal Agent Protocol (Poppy)` (`/.well-known/poppy.json`)
  - `MPP` (`/openapi.json` with `x-payment-info` + MPP 402 rail)
  - `UCP` (`/.well-known/ucp`)
  - `ACP` (`/.well-known/acp.json`)

## Requirements

1. **Template-first, origin-agnostic.** Every app-side capability ships in the `timewarp-architecture` template; deployment-specific hostnames and origins derive from request/configuration, never hardcoded `arch.timewarp.work`.
2. **Honesty rule.** Publish only capabilities backed by working implementations. Never fabricate a manifest for an unimplemented protocol or endpoint.
3. **Generated or build-verified.** Discovery manifests that enumerate live endpoints, routes, or operations derive from code/OpenAPI/registries or are enforced by integration tests so docs cannot drift.
4. **Production safety.** No secrets, internal service URLs, or admin/dev-only routes exposed in public discovery docs. Free/discovery routes never return HTTP `402`.
5. **Final verification.** After child tasks land and deploy to `arch.timewarp.work`, re-scan via `POST https://isitagentready.com/api/scan` (`{"url":"https://arch.timewarp.work"}`) and record the final 100% result.

## Child Tasks

### Wave A — Headline score 67 → 100 (the 4 scored checks)
- `575-001` — App discovery surfaces (`Link` headers, `api-catalog`, ARD `ai-catalog.json`, dynamic `robots.txt` + in-repo readiness test)
- `575-002` — DNS-AID and DNSSEC (`skills/tw-deploy` guide + `arch.timewarp.work` operator runbook)

### Wave B — Optional content, bot identity, and auth checks
- `575-003` — Search for Agents (`/.well-known/search`) and website-only Poppy (`/.well-known/poppy.json`)
- `575-004` — Web Bot Auth (`/.well-known/http-message-signatures-directory` + outbound RFC 9421 request signing)
- `575-005` — OAuth 2.0 / RFC 9728 metadata on `TimeWarp.Identity` (`oauth-authorization-server`, `oauth-protected-resource`, `auth.md`, Poppy issuer binding)

### Wave C — Live `/mcp` and agent-to-agent commerce
- `575-006` — Live Streamable-HTTP `/mcp` server (3-tool discovery v1; note follow-on task for full `[Operation]` source-generated MCP tools)
- `575-007` — MPP (Machine Payment Protocol) discovery and 402 rail alongside `TimeWarp.402` (`evm` on Base, `hash` credential)
- `575-009` — MPP `lightning` charge method with its own Alby NWC client (depends on `575-007`)
- `575-010` — run arch.timewarp.work on current master with MPP on, then the final scan (operator task)
- `575-008` — Agentic checkout primitive for UCP (`/.well-known/ucp`) and ACP (`/.well-known/acp.json`)

## Checklist

- [x] `575-001` merged (headline score 67 → 92; PR #776)
- [x] `575-002` merged and DNS records applied on `timewarp.work` (headline score → 100; PR #778, verified 2026-12-09)
- [x] `575-003` merged (Search for Agents + Poppy web-only)
- [x] `575-004` merged (Web Bot Auth JWKS + outbound signing)
- [x] ~~`575-005` merged (OAuth/PRM/Auth.md + Poppy issuer binding)~~ declined and archived 2026-12-11
- [x] `575-006` merged (live `/mcp` 3-tool v1 + server-card/ARD/DNS-AID updated)
- [x] `575-007` merged (MPP discovery + rail)
- [x] `575-009` merged (MPP Lightning + NWC client)
- [x] `575-010` done (live MPP on arch.timewarp.work)
- [x] `575-008` merged (UCP + ACP checkout primitive)
- [ ] Final `isitagentready.com` scan confirms 100% scored + all optional checks passing on `arch.timewarp.work`

## Notes

- **Follow-on beyond `575-006`:** After the 3-tool discovery `/mcp` v1 lands in `575-006`, create a follow-on task to source-generate Streamable-HTTP MCP tools directly from `[Operation]` contracts (matching `tw-web-api-contracts`).
- Coordinate `575-007` with `kanban/backlog/309-bring-x402-pay-per-call-into-timewarp-architecture/task.md` and `575-008` with `kanban/backlog/118-add-real-domain-showcase-flag-agentic-ai-marketplace-as-in-tree-dogfood-domain.md`.
- Keep `*.timewarp.work` grey-cloud (DNS only) in Cloudflare per `kanban/done/112-stand-up-shared-timewarpwork-ingress-chain-to-wsl-for-exposing-local-apps/runbook-public-path.md`.
- **Wave A verified `2026-12-09`:** Applied `runbook-dns-aid.md` via `cf` CLI (`arch.timewarp.work A 49.0.91.107` grey-cloud, DNSSEC `status: active` `key_tag: 2371` alg `13` digest_type `2`, `_index._agents` + `_a2a._agents` SVCB, `_catalog._agents` TXT). Cloudflare DoH returned `Status: 0`, `AD: true` on `_index._agents.arch.timewarp.work SVCB`, `_a2a._agents.arch.timewarp.work SVCB`, `arch.timewarp.work A`, and `_mcp._agents.arch.timewarp.work SVCB` (0 answers). Live `POST https://isitagentready.com/api/scan` for `https://arch.timewarp.work` confirmed **`level: 5`** with `linkHeaders`, `apiCatalog`, `ard`, and `dnsAid` (`dnssecValidated: true`, `serviceRecordCount: 2`) all `pass`.

### Final scan (2026-12-14, after 612)

`POST https://isitagentready.com/api/scan` for `https://arch.timewarp.work`: level 5,
Agent-Native; `isCommerce` false.

- Pass (19): robotsTxt, sitemap, linkHeaders, dnsAid, markdownNegotiation, searchForAgents,
  robotsTxtAiRules, contentSignals, webBotAuth, apiCatalog, mcpServerCard, a2aAgentCard,
  agentSkills, webMcp, ard, personalAgentProtocol, ucp, acp, mpp.
- Fail by decision (575-005 declined 2026-12-11): oauthDiscovery, oauthProtectedResource,
  authMd.
- Neutral ("not a commerce site"): x402 (the check probes only `/`, `/api/v1`, `/api` and the
  Bazaar API, never `/api/tip`) and ap2 (not declared in the A2A card).

The final-scan item stays open: x402 and AP2 are not passing.

## Session

- Created: 635345 (2026-12-06)
- Scoped parent + 8 children from live 2026-12-07 `isitagentready.com/arch.timewarp.work` scan and Cloudflare check specs.
