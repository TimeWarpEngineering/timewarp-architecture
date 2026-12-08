# Round 2 — general
**Date:** 2026-12-08
**Scope reviewed:** the fix-pass delta since round 1: product commit `101794f0f` (5 files under `source/` and `tests/`) and the kitchen record in `9883bf445` (`## Results`, `### How to validate`, round 1 disposition notes), plus `evidence/app.png`

## Summary

The fix pass maps GET and HEAD on the three generated discovery documents, adds a self `Link: </.well-known/api-catalog>; rel="api-catalog"` to the API Catalog response, lists a HEAD row per route in `WebServerOpenApiExcludedRoutes`, adds two tests and the `ai-catalog` Link assertion, and names the discovery documents in the two forwarded-origin Design regions. Each round 1 finding is fixed as its disposition note says. The delta raises no new finding. Risk is low: one handler serves both methods, and the recorded test run covers both.

## Prior findings re-verified

- **M1 (bug) — fixed.** `agent-discovery-endpoints-server.cs` uses `MapMethods(path, [GET, HEAD], …)` for `/.well-known/api-catalog`, `/.well-known/ai-catalog.json`, and `/robots.txt`. `Serve` appends `ApiCatalogLinkValue` for the API Catalog only, before the result is written, so GET and HEAD both carry it. `WebServerOpenApiExcludedRoutes.DiscoveryDocument` emits a GET and a HEAD row per route, which is what the per-method served-route coverage test needs. `ApiCatalog_Should_Link_Itself_On_Get_And_Head` and `Discovery_Documents_Should_Answer_Head` cover it. Recorded: agent-readiness 12/12, served-route coverage 3/3, discovery coverage 8/8.
- **M2 (suggestion) — fixed.** `ShouldCarryHomeLinks` asserts the full `ai-catalog` value. `HomeLinkRelations` and its loop are gone. Both home tests call it.
- **M3 (suggestion) — fixed.** `## Results` records all seven `SmokeMatrix` variants as OK: five from `template-smoke --matrix` before the harness time limit stopped it, then `--variant SmokeNoYarp` and `--variant SmokeWebOnly`. The seven names match `tools/dev-cli/services/template-smoke/template-smoke-matrix.cs`.
- **M4 (nit) — fixed.** `HttpRequestHostAccessor` Design point 3 names `LinkPreview.ResolveOrigin` for the discovery documents and gives the reason (the response goes back to the requester; `Vary` names the origin headers). `PublicRequestOrigin` Purpose and Design name them. The statements match the code: `Serve` sets `Vary` to `Host, X-Forwarded-Host, X-Forwarded-Proto`.

## Issues

None.

## Checks made on the delta

- The test file has 12 test methods, which matches the recorded 12/12.
- `SKILL.md` did not change in the fix pass, so the `index.json` digest is still right.
- No `#if` region changed in the fix pass.
- No targeted command was run.
