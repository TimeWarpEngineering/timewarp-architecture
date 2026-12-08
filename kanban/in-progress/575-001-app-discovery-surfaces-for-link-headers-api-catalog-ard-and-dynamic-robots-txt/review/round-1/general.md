# Round 1 — general
**Date:** 2026-12-08
**Scope reviewed:** branch vs merge-base `89c9785c1`: the five new files under `source/container-apps/web/platform/agent-discovery/`, `web-server` (`program.cs`, `App.razor`, `link-preview.cs`, `web-server-open-api-excluded-routes.cs`), `web-spa/wwwroot` (robots.txt removal, sitemap.xml, llms.txt, index.md, host-discovery skill and index digest), `agent-readiness-tests.cs`, the `## Results` / `### How to validate` record, and `evidence/app.png`.

## Summary

The change adds a Link-header middleware on `/`, three generated documents (`/.well-known/api-catalog`, `/.well-known/ai-catalog.json`, `/robots.txt`) that build absolute URLs from `LinkPreview.ResolveOrigin`, the `<link rel="ai-catalog">` head tag, and a 10-test integration suite. The code matches Requirements 1-6 and the implementer restatement for GET. Path constants have one source, the ingress catch-all already forwards the new paths to web-server with `X-Forwarded-Host` set, and the recorded gates cover the default variant. One contract gap: the three new routes are `MapGet`, so they do not answer HEAD. The rest is test and record coverage.

Checked and found fine: pipeline order (Link middleware before the markdown rewrite, so both variants get the headers); `Results.Text` keeps the `profile` parameter and adds no charset; `BrandOptions.ProductName` is validated non-empty, so `AiCatalog.Render` cannot throw on it; `did:web` port encoding; 12 bot groups plus `*` with 13 Content-Signal lines, same text as the deleted static file; no other reader of the static `robots.txt` (service worker, csproj, YARP, skills, template config); the new routes carry `See: /llms.txt` and llms.txt names them; PRs merge between release tags without a version bump, so no `<Version>` change is owed here.

Not verifiable in this session: `WebFetch` was denied, so the RFC 9727 wording in Issue 1 is quoted from memory, and the ARD entry media types (`application/agent-skills+json`, `application/a2a-agent-card+json`) and the scanner's tolerance of the `profile` parameter on `application/linkset+json` were not checked against the published scanner skills. The scanner run after deploy (task Notes criteria) is the proof for those.

## Issues

### Issue 1 — Severity: bug
- File: source/container-apps/web/platform/agent-discovery/agent-discovery-endpoints-server.cs:32
- Description: The API Catalog, the ARD catalog, and robots.txt are mapped with `MapGet`, which matches GET only. A HEAD request does not reach them. RFC 9727 section 2 (quoted from memory, web fetch was denied here) says a publisher "SHALL resolve an HTTPS HEAD request to /.well-known/api-catalog with a response including a Link header with the relation(s) defined in Section 3", and Requirement 1 cites RFC 9727 section 3. The GET response also carries no `Link: …; rel="api-catalog"`. For `/robots.txt` this is a behavior change: the deleted static asset answered HEAD through `MapStaticAssets`, the generated route does not. Targeted command (the one allowed probe, reason: confirm a `MapGet` discovery document on this stack does not answer HEAD): `curl -skI https://localhost:63610/.well-known/webmcp.json` and the same URL with GET, against the Aspire host another worktree already had running (pre-change code, same stack; `WebMcpDiscoveryEndpoint` is also `MapGet`). Result: HEAD 404, GET 200 (same on 63611). No test in `agent-readiness-tests.cs` sends HEAD.
- Suggestion: Map the three routes for GET and HEAD (`MapMethods`). On the API Catalog response (GET and HEAD) add `Link: </.well-known/api-catalog>; rel="api-catalog"`. The served-route coverage test matches per method, so `WebServerOpenApiExcludedRoutes` needs a HEAD row per route. Add tests: HEAD is 200 on all three, and the catalog HEAD carries the Link header. Confirm the RFC wording at https://www.rfc-editor.org/rfc/rfc9727 section 2 before fixing.
- Status: open

### Issue 2 — Severity: suggestion
- File: tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs:25
- Description: The middleware sends five Link values. The fifth, `</.well-known/ai-catalog.json>; rel="ai-catalog"; type="application/json"`, is beyond Requirement 1's four and is stated in Results, llms.txt, and the host-discovery skill. No test asserts it: `HomeLinkRelations` lists four relations and `ShouldCarryHomeLinks` checks four values. Dropping that header would leave three documents wrong with a green suite. The relation loop also repeats the four exact-value assertions above it.
- Suggestion: Assert the `ai-catalog` Link value in `ShouldCarryHomeLinks` and drop the redundant relation loop (or keep one of the two forms).
- Status: open

### Issue 3 — Severity: suggestion
- File: kanban/in-progress/575-001-app-discovery-surfaces-for-link-headers-api-catalog-ard-and-dynamic-robots-txt/task.md:100
- Description: The record shows `./bin/dev template-smoke` on the default variant only. `agent-readiness-tests.cs` adds an `#if(api)` / `#else` region, and AGENTS.md says to add `--matrix` for `#if flag` changes because CI runs the flag-off matrix only nightly. The `#else` branch (`HostGraphFactory.CreateWebAsync`) and the new unconditional web-server files have no recorded flag-off run. The region copies the pattern of the sibling test files, so the risk is low, but the record does not cover it.
- Suggestion: Run `./bin/dev template-smoke --matrix` and record the result in `## Results`.
- Status: open

### Issue 4 — Severity: nit
- File: source/container-apps/web/platform/identity-host/http-request-host-accessor-server.cs:27
- Description: The Design region that records why reading `X-Forwarded-Host` is safe lists its consumers ("Narrow consumption", point 3): RP-ID selection, `HttpAppBaseUrlAccessor.GetRequestOrigin` for mail and link-preview URLs, and the self-call handler. The discovery documents are a new consumer through `LinkPreview.ResolveOrigin`, and they are public, cacheable documents, not a tag in one person's page. `public-request-origin.cs` Purpose ("OpenAPI, mail, and link previews") has the same gap. The new endpoints' Design region explains `Vary` but the recorded trust argument does not name the new use.
- Suggestion: Add the discovery documents to the consumer list in point 3 with the one-line reason (the response goes to the requester; `Vary` keeps a shared cache from crossing hosts), and name them in the `PublicRequestOrigin` Purpose.
- Status: open
