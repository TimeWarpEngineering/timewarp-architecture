# Round 1 — merged findings
**Date:** 2026-12-09
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 1 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/platform/agent-discovery/markdown-content-negotiation-server.cs:7
- Description: The Design region still says MapStaticAssets serves the rewritten `/index.md` and that the middleware only rewrites. `AgentSearchAdvertisementMiddleware` now serves every GET/HEAD `/index.md`, with the `agent:` front matter inserted, and MapStaticAssets is only the fallback.
- Suggestion: Update that Design region to name `UseAgentSearchAdvertisement` (task 575-003) as the server of the twin and MapStaticAssets as the fallback.
- Source: general (Issue 1)
- Disposition notes: fixed — Design region names UseAgentSearchAdvertisement as the server of /index.md and MapStaticAssets as the fallback (fix pass).

### M2 — Severity: suggestion — Status: fixed
- File: tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs:287
- Description: No host-level test covers the operation and page parts of the index (`WebAgentSiteSearchCorpus.AddOperations`, `AddPages`) or shows that admin and developer operations stay out of real results. `?q=passkey` passes on `auth.md` alone, so an empty operations index or an admin leak would go unseen.
- Suggestion: Add agent-readiness cases. A query only a public operation or anonymous page matches returns that path. `?q=admin` (or `?q=principals`) returns no `/api/admin` or `/Developer` path.
- Source: general (Issue 2)
- Disposition notes: fixed — agent-readiness adds Search_Should_Index_A_Public_Operation (?q=agent-chat), Search_Should_Index_An_Anonymous_Page (?q=grouped by section → /SiteMap), and Search_Should_Keep_Admin_And_Developer_Paths_Out_Of_Results (admin, principals, claims, roles) (fix pass).

### M3 — Severity: nit — Status: fixed
- File: source/container-apps/web/platform/agent-discovery/agent-discovery-endpoints-server.cs:22
- Description: The Poppy Design region and `llms.txt` say the domain (and, in `llms.txt`, the name) come from the request. `ResolveOrigin` prefers the configured `SiteMetadata` base URL, and the name comes from `BrandOptions`.
- Suggestion: Reword both to "the public origin (configured base URL, else the request host), one leading www. removed; name from the brand".
- Source: general (Issue 3)
- Disposition notes: fixed — Poppy Design region and llms.txt now say public origin (configured base URL, else request host), one leading www. removed, name from the brand (fix pass).

### M4 — Severity: nit — Status: wontfix
- File: source/container-apps/web/projects/web-spa/wwwroot/sitemap.xml:66
- Description: The sitemap, `llms.txt`, and `index.md` link the bare `/.well-known/search`, which is a 400 without `q`. A 200 search also sends `X-Robots-Tag: noindex`.
- Suggestion: Optional later: point the human-facing links at `?q=passkey`.
- Source: general (Issue 4)
- Disposition notes: wontfix — Requirement 5 explicitly asks for `/.well-known/search` in `sitemap.xml`, and the scanner checks target that path. Decided by the review oracle (round 1).

### M5 — Severity: nit — Status: fixed
- File: source/container-apps/web/platform/agent-discovery/agent-site-search-application.cs:87
- Description: The literal `"Anonymous"` and the `"admin."` / `"developer."` prefixes duplicate `AuthorizationConstants.Policies.Anonymous` and the `PermissionIds` group prefixes. If a permission group is renamed, admin or developer operations silently stop being excluded. AGENTS.md: two things that must agree are generated from one another or build-checked.
- Suggestion: Derive the prefixes from `PermissionIds` (`PermissionIds.Prefix`). Use the `Anonymous` constant if web-application can reach it. If it cannot, add a runfile assertion that ties the literal to it.
- Source: general (Issue 5)
- Disposition notes: fixed — prefixes come from PermissionIds.Prefix(AdminAccess / DeveloperAccess); IsPublicPage takes a bool and the web-server corpus compares to AuthorizationConstants.Policies.Anonymous (fix pass).

## Duplicates / conflicts

- None. Single reviewer.

## Recorded gates

- `## Results` records `./bin/dev build` (0 warnings, 0 errors) and targeted `./bin/dev test` passes for the new unit runfile, the markdown negotiation runfile, agent-readiness, both OpenAPI coverage classes, link-preview, and link-preview-meta. That covers the changed files. `template-smoke` was not run. The change adds no `#if` flag regions, so the default-variant PR CI smoke covers it. `ganda repo audit` is the host audit node. The reviewer ran no build, test, audit, or hook.
- Targeted read-only check (not a gate): `grep -oi` word counts over `llms.txt`, `auth.md`, and `index.md`, run to see whether the all-terms substring ranking would return nothing for typical natural-language queries, as the `agent:instructions` copy invites. The common query words occur in those large documents, so this was not raised as a finding.

## Evidence

- Viewed `evidence/link-preview-meta.png`: a code-style page titled "TimeWarp.Architecture — LinkPreviewMeta head" with the subtitle "Server-rendered head from GET / on http://127.0.0.1:5197/. Anonymous. {query} stays literal." The title matches the content. It lists the server-rendered head: charset, viewport, title, description, the og and twitter tags, canonical, then the four new metas in component order after canonical: `agent:instructions` (the Cloudflare Search for Agents copy), `agent:endpoint` = `http://127.0.0.1:5197/.well-known/search?q={query}` with `{query}` not percent-encoded, `agent:method` = `GET`, and `agent:documentation` = the Cloudflare docs URL. Placement and copy match Requirement 3 and `LinkPreviewMeta.razor`. The second `<title>` at the bottom comes from `HeadOutlet` after the static `App.razor` `<title>` and predates this change. It is not a finding here.
- `evidence/home.png` is listed in `evidence/readme.md`. The prompt named only `link-preview-meta.png`, and the home shell is unchanged by this diff, so it was not judged.
