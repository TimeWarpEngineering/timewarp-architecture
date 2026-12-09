# Round 1 — general
**Date:** 2026-12-09
**Scope reviewed:** `git diff master...HEAD` (28 files), plus the call sites `markdown-content-negotiation-server.cs`, `link-preview.cs` (`ResolveOrigin`), `App.razor`, `permission-ids-contracts.cs`, and `authorization-constants.cs`.

## Summary

The change adds an anonymous `GET/HEAD /.well-known/search` Markdown endpoint over a cached in-process corpus (`llms.txt`, `auth.md`, `index.md`, agent skills, anonymous `PageRegistry` pages, FastEndpoints operations), the four HTML `agent:` metas in `LinkPreviewMeta.razor`, a middleware that serves `/index.md` (and the Markdown twin of `/`) with the `agent:` front matter, and a website-only Poppy 0.1 manifest. The OpenAPI exclusions, `llms.txt`, `sitemap.xml`, `index.md`, the host-discovery skill, and its digest are updated. Status codes, media types, `Accept-Query`, `Retry-After`, and never-402 match the task and the restatement. The admin and developer filters hold for this repo's routes (`api/admin/...`) and permission ids (`admin.*`, `developer.*`). Risk is low. The findings are a Design region the change made stale, missing host-level test coverage of the operation and page parts of the index, and small doc and SSOT nits.

The restatement matches the task. No misread.

## Issues

### Issue 1 — Severity: suggestion
- File: source/container-apps/web/platform/agent-discovery/markdown-content-negotiation-server.cs:7
- Description: The Design region still says the negotiation middleware rewrites `/` to `/index.md` "so MapStaticAssets matches the .md file and emits Content-Type: text/markdown" and "Content lives under web-spa/wwwroot (SWA); middleware only rewrites." After this change, `AgentSearchAdvertisementMiddleware` (`agent-search-advertisement-server.cs`) answers every GET/HEAD `/index.md` itself, rewritten or direct, with an `agent:` block inserted. MapStaticAssets serves `/index.md` only when the file or the origin cannot be resolved. A maintainer who reads this Design region gets the wrong picture of who serves the twin and why its bytes differ from the file.
- Suggestion: Update that Design region to say the rewritten path is served by `UseAgentSearchAdvertisement` (task 575-003) with the `agent:` front matter, and that MapStaticAssets is only the fallback.
- Status: open

### Issue 2 — Severity: suggestion
- File: tests/container-apps/web/web-server-integration-tests/agent-readiness-tests.cs:287
- Description: Requirement 1 puts OpenAPI operations and public page summaries in the index and keeps admin, developer, and internal routes out. The unit runfile covers the filter predicates (`IsPublicPage`, `IsPublicOperation`) on literal strings only. No test exercises `WebAgentSiteSearchCorpus.AddOperations` or `AddPages` against the real host. `AddOperations` silently indexes nothing if `EndpointDefinition` metadata is missing or `EndpointDataSource` resolves empty, and `?q=passkey` would still pass from `auth.md` alone. Nothing would catch an `/api/admin/...` operation leaking into results if a later route or policy name stops matching the filters.
- Suggestion: Add agent-readiness cases on the real host. A query that only a public FastEndpoints operation or an anonymous page can match should return a hit on that path (for example an `/api/` path). `?q=admin` (or `?q=principals`) should return no `/api/admin` or `/Developer` path.
- Status: open

### Issue 3 — Severity: nit
- File: source/container-apps/web/platform/agent-discovery/agent-discovery-endpoints-server.cs:22
- Description: The Design region says Poppy's "domain is the request host with one leading www. removed", and `llms.txt` says "Organization name and domain come from the request." `ServePoppy` uses `LinkPreview.ResolveOrigin`, which returns the configured `SiteMetadata.BaseUrlUri` first and uses the request only when none is set. That precedence is the right one, since it is the same origin as the canonical tag, but the docs state the narrower rule. (The organization name comes from `BrandOptions`, not the request.)
- Suggestion: Say "the public origin (configured `SiteMetadata` base URL, else the request host) with one leading www. removed" in the Design region and in `llms.txt`, and "name from the brand".
- Status: open

### Issue 4 — Severity: nit
- File: source/container-apps/web/projects/web-spa/wwwroot/sitemap.xml:66
- Description: `sitemap.xml`, `llms.txt`, and `index.md` link the bare `/.well-known/search`, which answers 400 without `q`. A 200 search response also sends `X-Robots-Tag: noindex`, so the sitemap asks crawlers to index a URL that is a 400 for them. Requirement 5 explicitly asks for the sitemap entry.
- Suggestion: None required. The task text asks for it. A later pass could point the human-facing links at a sample query (`?q=passkey`).
- Status: open

### Issue 5 — Severity: nit
- File: source/container-apps/web/platform/agent-discovery/agent-site-search-application.cs:87
- Description: `IsPublicPage` compares against the literal `"Anonymous"`, and `IsPublicOperation` hard-codes the `"admin."` and `"developer."` prefixes. These duplicate `AuthorizationConstants.Policies.Anonymous` and the `PermissionIds` group prefixes (`PermissionIds.Prefix`, `PermissionIds.GroupsByPrefix`). `PermissionIds` is already used by platform code (`platform/authorization/*`). AGENTS.md: "When two things must agree, generate one from the other or add a build check." If a permission group is renamed, the search filter silently stops excluding it.
- Suggestion: Derive the excluded prefixes from `PermissionIds` (prefix `admin` / `developer` through `PermissionIds.Prefix`). Use the `Anonymous` policy constant if web-application can reach it. If it cannot, cite it in the Design region and add an assertion in the runfile that ties the literal to the constant.
- Status: open
