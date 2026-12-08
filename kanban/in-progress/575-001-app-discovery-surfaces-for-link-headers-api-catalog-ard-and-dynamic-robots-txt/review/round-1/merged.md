# Round 1 — merged findings
**Date:** 2026-12-08
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/platform/agent-discovery/agent-discovery-endpoints-server.cs:32
- Description: `/.well-known/api-catalog`, `/.well-known/ai-catalog.json`, and `/robots.txt` are mapped with `MapGet`, which matches GET only, so HEAD does not reach them. RFC 9727 section 2 (quoted from memory; web fetch was denied in this session) says a publisher "SHALL resolve an HTTPS HEAD request to /.well-known/api-catalog with a response including a Link header with the relation(s) defined in Section 3". The catalog's own responses carry no `Link: …; rel="api-catalog"`. `/robots.txt` answered HEAD as a static asset before this change and no longer does. Probe (the one targeted command; reason: confirm a `MapGet` discovery document on this stack does not answer HEAD): `curl -skI https://localhost:63610/.well-known/webmcp.json` against the Aspire host another worktree had running (pre-change code, same stack, also `MapGet`) returned 404, and GET on the same URL returned 200. No test sends HEAD.
- Suggestion: Map the three routes for GET and HEAD. Add `Link: </.well-known/api-catalog>; rel="api-catalog"` to the API Catalog response for both methods. Add a HEAD row per route to `WebServerOpenApiExcludedRoutes` (the served-route coverage test matches per method). Add tests: HEAD is 200 on the three routes, and the catalog HEAD carries the Link header. Confirm the wording at https://www.rfc-editor.org/rfc/rfc9727 section 2 first.
- Source: general
- Disposition notes: Fixed. `MapMethods(path, [GET, HEAD])` on the three routes; the API Catalog appends `Link: </.well-known/api-catalog>; rel="api-catalog"` (GET and HEAD); `WebServerOpenApiExcludedRoutes.DiscoveryDocument` emits a GET and a HEAD row per route; tests `ApiCatalog_Should_Link_Itself_On_Get_And_Head` and `Discovery_Documents_Should_Answer_Head`. RFC wording not re-fetched in this pass either.

### M2 — Severity: suggestion — Status: fixed
- File: tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs:25
- Description: The fifth Link value on `/` (`rel="ai-catalog"`) is beyond Requirement 1's four and is stated in Results, llms.txt, and the host-discovery skill, but no test asserts it. `HomeLinkRelations` and `ShouldCarryHomeLinks` cover four. The relation loop repeats the four exact-value assertions.
- Suggestion: Assert the `ai-catalog` Link value and drop the redundant loop.
- Source: general
- Disposition notes: Fixed. `ShouldCarryHomeLinks` asserts the `ai-catalog` value; `HomeLinkRelations` and its loop removed.

### M3 — Severity: suggestion — Status: fixed
- File: kanban/in-progress/575-001-app-discovery-surfaces-for-link-headers-api-catalog-ard-and-dynamic-robots-txt/task.md:100
- Description: `template-smoke` is recorded for the default variant only. The new test file adds an `#if(api)` / `#else` region, and AGENTS.md asks for `--matrix` on `#if flag` changes because CI runs the flag-off matrix only nightly. The region copies the sibling pattern, so the risk is low; the record does not cover the flag-off variants.
- Suggestion: Run `./bin/dev template-smoke --matrix` and record the result in `## Results`.
- Source: general
- Disposition notes: Fixed. `./bin/dev template-smoke --matrix` run and recorded in `## Results`.

### M4 — Severity: nit — Status: fixed
- File: source/container-apps/web/platform/identity-host/http-request-host-accessor-server.cs:27
- Description: The Design region that records the consumers of `X-Forwarded-Host` (point 3, "Narrow consumption") and the `PublicRequestOrigin` Purpose ("OpenAPI, mail, and link previews") do not name the discovery documents, which now read the forwarded origin through `LinkPreview.ResolveOrigin` and are public documents.
- Suggestion: Add the discovery documents to point 3 with the reason it is safe (the response goes to the requester; `Vary` names the origin headers), and name them in the `PublicRequestOrigin` Purpose.
- Source: general
- Disposition notes: Fixed. Point 3 of `HttpRequestHostAccessor` Design names `LinkPreview.ResolveOrigin` for the discovery documents with the safety reason; `PublicRequestOrigin` Purpose and Design name them.

## Evidence

- `evidence/app.png` (route `/`, signed out) — viewed. It is the home page: the page title "TimeWarp.Architecture" and the "Home" breadcrumb match the content (a Welcome card, "Built with", and "Account"). The header (logo, search, Ask Akili, theme toggle, account), the left navigation with Home selected, and the footer (Site map, version) are in their usual places. The Welcome copy names "agent discovery documents", which fits this change. The change adds a `<link rel="ai-catalog">` tag in the head and nothing visible, so an unchanged shell is the expected picture; `evidence/readme.md` says so and records that the tag is present in the DOM. No product-page defect found.

## Restatement check

`## Goal (implementer restatement)` matches Requirements 1-6. No misread. The fifth Link header (`ai-catalog`) is an addition beyond both, stated in Results (see M2).

## Not verified here

- Web fetch was denied, so the RFC 9727 wording in M1 is from memory, and the ARD entry media types (`application/agent-skills+json`, `application/a2a-agent-card+json`) and the scanner's handling of the `profile` parameter on `application/linkset+json` were not checked against the published scanner skills. The scanner run after deploy (task Notes criteria) settles those.
- `sitemap.xml` keeps root-relative `<loc>` values (as before this task) while robots.txt now gives an absolute `Sitemap:` URL. Out of scope here; noted for the parent task.

## Duplicates / conflicts

- One reviewer; nothing to collapse.
