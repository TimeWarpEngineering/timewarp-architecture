# Site map page lists every destination the signed-in person can open

## Goal (implementer restatement)

Add a public, registry-driven Site map page at `/SiteMap` in `web-spa` (`features/application/pages/SiteMapPage.razor`, `.razor.cs`, `.razor.css`) backed by a pure grouping helper (`features/application/navigation/site-map-groups.cs`) over `NavigationDestinations.ForAsync` (the same policy-filtered `PageRegistry.All` source that Ctrl-K and the agent `site_map` tool use, with no new source generator output). Group destinations by each page's first `[Nav]` `NavGroup` in enum declaration order (falling back to the group's enum name when `GroupTitle` is blank, such as `NavGroup.Main`), ordered by `Order` within each group, listing any page in multiple groups once under its first group and placing navigable pages with no `[Nav]` last under one `"Other"` heading. Render each entry's title, route, and description with `<RouteLink>` so navigation dispatches `RouteState.ChangeRoute` (`tw-blazor`, no TWA0050 opt-out) using isolated CSS with role/spacing tokens only (`tw-blazor-css-strategy`). Because task 557 has landed, declare `[Page("/SiteMap", Navigable = true, Description = ...)]` (anonymous default) and `[Nav(NavGroup.Footer, Order = 2)]` so `/SiteMap` is reachable from the shell footer both signed in and signed out.

**Acceptance criteria:**
- `/SiteMap` lives under `web-spa/features/application/pages/` (`TimeWarp.Architecture.Features.Applications`) with `[Page("/SiteMap", Navigable = true, Description = ...)]` and `[Nav(NavGroup.Footer, Order = 2)]` (anonymous default; no new generator output).
- `SiteMapGroups` builds ordered groups directly from `NavigationDestinations.ForAsync`: groups ordered by `NavGroup` declaration order (`GroupOrder`), items within each group by `Order`, multi-group pages (e.g. `FeedbackListPage`) listed once under their first `[Nav]` group, unplaced navigable pages last under one `"Other"` heading, empty groups omitted.
- `SiteMapPage.razor` renders each group in a `<Section>` with each entry's title (via `<RouteLink>`, dispatching `RouteState.ChangeRoute`), route, and description, styled in `SiteMapPage.razor.css` with role/neutral/spacing tokens only.
- Signed out, `/SiteMap` renders the public destinations (`/` and `/SiteMap`); signed in, it renders every permitted destination for that principal and refreshes when `AuthenticationState` changes.
- Tests verify `SiteMapPage`'s rendered entries equal `NavigationDestinations.ForAsync` for an admin, a plain user, a developer, and signed out, plus unit coverage of multi-group deduplication, unplaced `"Other"` grouping, and group/item ordering, plus existing footer/navigation tests updated for the new anonymous footer page.
- Playwright browser proof (in-process host, no Aspire AppHost) verifies footer navigation to `/SiteMap`, clicking destination links via `RouteState.ChangeRoute`, and captures signed-in (`evidence/site-map-page.png`) and signed-out (`evidence/site-map-page-signed-out.png`) screenshots.
- `./bin/dev build` (0 warnings / 0 errors), targeted unit/render/Playwright tests, `./bin/dev template-smoke` (default and `SmokeNoPostgres`), and `ganda repo audit` all pass.

## Depends on

- 556

## Description

After task 556 a `Navigable` page may be in no menu. A person can then reach it only through
Ctrl-K. The agent already has a full list: `features/application/agent/agent-site-map.cs` builds
its site map from `NavigationDestinations`, the policy-filtered registry. There is no page that
shows a person the same list.

Steven asked on 2026-12-02 for a site map page.

Paths are under `source/container-apps/web/projects/web-spa/`.

## Requirements

- Add a Site map page at `/SiteMap`. It lists every `NavigationDestinations` entry the current
  principal may open, with its title and description, and each entry navigates to its page.
- Entries are grouped by `NavGroup` in the enum's declaration order, then `Order`. Pages with no
  `[Nav]` come last under one heading. A page in two groups is listed once, under its first.
- The list comes from the same source as the agent's site map and the Ctrl-K pages, so the
  three cannot differ. Add a test that the page's entries equal `NavigationDestinations` for the
  same principal.
- Signed out, the page shows the public destinations.
- The page is `Navigable` and reachable from a menu. If task 557 has landed, put it in the
  footer group. If not, put it in the account menu and say so in `## Results`.
- No new generator output: the page is a component over the existing registry.
- Follow `tw-feature-placement` for where the page lives, and `tw-blazor` for navigation as a
  TimeWarp.State action.

## Checklist

- [x] `/SiteMap` page grouped by `NavGroup`, policy filtered
- [x] Test: entries equal `NavigationDestinations` for an admin, a plain user, and signed out
- [x] Reachable from a menu
- [x] `dev build` 0 warnings 0 errors, `dev template-smoke`, `ganda repo audit`
- [x] Evidence screenshots signed in and signed out

## Session

- Created: 1b3df116-dfdf-4057-8b87-e407247d6cd9 (2026-12-02)
- Implemented: c8d3d856-2690-452e-b8d0-9de34f56b7c0 (2026-12-02) — added `SiteMapGroups` (`features/application/navigation/site-map-groups.cs`) and `SiteMapPage` (`features/application/pages/SiteMapPage.razor`, `.razor.cs`, `.razor.css`) at `/SiteMap` in `NavGroup.Footer` (`Order = 2`, task 557 landed), added render/unit and Playwright tests proving 1-to-1 agreement with `NavigationDestinations.ForAsync` across principals, updated footer/navigation tests for the new anonymous footer page, verified `SmokeDefault` and `SmokeNoPostgres`, and captured signed-in and signed-out evidence screenshots.
- Implement oracle: implemented by implementer-antigravity (antigravity, vendor google, model gemini-4-neon-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-02T07:10:23Z
- Evidence-gate pass: 2d8abefd-0f70-4025-85ac-c65a77441389 (2026-12-02) — moved the explicit `PageRegistry.All` `SiteMapPage` check from `page-registry-tests.cs` into `site-map-page-tests.cs` and reverted the redundant 1-word edit to `page-registry-tests.cs` (which `ganda`'s walk evidence gate false-positived as a page registry expecting `evidence/page-registry-tests.png`, while `page-registry-tests.cs` already covers `SiteMapPage` via `Include_Every_Navigation_Destination` and `Carry_Well_Formed_Static_Entries` and passes 7/7 unmodified). Re-ran `./bin/dev build`, `site-map-page-tests.cs`, `page-registry-tests.cs`, and `ganda repo audit`.
- Implement oracle: implemented by implementer-antigravity (antigravity, vendor google, model gemini-4-neon-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-02T07:19:28Z

- Review oracle round 1: Claude Opus 5.5 (ganda task work review node), effort 3, roster general, max-turns 200; session id not exposed. Opened M1–M3, fix pass requested (2026-12-02)
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session a19925a7-6d28-42cb-a82e-dd3729b379a2, max-turns 200, artifacts general.md, merged.md — 2026-12-02T07:22:00Z
- Fix pass (round 1 M1–M3): cc8fb11d-37ae-4a17-81b8-f29947db5c26 (2026-12-02) — addressed M1 (`NavGroup.Footer` now sets `Title = "Resources"` in `nav-group.cs`, `SiteMapGroups` falls back from blank `GroupTitle` to `UntitledGroupHeading = "General"` instead of `GroupName`), M2 (expanded `site-map-playwright-tests.cs` viewport height dynamically to 1280×2305 before capturing `site-map-page.png` so all six sections plus footer are visible and updated captions), and M3 (removed duplicated `WaitInteractiveAsync` and `WaitProfileLoadedAsync` in `site-map-playwright-tests.cs`, reusing `NarrowShellLayoutMetrics`). Re-ran `./bin/dev build`, `site-map-page-tests.cs`, `navigation-destinations-tests.cs`, `site-map-playwright-tests.cs`, and `ganda repo audit`.
- Review oracle round 2: Claude Opus 5.5 (ganda task work review node), effort 2, roster general, max-turns 120; session id not exposed. Re-verified M1–M3 as fixed, no new findings, disposition clean (2026-12-02)

## Results

### Summary of changes and design notes

- **Grouping helper (`features/application/navigation/site-map-groups.cs`):**
  - `SiteMapGroups.ForAsync(ClaimsPrincipal, IAuthorizationService)` delegates directly to `NavigationDestinations.ForAsync(user, authorizationService)` — the exact same policy-filtered `PageRegistry.All` source read by `CommandPaletteRoster` (Ctrl-K) and `AgentSiteMap` (agent `site_map` / `navigate`), with no new source generator output.
  - `SiteMapGroups.Group(IEnumerable<PageRegistryEntry>)` places each entry once under its first `[Nav]` placement (`NavPlacements[0]`, matching `PageRegistry.All` and `AgentSiteMap`), orders placed groups by `NavGroup` declaration order (`GroupOrder`), orders pages within each group by `Order`, falls back to `UntitledGroupHeading` (`"General"`) when `GroupTitle` is empty (`NavGroup.Main` → `"General"`), omits empty groups, and places navigable pages with no `[Nav]` last under one `"Other"` heading ordered by route. `NavGroup.Footer` sets `[NavGroupIn(NavPlacement.Footer, Title = "Resources")]` so every section heading describes the pages rather than screen placement, with no new generator output.
- **Site map page (`features/application/pages/SiteMapPage.razor`, `SiteMapPage.razor.cs`, `SiteMapPage.razor.css`):**
  - Placed in `features/application/pages/` (`TimeWarp.Architecture.Features.Applications`, platform tier per `tw-feature-placement` / `tw-slice-isolation`).
  - Declares `[Page("/SiteMap", Navigable = true, Description = "Every page you can open in this application, grouped by section.")]` (anonymous default policy so signed-out visitors see the public destinations) and `[Nav(NavGroup.Footer, Order = 2)]` (task 557 landed `NavPlacement.Footer` / `NavGroup.Footer`, after `FeedbackListPage` at `Order = 1`), keeping `/SiteMap` reachable from the shell footer both signed in and signed out while staying out of the sidebar and account menu.
  - Renders each group in a shared `<Section>` card with each entry's `<RouteLink>` title (dispatches `RouteState.ChangeRoute`, `tw-blazor` / TWA0050-clean with no opt-out), route, and description; re-reads only when the cascaded `AuthenticationState` task changes.
  - Styled exclusively in `SiteMapPage.razor.css` with role, neutral, type, and spacing tokens (`--twe-link`, `--twe-link-hover`, `--twe-focus-ring`, `--twe-rule`, `--twe-ink-2`, `--twe-muted`, `--twe-font-mono`, `--twe-text-*`, `--twe-space-*`) and anchored `::deep` for `RouteLink`'s child anchor (`tw-blazor-css-strategy`).
- **Tests updated and added:**
  - Added `tests/container-apps/web/web-spa-integration-tests/features/application/site-map-page-tests.cs` (renders `SiteMapPage` via `HtmlRenderer` for administrator, plain user, developer, and anonymous principals and verifies `PageRegistry.All` registration plus rendered routes/titles/descriptions equal `NavigationDestinations.ForAsync`; plus unit test of `SiteMapGroups.Group` for declaration order, item order, multi-group deduplication, blank `GroupTitle` fallback, and trailing `"Other"` unplaced pages).
  - Updated `navigation-destinations-tests.cs`, `navigation-destinations-test-fixture.cs`, `narrow-shell-render-tests.cs`, and `narrow-shell-playwright-tests.cs` (plus extracted DOM wait helpers into `narrow-shell-layout-metrics.cs` to stay under TWA0038's 500-line limit) to cover `SiteMapGroups` agreement and the new anonymous `/SiteMap` footer link (while retaining a deny-all authorization test verifying the empty-footer badge invariant). `page-registry-tests.cs` remains unmodified and passes 7/7 (covering `SiteMapPage` via `Include_Every_Navigation_Destination` and `Carry_Well_Formed_Static_Entries`).
  - Added `tests/container-apps/web/web-spa-playwright-tests/site-map-playwright-tests.cs` (in-process web host, no Aspire AppHost) verifying footer click navigation to `/SiteMap`, rendered groups/routes, `RouteState.ChangeRoute` link navigation, zero horizontal overflow, and capturing signed-in and signed-out screenshots.

### Evidence

- [evidence/site-map-page.png](evidence/site-map-page.png) — `/SiteMap` at 1280×2305 (signed-in developer+admin): reached via the footer `Site map` link; breadcrumb `Home / Site map`, all six sections visible in `NavGroup` declaration order with reader-facing headings (`General`, `Account` with `Feedback` listed once, `Admin`, `Demos`, `Developer`, `Resources` with `Site map`), and footer links `Feedback` + `Site map`.
- [evidence/site-map-page-signed-out.png](evidence/site-map-page-signed-out.png) — `/SiteMap` at 1280×800 (anonymous signed-out): reached via the footer `Site map` link; shows only the public destinations under `General` (`Home`) and `Resources` (`Site map`), with the footer showing only `Site map`.
- [evidence/readme.md](evidence/readme.md) — evidence manifest.

### Gates

- `./bin/dev build` — passed (0 warnings, 0 errors; client-name scan passed).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/site-map-page-tests.cs` — passed (5/5; MTP test project, not standalone runfile).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/navigation-destinations-tests.cs` — passed (10/10; MTP test project, not standalone runfile).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/page-registry-tests.cs` — passed (7/7; MTP test project, not standalone runfile).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/command-palette-tests.cs` — passed (46/46; MTP test project, not standalone runfile).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/components/narrow-shell-render-tests.cs` — passed (4/4; MTP test project, not standalone runfile).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/configuration/brand-options-tests.cs` — passed (10/10; MTP test project, not standalone runfile).
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/site-map-playwright-tests.cs` — passed (1/1; real Chromium signed-in and signed-out, in-proc host, no Aspire AppHost; MTP test project, not standalone runfile).
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs` — passed (2/2; real Chromium at 360px and 1280px, signed-in and signed-out; MTP test project, not standalone runfile).
- `./bin/dev template-smoke` — passed (`SmokeDefault`, 0 warnings / 0 errors; initial implement pass).
- `./bin/dev template-smoke --variant SmokeNoPostgres` — passed (`SmokeNoPostgres`, 0 warnings / 0 errors; initial implement pass).
- Fix pass (M1–M3) gates:
  - `./bin/dev build` — passed (0 warnings, 0 errors; client-name scan passed).
  - `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/site-map-page-tests.cs` — passed (5/5; MTP test project, not standalone runfile).
  - `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/navigation-destinations-tests.cs` — passed (10/10; MTP test project, not standalone runfile).
  - `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/site-map-playwright-tests.cs` — passed (1/1; real Chromium signed-in 1280×2305 full-page evidence and signed-out 1280×800, in-proc host, no Aspire AppHost; MTP test project, not standalone runfile).
  - `ganda repo audit` — passed (43 passed, 0 failed, 1 warning: pre-existing `vscode-window-icon`).

### Review

- Round 1 (2026-12-02): effort 3, roster `general`. The open findings are M1 (suggestion: site map
  headings "Main" and "Footer" are internal layout names), M2 (suggestion: the signed-in screenshot
  shows only Main and Account, but its caption lists six sections), and M3 (nit: duplicated
  Playwright wait helpers). Counts: 0 bug, 2 suggestion, 1 nit, all open. Disposition is pending a
  fix pass. Files: `review/review-framework.md` and `review/round-1/{general,merged}.md`.
- Fix pass be169ee20 addressed M1–M3.
- Round 2 (2026-12-02): effort 2, roster `general`. The round re-checked the fix delta
  `eebb8bc4c..be169ee20` and both evidence screenshots. M1, M2, and M3 are fixed, and there are no
  new findings.
- **Final counts:** bug 0; suggestion 2 fixed; nit 1 fixed; 0 wontfix; 0 open.
- **Disposition:** `clean`, after 2 rounds.
- **Files:** `review/review-framework.md`, `review/round-2/merged.md` (the last merged round), and
  `review/disposition.md`.

### How to validate

- **Smoke:** Run `./bin/dev build`, then `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/site-map-page-tests.cs tests/container-apps/web/web-spa-integration-tests/features/application/navigation-destinations-tests.cs tests/container-apps/web/web-spa-integration-tests/components/narrow-shell-render-tests.cs tests/container-apps/web/web-spa-playwright-tests/site-map-playwright-tests.cs` (in-proc host, no Aspire AppHost).
- **Expect:** Build passes with 0 warnings / 0 errors; `/SiteMap` is reachable from the shell footer (`NavGroup.Footer`, `Order = 2`) both signed in and signed out; its rendered entries (routes, titles, descriptions) equal `NavigationDestinations.ForAsync` for administrator, plain user, developer, and signed-out principals; groups render in `NavGroup` declaration order then `Order` with multi-group pages (`Feedback`) listed once under their first group (`Account`) and unplaced navigable pages last under `"Other"`; clicking any entry navigates via `RouteState.ChangeRoute`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Done
## Notes

Do not run this worktree's Aspire AppHost. Worktree AppHosts share user secrets, and a worker
run rewrote the local postgres password before. Use the page-test host or a Playwright test
file. If the evidence gate needs a running app, stop and say so in `## Notes`.
