# Round 1 — merged findings
**Date:** 2026-12-02
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 4 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs:298
- Description: Weakened check. The master assertion that the 1280px account menu closes on an outside click (`page.Locator("h1").ClickAsync()` then `Expect(desktopMenuList).ToBeHiddenAsync()`) was deleted and replaced by a navigation-click assertion. No reason is given in the PR or `## Results`.
- Suggestion: Restore the outside-click dismissal check (for example after the `home-1280-account-menu.png` screenshot, then reopen the menu for the Agent links click), or state in `## Results` why it no longer applies.
- Source: general
- Disposition notes:

### M2 — Severity: suggestion — Status: open
- File: source/analyzers/timewarp-architecture-analyzers/generators/page-nav-collector.cs:119
- Description: The generator hard-codes the values of `NavPlacement` (0..2 range check here; the `PlacementLiteral` switch in page-emitter.cs:263 falls back silently to `Sidebar`). Nothing checks it against `nav-placement.cs`. Task 557's `Footer` would fail with a misleading "missing [NavGroupIn]" TWE020.
- Suggestion: Derive the placement member from the `[NavGroupIn]` TypedConstant's enum type, or emit a cast. Validate against the declared members, and give an out-of-range placement its own TWE020 text.
- Source: general
- Disposition notes:

### M3 — Severity: suggestion — Status: open
- File: source/analyzers/timewarp-architecture-analyzers/generators/page-source-generator.cs:45
- Description: The Design region rewrite deleted rationale that has nothing to do with `[Nav]` and is recorded nowhere else: why stacked `[Page]` was rejected, the TWE010 shape-normalization rules (catch-all, optional and constraint tokens compare as literal text), why alias-only tokens get a `[Parameter]` property, and why held Diagnostics broke incremental caching.
- Suggestion: Restore those sentences. Change only the NavGroup/NavOrder/NavPlacement paragraph.
- Source: general
- Disposition notes:

### M4 — Severity: suggestion — Status: open
- File: tests/analyzers/timewarp-architecture-sourcegenerator-tests/page-source-generator-registry-tests.cs:76
- Description: Deleting `Should_Read_NavGroup_And_Description_From_Constants` removed the only coverage for a const-field `Description`. That behavior is unchanged by this task. A const `[Nav]` `Order` is not tested either.
- Suggestion: Add a registry test for a const `Description` and a const `Order`.
- Source: general
- Disposition notes:

### M5 — Severity: suggestion — Status: open
- File: kanban/in-progress/556-pages-declare-their-menu-with-a-typed-nav-attribute-and-the-account-menu-is-generated/task.md (`### Gates`)
- Description: The diff adds `#if postgres` / `#else` regions in navigation-destinations-test-fixture.cs and narrow-shell-playwright-tests.cs. Only the default `dev template-smoke` is recorded. AGENTS.md asks for `--matrix` on `#if flag` changes.
- Suggestion: Run `./bin/dev template-smoke --matrix` (or the postgres-off variant) and record the result, or record why it was skipped.
- Source: general
- Disposition notes:

### M6 — Severity: nit — Status: open
- File: tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs:17
- Description: The Purpose and Design regions still describe only task 552. They do not mention the task 556 assertions for the account entries, their order, their absence from the sidebar and drawer, or the navigation click.
- Suggestion: Update the Design region.
- Source: general
- Disposition notes:

### M7 — Severity: nit — Status: open
- File: kanban/in-progress/556-pages-declare-their-menu-with-a-typed-nav-attribute-and-the-account-menu-is-generated/evidence/readme.md:1
- Description: The evidence manifest does not say that the in-process host has no api or grpc backends, so Weather and Superheros show error banners. It does not say that several captures were taken before the profile loaded. `nav-menu.png` is scrolled and hides Home and most Developer items.
- Suggestion: Add a disclosure line. Optionally recapture `nav-menu.png` unscrolled.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- Single reviewer, no duplicates. The stale Playwright Design region (M6) is kept apart from M1 because M1 is a deleted assertion and M6 is documentation only.

## Misread check

`## Goal (implementer restatement)` matches the task's Requirements and Checklist. No misread, so no `## Learnings` entry.

## Evidence

I opened each screenshot and judged it as a product page (title against content, placement, copy):

| File | Page judged | Observation |
|------|-------------|-------------|
| evidence/nav-menu.png | `/` Home, sidebar | Admin, Demos and Developer expanded. Profile, Settings, Agent links and Feedback are absent ✓. The sidebar is scrolled: Home and Developer items after Design System are out of view (M7). |
| evidence/time-warp-page.png | `/` shell | Flat Home at the top with no header, then the Admin, Demos, Developer and External categories ✓. The title "TimeWarp.Architecture" fits the content. |
| evidence/profile.png | `/`, account menu open at 1280px | The menu lists Profile, Settings, Agent links, Feedback, then Sign out, each with its page icon ✓. No Switch theme at desktop width (task 552 placement) ✓. |
| evidence/home-page.png | `/` | Home is active as a flat Main entry ✓. The home card links Settings and Admin, which is unchanged. |
| evidence/ai-page.png | `/Admin/AI` | Title "AI" matches the content. Admin is open and AI is active, in 5th position ✓. |
| evidence/feedback-admin-list-page.png | `/Admin/Feedback` | Title "Feedback review" matches the nav label and the content. Admin is open, item 3 ✓. |
| evidence/principals-page.png | `/Admin/Principals` | Title matches. Principals is active ✓. The table is still "Loading…" and the profile has not loaded (blank avatar, "Account" card) (M7). |
| evidence/roles-list-page.png | `/Admin/Roles` | Title matches. Roles is first in Admin ✓. Profile not loaded (M7). |
| evidence/authentication-page.png | `/Admin/Authentication` | Title matches. Authentication is item 4 ✓. |
| evidence/agent-links-page.png | `/AgentLinks` | Title "Agent links" matches. No sidebar item is active and none of the four account pages is in the sidebar ✓. |
| evidence/settings-page.png | `/Settings` | Title matches. Absent from the sidebar ✓. The Passkeys card is still loading. |
| evidence/chat-page.png | `/Chat` | Title matches. Demos item 4 ✓. |
| evidence/counter-page.png | `/Counter` | Title matches. Demos item 1 ✓. Profile not loaded (M7). |
| evidence/services-page.png | `/Services` | Developer item 3 ✓. The page title "Middleware Services" differs from the nav label and breadcrumb "Services". This was already so on master and is not this diff. |
| evidence/test-page.png | `/Debugger/Test` | Title matches. Developer item 2 ✓. |
| evidence/design-system-page.png | `/DesignSystem` | Title matches. Developer item 1 ✓. |
| evidence/claims-page.png | `/Developer/Claims` | Title matches. Developer item 4 ✓. |
| evidence/feedback-list-page.png | `/Feedback` | Title "Feedback" matches. Absent from the sidebar ✓. |
| evidence/passkeys-page.png | `/Passkeys` | Title matches. Demos item 5 ✓. |
| evidence/profile-page.png | `/Profile` | Title matches. Absent from the sidebar ✓. The profile card is still loading. |
| evidence/superhero-page.png | `/Superheros` | Demos item 3 ✓. Shows a gRPC 405 error banner because the in-process host has no grpc server (M7). The nav label "Superhero" against the title "Superheros" was already so on master. |
| evidence/weather-forecasts-page.png | `/WeatherForecasts` | Demos item 2 ✓. Shows an "Unhandled Error" banner because there is no api backend (M7). The nav label "Weather" against "Weather Forecasts" was already so on master. |
| evidence/home-360-drawer.png | `/` 360px drawer | Same sidebar list as desktop, none of the four account pages ✓. |
| evidence/counter-360-account-menu.png | `/Counter` 360px account menu | Profile, Settings, Agent links, Feedback, Switch theme, Sign out, not clipped ✓. |

Not opened: `evidence/home-1280.png`. It is not in the prompt's list, and `profile.png` and `time-warp-page.png` show the same state.

Net: the screenshots support the change. The sidebar and the drawer no longer list the four account pages. The account menu lists them in the declared order with icons at both widths. Each sidebar group keeps its old order.
