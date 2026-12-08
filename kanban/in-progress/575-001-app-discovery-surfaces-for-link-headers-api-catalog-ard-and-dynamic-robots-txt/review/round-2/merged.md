# Round 2 — merged findings
**Date:** 2026-12-08
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues

No new findings in round 2. The four round 1 findings are carried with their ids.

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/platform/agent-discovery/agent-discovery-endpoints-server.cs:37
- Description: The three generated routes were GET only, so HEAD did not reach them, and the API Catalog did not link itself.
- Source: general (round 1)
- Disposition notes: Verified in round 2. `MapMethods` with GET and HEAD on the three routes. The API Catalog appends `Link: </.well-known/api-catalog>; rel="api-catalog"` on both methods. `WebServerOpenApiExcludedRoutes.DiscoveryDocument` lists a GET and a HEAD row per route. Tests `ApiCatalog_Should_Link_Itself_On_Get_And_Head` and `Discovery_Documents_Should_Answer_Head`. Recorded 12/12, 3/3, and 8/8.

### M2 — Severity: suggestion — Status: fixed
- File: tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs:286
- Description: The `ai-catalog` Link value on `/` had no test.
- Source: general (round 1)
- Disposition notes: Verified in round 2. `ShouldCarryHomeLinks` asserts the full value; the redundant relation loop is removed.

### M3 — Severity: suggestion — Status: fixed
- File: kanban/in-progress/575-001-app-discovery-surfaces-for-link-headers-api-catalog-ard-and-dynamic-robots-txt/task.md
- Description: `template-smoke --matrix` was not recorded for the new `#if(api)` region.
- Source: general (round 1)
- Disposition notes: Verified in round 2. `## Results` records all seven matrix variants as OK (five in the matrix run, then `SmokeNoYarp` and `SmokeWebOnly` by `--variant`). The names match `template-smoke-matrix.cs`.

### M4 — Severity: nit — Status: fixed
- File: source/container-apps/web/platform/identity-host/http-request-host-accessor-server.cs:29
- Description: Two Design regions that list the forwarded-host consumers did not name the discovery documents.
- Source: general (round 1)
- Disposition notes: Verified in round 2. `HttpRequestHostAccessor` point 3 and `PublicRequestOrigin` Purpose and Design name them, with the safety reason.

## Evidence

- `evidence/app.png` (route `/`, signed out) — viewed. It is the home page. The title "TimeWarp.Architecture" and the "Home" breadcrumb match the content: a Welcome card, "Built with", and "Account". The header (logo, search, Ask Akili, theme toggle, account), the left navigation with Home selected, and the footer (Site map, version 2.0.0.0) are in their usual places. The Welcome copy names "agent discovery documents", which fits this change. The task adds a `<link rel="ai-catalog">` tag to the head and nothing visible, and the fix pass changed no markup, so an unchanged shell is the expected picture. `evidence/readme.md` records that the tag is in the DOM. No product-page defect found.

## Restatement check

`## Goal (implementer restatement)` matches Requirements 1-6. No misread, so nothing is added under `## Learnings`. HEAD on the three documents, the catalog's self Link header, and the fifth home Link value (`ai-catalog`) go beyond both; `## Results` states each.

## Not verified here

- Web fetch was denied again in this session, so the RFC 9727 section 2 wording behind M1 is still from memory in both rounds and in the fix pass. The scanner run after deploy (task Notes criteria) settles it.
- `How to validate` uses `curl -sI https://<host>/`, which sends HEAD. The Link middleware adds the headers on GET and HEAD whatever the status, so the grep shows them either way. Whether the Razor page at `/` answers HEAD with 200 was not checked and is outside this delta.

## Observations (no finding)

- In `## Results`, the fix-pass gate block sits above two lines of the original gate list (`template-smoke` default variant, `deps check`), and the `deps check` line appears twice. The record is complete; only the order reads oddly.

## Duplicates / conflicts

- One reviewer; nothing to collapse.
