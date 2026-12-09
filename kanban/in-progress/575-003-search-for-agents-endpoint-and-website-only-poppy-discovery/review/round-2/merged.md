# Round 2 — merged findings
**Date:** 2026-12-09
**Sources:** general
**Scope:** fix delta `0bfea5778..c449e1850` (commit c57a5bc35)

## Counts

Carried round-1 IDs plus new round-2 findings (none):

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 1 |

## Resolved prior

- **M1 — suggestion — fixed.** Verified. The `markdown-content-negotiation-server.cs` Design region names `UseAgentSearchAdvertisement` as the server of GET/HEAD `/index.md` and MapStaticAssets as the fallback.
- **M2 — suggestion — fixed.** Verified. agent-readiness adds `Search_Should_Index_A_Public_Operation` (`?q=agent-chat` → `](/api/agent-chat/`), `Search_Should_Index_An_Anonymous_Page` (`?q=grouped by section` → `](/SiteMap)`), and `Search_Should_Keep_Admin_And_Developer_Paths_Out_Of_Results`. Neither query string occurs in the static corpus files, so these hits prove that the operation index and the page index load.
- **M3 — nit — fixed.** Verified. The Poppy Design region and the `llms.txt` row say: public origin (configured base URL, else the request host), one leading `www.` removed, name from the brand.
- **M4 — nit — wontfix.** Unchanged from round 1. Requirement 5 asks for the bare `/.well-known/search` in `sitemap.xml`.
- **M5 — nit — fixed.** Verified. The prefixes come from `PermissionIds.Prefix(PermissionIds.AdminAccess / DeveloperAccess)`, and the page policy is compared to `AuthorizationConstants.Policies.Anonymous`. Behavior is the same as before for every id in the current catalog. The unit test adds `AdminRolesRead`, `DeveloperClaimsRead` (excluded), and `FeedbackRead` (public).

## Issues

No new findings.

## Duplicates / conflicts

- None. Single reviewer.

## Recorded gates

- The fix-pass `## Results` records `./bin/dev build` passing (0 warnings, 0 errors), the unit runfile passing, and agent-readiness passing (21 tests). That covers the delta. No gate was re-run by the reviewer. The read-only `rg` check named in `general.md` is not a gate.

## Evidence

- Viewed `evidence/link-preview-meta.png`. The page is titled "TimeWarp.Architecture — LinkPreviewMeta head" and its subtitle says it shows the server-rendered head from `GET /` on `http://127.0.0.1:5197/`, anonymous, with `{query}` literal. The title matches the content. After the existing charset, viewport, title, description, og, twitter, and canonical tags, the page lists the four new metas in order: `agent:instructions` (Search for Agents copy), `agent:endpoint` = `http://127.0.0.1:5197/.well-known/search?q={query}` (with `{query}` not percent-encoded), `agent:method` = `GET`, and `agent:documentation` = the Cloudflare docs URL. Placement and copy match Requirement 3. The fix delta did not touch `LinkPreviewMeta.razor`, so this capture still reflects the current head. The trailing second `<title>` comes from `HeadOutlet` and predates this task, as noted in round 1.
