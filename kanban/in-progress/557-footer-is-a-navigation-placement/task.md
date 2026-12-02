# Footer is a navigation placement

## Goal (implementer restatement)

Extend the typed navigation placement model from task 556 so the app shell footer in `TimeWarpPage.razor` is a registry-driven navigation placement (`NavPlacement.Footer` / `NavGroup.Footer`). Add `NavPlacement.Footer` to `TimeWarp.Architecture.Attributes`, add `NavGroup.Footer` in `web-spa`, give `FeedbackListPage` a second `[Nav(NavGroup.Footer, Order = 1)]` attribute while keeping it in `NavGroup.Account`, and render permitted footer destinations in `Order` inside `<footer class="twe-footer">` using `NavigationDestinations.ForPlacementAsync` and `RouteLink` (dispatches `RouteState.ChangeRoute`, matching task 556's TimeWarp.State navigation form with no TWA0050 opt-out). When a principal may open no footer pages, omit the link row while keeping the render mode badge in its left corner; at 360px wide, wrap footer links without horizontal scroll or covering page content using isolated CSS and role tokens only. Update Design regions, `skills/tw-blazor-layout/SKILL.md`, generator/integration/Playwright tests, and capture 1280px and 360px evidence screenshots.

**Acceptance criteria:**
- `NavPlacement.Footer` exists in `TimeWarp.Architecture.Attributes` and `NavGroup.Footer` uses `[NavGroupIn(NavPlacement.Footer)]` in `web-spa/features/application/navigation/nav-group.cs`.
- `FeedbackListPage` declares both `[Nav(NavGroup.Account, Order = 4)]` and `[Nav(NavGroup.Footer, Order = 1)]`, appearing in both the account menu and the footer (and staying out of the sidebar). Task 558 has not landed yet, so Site map is left to 558.
- `TimeWarpPage.razor` queries `NavigationDestinations.ForPlacementAsync(user, AuthorizationService, NavPlacement.Footer)` (policy-filtered, ordered, re-read when `AuthenticationState` changes) and renders a `<nav>` row of `<RouteLink>` items (no hand-written footer links; left-click dispatches `RouteState.ChangeRoute`, matching task 556's action-based navigation form without TWA0050 opt-out).
- When `FooterDestinations` is empty (signed out or lacking permission), no footer link `<nav>` is rendered and the render mode badge keeps its place.
- Styles live in `TimeWarpPage.razor.css` using role and spacing tokens only (`tw-blazor-css-strategy`); at 360px wide the footer wraps cleanly with zero horizontal scroll and does not cover page content (and the wrap choice is documented in `## Results`).
- `TimeWarpPage.razor` Design region, `nav-placement.cs` / `navigation-destinations.cs` Design regions, and `skills/tw-blazor-layout/SKILL.md` are updated.
- Source generator, integration/render, and Playwright tests verify signed-in, signed-out, 360px, and 1280px behavior; `./bin/dev build`, targeted tests, `./bin/dev template-smoke`, `./bin/dev check-version`, `./bin/dev lint-skills`, `ganda repo audit`, and 1280px/360px evidence screenshots all pass.

## Depends on

- 556

## Description

Task 556 lets a page declare its menu with `[Nav(NavGroup.X, Order = n)]`, where each
`NavGroup` member names a `NavPlacement`. Its placements are the sidebar and the account menu.
The shell footer in `components/TimeWarpPage.razor` (`<footer class="twe-footer">`) shows the
render mode badge and no links.

Steven asked on 2026-12-02 for the footer to be a placement too.

Paths are under `source/container-apps/web/projects/web-spa/`.

## Requirements

- Add `NavPlacement.Footer` and a `NavGroup.Footer` member that uses it.
- The shell footer renders that placement's pages as a row of links from the registry, policy
  filtered, in `Order`. It uses the same registry query the sidebar and account menu use. No
  footer link is hand-written.
- Feedback is the first member: it carries a second `[Nav]` for the footer and stays in the
  account menu. When task 558 has landed, its Site map page is a member too; if 558 has not
  landed, leave that to 558.
- A person who may open none of the footer's pages sees no link row. The render mode badge
  keeps its place.
- At 360px wide the footer does not scroll sideways and does not cover page content. Links wrap
  or the row hides below 880px; say which in `## Results`.
- Footer links keep the same navigation form task 556 chose for the account menu.
- Styles are isolated CSS with role tokens only (`tw-blazor-css-strategy`).
- Update the `TimeWarpPage.razor` Design region and `skills/tw-blazor-layout/SKILL.md`.

## Checklist

- [x] `NavPlacement.Footer` and `NavGroup.Footer`
- [x] Footer renders its placement from the registry
- [x] Feedback listed in the footer and still in the account menu
- [x] Render or Playwright tests: signed in, signed out, 360px and 1280px
- [x] Design region and `tw-blazor-layout` updated
- [x] `dev build` 0 warnings 0 errors, `dev template-smoke`, `dev check-version`, `ganda repo audit`
- [x] Evidence screenshots of the footer at 1280px and 360px

## Session

- Created: 1b3df116-dfdf-4057-8b87-e407247d6cd9 (2026-12-02)
- Implemented: 882a3733-30ff-4c28-aa18-9909c462e847 (2026-12-02) — added `NavPlacement.Footer` and `NavGroup.Footer`, added `[Nav(NavGroup.Footer, Order = 1)]` to `FeedbackListPage` (keeping `NavGroup.Account`), rendered policy-filtered footer `RouteLink`s in `TimeWarpPage.razor` with wrapping isolated CSS using role tokens, updated Design regions and `skills/tw-blazor-layout/SKILL.md`, added generator/render/Playwright tests, verified `SmokeDefault` + `SmokeNoPostgres`, and captured 1280px/360px evidence screenshots.
- Implement oracle: implemented by implementer-antigravity (antigravity, vendor google, model gemini-4-neon-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-02T06:03:34Z
- Implement oracle: implemented by implementer-antigravity (antigravity, vendor google, model gemini-4-neon-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-02T06:08:10Z
- Review oracle round 1: reviewer (Claude Code, claude-opus-5-5), effort 2, roster general, turn cap 120, session id not exposed in print mode — 2026-12-02. 1 open nit (M1); fix pass requested.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session d5ee55ef-709f-434e-a31e-f9e13f0c4017, max-turns 120, artifacts general.md, merged.md — 2026-12-02T06:10:49Z
- Fix pass (implement-fix-2): 77d4d9b9-a034-4160-999f-e26467aa9a8d (2026-12-02) — addressed round-1 finding M1 by updating the comment above `<FluentLayoutItem Area="LayoutArea.Footer">` in `TimeWarpPage.razor` to match `TimeWarpPage.razor.css` (`height: auto` with `min-height: var(--twe-footer-height)` and `--layout-footer-height` override for layout calculations); reran `./bin/dev build`, `narrow-shell-render-tests.cs`, and `ganda repo audit`.
- Review oracle round 2: reviewer (Claude Code, claude-opus-5-5), effort 1, roster general, turn cap 80, session id not exposed in print mode — 2026-12-02. M1 fixed, 0 open; disposition clean.

## Results

### Summary of changes and design notes

- **Placement & group declaration:**
  - Added `NavPlacement.Footer = 3` to `source/analyzers/timewarp-architecture-attributes/nav-placement.cs` (consumed dynamically by `PageNavCollector` / `PageEmitter` with no generator edits needed).
  - Added `NavGroup.Footer` (`[NavGroupIn(NavPlacement.Footer)]`) to `source/container-apps/web/projects/web-spa/features/application/navigation/nav-group.cs`.
  - Added `[Nav(NavGroup.Footer, Order = 1)]` alongside `[Nav(NavGroup.Account, Order = 4)]` on `FeedbackListPage.razor.cs` so Feedback renders in both the account menu and the footer while staying out of the sidebar. Task 558 has not landed yet, so Site map membership is left to 558.
- **Shell footer rendering (`components/TimeWarpPage.razor` & `TimeWarpPage.razor.css`):**
  - `TimeWarpPage` reads `NavigationDestinations.ForPlacementAsync(user, AuthorizationService, NavPlacement.Footer)` in `OnParametersSetAsync` whenever the cascaded `AuthenticationState` task changes (matching `NavMenu` and `Profile`, without gating on `IsAuthenticated` so anonymous footer pages such as task 558's Site map work automatically).
  - Footer navigation form: renders a semantic `<nav class="twe-footer__nav" aria-label="Footer">` of `<RouteLink>` items (`components/RouteLink.razor`) in declared `Order`. Left-clicking a `RouteLink` dispatches `RouteState.ChangeRoute`, keeping the same TimeWarp.State action navigation form task 556 chose for the account menu (with no TWA0050 `[DirectComponentSideEffect]` opt-out) while preserving text-link semantics and static prerender `href`s.
  - When a principal may open none of the footer's pages (signed out, lacking `feedback.file.self`, or `!postgres` builds), `<nav class="twe-footer__nav">` is omitted and the render mode badge keeps its left corner.
  - **Narrow viewport choice (360px):** footer links **wrap** (rather than hiding below 880px) so mobile users retain direct access to footer destinations such as Feedback and future Site map. `.twe-footer__nav` is a `flex-wrap: wrap; min-width: 0` container inside `.twe-footer` (`flex-wrap: wrap`), and `.fluent-layout-item[area=footer]` uses `height: auto !important; min-height: var(--twe-footer-height)` inside `FluentLayout`'s `grid-template-rows: auto 1fr auto` grid so wrapped rows grow the footer cleanly without horizontal scrolling or covering page content. All colors and spacing use role/neutral/spacing tokens only (`--twe-link`, `--twe-link-hover`, `--twe-focus-ring`, `--twe-rule`, `--twe-space-*`).
- **Docs & Design regions:**
  - Updated `TimeWarpPage.razor` Design region, `nav-placement.cs`, `navigation-destinations.cs`, `agent-site-map.cs`, and `skills/tw-blazor-layout/SKILL.md`.

### Evidence

- [evidence/time-warp-page.png](evidence/time-warp-page.png) — `/` at 1280×800 (signed-in developer+admin): `TimeWarpPage` shell with render mode badge on left followed by registry-driven `Feedback` link and version button on right, exact 44px footer height, zero overflow.
- [evidence/footer-1280-signed-out.png](evidence/footer-1280-signed-out.png) — `/` at 1280×800 (anonymous signed-out): footer link row omitted, render mode badge keeps its left corner.
- [evidence/footer-360-signed-in.png](evidence/footer-360-signed-in.png) — `/` at 360×800 (signed-in developer+admin): render mode badge and `Feedback` link fit cleanly with zero horizontal scroll (`scrollWidth = 360`) and zero content overlap (`contentBottom = 749 <= footerTop = 749`).
- [evidence/footer-360-signed-out.png](evidence/footer-360-signed-out.png) — `/` at 360×800 (anonymous signed-out): footer link row omitted, render mode badge keeps its left corner (`modeLeft = 20`) with zero horizontal overflow.
- [evidence/feedback-list-page.png](evidence/feedback-list-page.png) — `/Feedback` at 1280×800 (signed-in developer+admin): `FeedbackListPage` reached by clicking the footer `Feedback` `RouteLink` (`RouteState.ChangeRoute`).
- [evidence/readme.md](evidence/readme.md) — evidence manifest.

### Gates

- `./bin/dev build` — passed (0 warnings, 0 errors; client-name scan passed).
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/page-source-generator-registry-tests.cs` — passed (16/16).
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/page-source-generator-nav-tests.cs` — passed (6/6).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/navigation-destinations-tests.cs` — passed (10/10).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/components/narrow-shell-render-tests.cs` — passed (4/4).
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/configuration/brand-options-tests.cs` — passed (10/10).
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs` — passed (2/2; real Chromium at 360px and 1280px, signed in and signed out, footer link click navigation to `/Feedback`).
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/render-mode-footer-playwright-tests.cs` — passed (2/2; Static/Server/WebAssembly light & dark).
- `./bin/dev lint-skills` — passed (11/11 skills + `eval.yaml`).
- `./bin/dev check-version` — passed (`2.0.0-beta.35` is 1 prerelease increment ahead of published `2.0.0-beta.34`).
- `./bin/dev template-smoke` — passed (`SmokeDefault`, 0 warnings / 0 errors).
- `./bin/dev template-smoke --variant SmokeNoPostgres` — passed (`SmokeNoPostgres`, 0 warnings / 0 errors; empty `NavGroup.Footer` handled cleanly).
- `ganda repo audit` — passed (43 passed, 0 failed, 1 warning: pre-existing `vscode-window-icon`).
- Fix pass (M1) gates:
  - `./bin/dev build` — passed (0 warnings, 0 errors; client-name scan passed).
  - `./bin/dev test tests/container-apps/web/web-spa-integration-tests/components/narrow-shell-render-tests.cs` — passed (4/4).
  - `ganda repo audit` — passed (43 passed, 0 failed, 1 warning: pre-existing `vscode-window-icon`).

### Review

- Round 1 (effort 2, roster general): 0 bug, 0 suggestion, 1 nit. Status: 1 open.
- M1 (nit, addressed in fix pass): updated the Razor comment above `<FluentLayoutItem Area="LayoutArea.Footer">` in `source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor` (line 485) so it states that `TimeWarpPage.razor.css` sets `area=footer` to `height: auto` with `min-height: var(--twe-footer-height)` (task 557) for wrapped footer links while still overriding `--layout-footer-height` for `FluentLayout`'s own calculations.
- Round 2 (effort 1, roster general): M1 verified fixed; no new findings on the fix delta.
- Final counts: bug 0 open / 0 fixed / 0 wontfix; suggestion 0 / 0 / 0; nit 0 open / 1 fixed / 0 wontfix.
- Disposition: **clean** (2 rounds, 0 open, no wontfix, no escalations).
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`, `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

### How to validate

- **Smoke:** Run `./bin/dev build`, then `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/page-source-generator-registry-tests.cs tests/container-apps/web/web-spa-integration-tests/features/application/navigation-destinations-tests.cs tests/container-apps/web/web-spa-integration-tests/components/narrow-shell-render-tests.cs tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs` (in-proc host, no Aspire AppHost).
- **Expect:** Build passes with 0 warnings / 0 errors; `PageRegistry.ForPlacement(NavPlacement.Footer)` emits `NavGroup.Footer` with `FeedbackListPage` (while `FeedbackListPage` also remains in `NavGroup.Account`); signed-in principals with `feedback.file.self` see `<nav aria-label="Footer">` with the `Feedback` `RouteLink` (clicking navigates via `RouteState.ChangeRoute` to `/Feedback`) at both 1280px and 360px with zero horizontal overflow and no content overlap; signed-out principals and principals lacking `feedback.file.self` see no footer link row while the render mode badge keeps its left corner.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

Do not run this worktree's Aspire AppHost. Worktree AppHosts share user secrets, and a worker
run rewrote the local postgres password before. Use the page-test host or a Playwright test
file. If the evidence gate needs a running app, stop and say so in `## Notes`.
