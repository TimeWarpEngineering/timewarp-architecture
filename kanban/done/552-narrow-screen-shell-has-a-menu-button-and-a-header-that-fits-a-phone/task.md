# Narrow-screen shell has a menu button and a header that fits a phone

## Goal (implementer restatement)

Make the `TimeWarpPage` app shell usable on phone screens (below 880px, down to 360px wide) without changing the shell at 880px and wider:

1. **Narrow-screen menu button and navigation drawer:** Below 880px, show a FluentUI v5 `FluentLayoutHamburger` menu button at the left edge of the app bar that opens the existing `NavMenu` (including pinned bottom groups and the signed-in `ShellUserCard`, driven by `NavigationDestinations` with `NavigationDeferredLoading="true"` so there is no second navigation component or duplicate nav DOM) in Fluent's modal drawer. Choosing a destination, pressing Escape, tapping the backdrop, or navigating (including browser back) closes the drawer. The button exposes an accessible name and `aria-expanded`, and focus moves into the drawer on open and returns to the button on close. Drawer open/close state is owned by TimeWarp.State (`ApplicationState.OpenNavDrawer` / `CloseNavDrawer`, `IsNavDrawerOpen`) without modifying the desktop `twe.shellNav` full/rail preference.
2. **Phone-fitting header at 360px:** Show menu button, brand icon mark (`BrandOptions.Icon192Src` via `<picture>`, no new brand option), icon-only search button (accessible name, no visible "Ctrl-K", opens the command palette), Ask button (`AgentSurfaceState.AskLabel`), and profile menu trigger in one row with no horizontal scroll, nothing clipped, and 44×44 CSS pixel minimum touch targets. Move the theme toggle into the profile menu below 880px (available signed in and signed out) while keeping Profile, Settings, and Sign out (and Sign-in when signed out) reachable. Keep all CSS isolated in component `.razor.css` files with role tokens only, no `<style>` elements, and no inline `style=`.
3. **Desktop unchanged & verified:** Keep 880–1279px rail, 1280px+ full column, width toggle, and desktop header unchanged. Update the `TimeWarpPage.razor` Design region and `skills/tw-blazor-layout/SKILL.md`. Prove with Playwright tests at 360px and 1280px, unit/render tests, `dev build` (0 warnings/0 errors), `ganda repo audit`, and evidence screenshots at 360px (header, drawer open, profile menu open) and 1280px.

## Description

Below 880px wide the app has no navigation. Seen on a phone at arch.timewarp.work on 2026-12-01:
the header shows the logo, a box that reads "Ctrl-K", and "Ask Akili". There is no sidebar, no
menu button, no theme toggle, and no avatar menu.

- **No way to open the navigation.** `components/TimeWarpPage.razor` builds the shell on
  `FluentLayout`. Below 880px `FluentLayout` hides the navigation item and shows it as a drawer
  when a menu button asks for it. The shell has no menu button: nothing in web-spa uses
  `FluentLayoutHamburger` or an equivalent. The Design note says "Below 880px Fluent's drawer is
  unchanged and the toggle is hidden", and `TimeWarpPage.razor.css` hides
  `.twe-nav-column__toggle` at that width. So the drawer exists and nothing opens it.
- **The header does not fit.** `.twe-appbar` lays out brand, search, and actions in one row.
  On a phone the theme toggle and the profile menu (`features/profiles/components/Profile.razor`)
  are pushed past the right edge. Profile, Settings, and Sign out are then unreachable from the
  header.
- **The search box is labelled for a keyboard.** At that width it shows only its "Ctrl-K" hint.

A signed-in phone user can reach other pages only through links that happen to be on the page.

Paths are under `source/container-apps/web/projects/web-spa/`.

## Requirements

### Menu button and drawer

- Below 880px the header shows a menu button at its left edge. It opens the existing `NavMenu`
  as a drawer. Use FluentUI v5's own layout support for this (check `FluentLayout` and
  `FluentLayoutHamburger` with the `fluentui-mcp` tool first). Do not build a second navigation
  component and do not patch FluentUI internals with script.
- The drawer shows the same destinations as the desktop column, including the pinned bottom
  group and the user card. They still come from `NavigationDestinations`, so the list cannot
  drift.
- Choosing a destination closes the drawer. So do Escape, a tap outside it, and the browser
  back gesture if FluentUI supports that.
- The button has an accessible name and reports expanded or collapsed. Focus moves into the
  drawer when it opens and returns to the button when it closes.
- Opening and closing is a TimeWarp.State action, like the existing `ToggleMenu`. The stored
  full or rail choice (`twe.shellNav`) applies from 880px up only and is not changed by the
  drawer.
- From 880px up nothing changes: full column from 1280px, rail from 880px to 1279px, the
  existing collapse and expand toggle.

### Header that fits a phone

- At 360px wide the header shows, in one row with no horizontal scroll and nothing clipped:
  the menu button, the logo, a search button, the Ask button, and the profile menu.
- The search field becomes an icon button that opens the command palette. It has an accessible
  name and does not show "Ctrl-K".
- The brand uses the icon mark alone when the wordmark does not fit. It reads `BrandOptions`
  (`tw-brand`); do not add a second logo setting if an icon source already exists.
- The profile menu stays visible and keeps Profile, Settings, and Sign out. Signed out, the
  sign-in entry stays reachable.
- The theme toggle may move into the profile menu or the drawer below 880px. Say which in
  `## Results`.
- Touch targets in the header are at least 44 by 44 CSS pixels.
- Follow `tw-blazor-css-strategy` and `tw-blazor-layout`: isolated CSS in the shell, role
  tokens only, no `<style>` element, no inline `style`.

### Out of scope

- Whether Profile and Settings stay in the sidebar as well as the profile menu. That decision
  waits for this task.
- The Ask panel's narrow-screen layout, which already covers the viewport.

## Checklist

- [x] FluentUI v5 layout drawer and hamburger API checked
- [x] Menu button below 880px opens `NavMenu` as a drawer
- [x] Drawer closes on navigation, Escape, and outside tap; focus is managed
- [x] Open and close is a State action; `twe.shellNav` untouched below 880px
- [x] Header fits 360px: menu, logo mark, search button, Ask, profile menu
- [x] Theme toggle has a home below 880px
- [x] 880px and wider unchanged (full, rail, toggle)
- [x] Playwright test at a phone viewport: open the drawer, go to a page, drawer closed; open
      the profile menu, Profile, Settings, and Sign out present
- [x] Shell Design region in `TimeWarpPage.razor` and the `tw-blazor-layout` skill updated
- [x] `dev build` is 0 warnings and 0 errors
- [x] Screenshots at 360px (header, drawer open, profile menu open) and 1280px in `## Results`

## Results

### Summary of changes

- **FluentUI v5 drawer + menu button (`TimeWarpPage.razor`, `TimeWarpPage.razor.css`):** Added `FluentLayoutHamburger` (`data-qa="NavMenuButton"`, `IconTitle="Open navigation menu"`, `PanelHeader="@Brand.ProductName"`, `PanelPosition="DialogAlignment.Start"`, `PanelSize="DialogSize.Small"`) at the left edge of `.twe-appbar`, and enabled `NavigationDeferredLoading="true"` + `OnBreakpointEnter` on `FluentLayout` so a single `NavMenu` + pinned `Bottom` group + `ShellUserCard` instance renders in the sidebar from 880px up and in FluentUI v5's modal drawer below 880px. `fluent-drawer[hamburger]` uses `position: fixed` and `:not(:defined) { display: none; }` so prerendered first paint on desktop has zero layout shift. The drawer uses `border-box` header sizing, `grid-template-columns: minmax(0, 1fr)`, `overflow: hidden` on `fluent-drawer-body`, and `calc(var(--twe-space-2) + var(--spacingHorizontalMNudge))` left header inset (`min(306px, 85vw)` width) so focusing the close button does not horizontally scroll the drawer and the drawer title lines up with the `NavMenu` item icons.
- **Upstream FluentUI v5.1.0 accessibility gap (decision for Steven):** `FluentLayoutHamburger` sets `IconTitle` as the inner focusable `fluent-button`'s accessible name, but forwards `AdditionalAttributes` and its own `HamburgerInitialize` `aria-expanded` attribute to the outer non-focusable `<div class="fluent-layout-hamburger">` wrapper (`[data-qa=NavMenuButton]`), with no parameter or trigger template to place `aria-expanded` on the inner `fluent-button`. Per repo policy we do not patch Fluent's script; our `aria-expanded` binding stays on `<FluentLayoutHamburger>` (with an explanatory comment) so the wrapper attribute is initialized on first render and stays synced with `ApplicationState.IsNavDrawerOpen` (which Fluent's click handler reads). Filing or tracking an upstream FluentUI Blazor issue is left for Steven to decide.
- **Drawer JS-interop error handling (`TimeWarpPage.razor`):** Split the `ShowAsync` / `HideAsync` catch into a commented teardown catch (`JSDisconnectedException or InvalidOperationException`) and a `JSException` catch that restores `SyncedNavDrawerOpen` so a transient failure retries on the next render.
- **Narrow-screen page heading (`PageTitleBar.razor.css`):** Added `overflow-wrap: anywhere` to `.twe-page__title` so long unspaced titles such as `TimeWarp.Architecture` wrap inside a 360px viewport instead of clipping at the right edge.
- **State actions (`application-state.cs`, `application-state.open-nav-drawer.cs`, `application-state.close-nav-drawer.cs`):** Added `ApplicationState.IsNavDrawerOpen`, `OpenNavDrawerActionSet`, and `CloseNavDrawerActionSet` (both `[CommandPaletteOptOut]`), wired to `FluentLayoutHamburger.OnOpened`, `NavigationManager.LocationChanged`, and `OnBreakpointEnter`, leaving `twe.shellNav`, `HasShellNavChoice`, and `IsMenuExpanded` untouched.
- **Phone-fitting header at 360px (`TimeWarpPage.razor`, `TimeWarpPage.razor.css`, `command-palette.ts`):**
  - Brand swaps to existing `BrandOptions.Icon192Src` below 880px via `<picture><source media="(max-width: 879px)" srcset="@Brand.Icon192Src" />` (36×36 mark; no new brand setting).
  - Search field (`Ctrl-K`) hides below 880px and exposes an icon-only `FluentButton` (`data-qa="SearchButton"`, `aria-label="Search pages and commands"`) inside the same `CommandPaletteTrigger` wrapper (`command-palette.ts` ignores `focusin` on buttons so keyboard Tab does not auto-open the palette while click/Enter/Space opens it and restores focus).
  - Interactive controls in the narrow header (menu button, search button, Ask button, profile menu trigger) meet the 44×44 CSS pixel minimum touch target and fit 360px in one row with `scrollWidth == 360` and zero clipping.
- **Theme toggle below 880px (`Profile.razor`, `Profile.razor.css`):** Moved the theme toggle into the **profile menu** below 880px (`Switch theme`, `data-qa="ProfileThemeToggle"`, shown for both signed-in and signed-out users and hidden at `min-width: 880px` where the desktop app-bar button `[data-qa=ThemeToggle]` stays visible). Kept `Profile`, `Settings`, and `Sign out` (and `Sign-in` when signed out) inside the right-aligned menu.
- **Documentation:** Updated the `TimeWarpPage.razor` Design region and `skills/tw-blazor-layout/SKILL.md`.

### Evidence screenshots

Captured from the in-process Playwright host (`HostGraphFactory.CreateWebAsync`, no Aspire AppHost):

- [evidence/time-warp-page.png](evidence/time-warp-page.png) — `TimeWarpPage.razor`: 360px single-row header (menu button, brand icon mark, search icon button with no "Ctrl-K", Ask Akili, signed-in profile menu trigger) and wrapped `TimeWarp.Architecture` page title with no right-edge clipping
- [evidence/page-title-bar.png](evidence/page-title-bar.png) — `PageTitleBar.razor.css`: 360px `PageTitleBar` heading wrapping `TimeWarp.Architecture` cleanly inside the viewport with `overflow-wrap: anywhere` and zero right-edge clipping below the app bar
- [evidence/home-360-drawer.png](evidence/home-360-drawer.png) — 360px FluentUI v5 navigation drawer open with drawer title aligned to the `NavMenu` item icons (`TitleLeft = 19`, `HomeIconLeft = 19`, `DialogScrollLeft = 0`), `NavMenu` destinations, pinned `ShellUserCard`, and backdrop strip
- [evidence/profile.png](evidence/profile.png) — `Profile.razor`: 360px `/Counter` after drawer navigation (drawer closed) with profile menu open showing `Profile`, `Settings`, `Switch theme`, and `Sign out`
- [evidence/home-1280.png](evidence/home-1280.png) — 1280px desktop shell unchanged (240px sidebar, width toggle, horizontal logo lockup, Ctrl-K search field, desktop theme toggle, profile menu)
- Index: [evidence/readme.md](evidence/readme.md)

### Gates

- `./bin/dev build` — passed (0 warnings, 0 errors, client-name scan passed; rerun after evidence pass)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/components/narrow-shell-render-tests.cs` — passed (3/3; standalone project class via dev CLI, not a `#if !JARIBU_MULTI` runfile; rerun after round-1 fix pass)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/components/time-warp-page-render-tests.cs` — passed (17/17; rerun after round-1 fix pass)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/components/shell-breakpoint-tests.cs` — passed (1/1)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/command-palette-tests.cs` — passed (46/46)
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/configuration/brand-options-tests.cs` — passed (10/10; rerun after round-1 fix pass)
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs` — passed (2/2; rerun after adding `page-title-bar.png` evidence capture)
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/shell-nav-playwright-tests.cs` — passed (2/2)
- `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs` — passed (3/3)
- `./bin/dev lint-skills` — passed (11/11 skills, eval.yaml valid)
- `ganda repo audit` — passed (43 passed, 0 failed, 1 warning: `vscode-window-icon`; rerun after evidence pass)

### Review

- Round 1 (2026-12-01): general reviewer (effort 3, reviewer-claude, Opus 5.5). Findings: 0 bug,
  2 suggestion, 2 nit, all open. M1: the hamburger's `aria-expanded` is on Fluent's wrapper `div`,
  not the focusable button. M2: the 360px page title is clipped. M3: an empty catch in the
  drawer sync. M4: the drawer title inset. A fix pass is needed. No disposition yet.
- Round 2 (2026-12-01): general reviewer (effort 2, reviewer-claude, Opus 5.5) on the fix delta
  `cb50529e0..HEAD`. M1–M4 all fixed; no new findings.
- Final counts: bug 0; suggestion 0 open / 2 fixed / 0 wontfix; nit 0 open / 2 fixed / 0 wontfix.
- **Disposition: clean** (2 rounds, 0 open, no wontfix). Open question for Steven, not blocking:
  whether to file the upstream FluentUI `aria-expanded` issue (M1).
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`,
  `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

### How to validate

- **Smoke:** Run `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/narrow-shell-playwright-tests.cs tests/container-apps/web/web-spa-playwright-tests/shell-nav-playwright-tests.cs tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs` (in-process web host, no Aspire AppHost) and `./bin/dev test tests/container-apps/web/web-spa-integration-tests/components/narrow-shell-render-tests.cs`.
- **Expect:** At 360px, `scrollWidth <= 360`, header displays menu button, `icon-192.png` brand mark, search icon button (no visible "Ctrl-K"), Ask button, and profile trigger all >= 44×44 CSS px, and `h1.twe-page__title` wraps inside the viewport without clipping; clicking Search opens the command palette; clicking the menu button opens the FluentUI drawer with `aria-expanded="true"` on Fluent's wrapper `div` (`[data-qa=NavMenuButton]`; upstream FluentUI v5.1.0 does not place `aria-expanded` on the inner `fluent-button`), moves focus into the drawer, aligns the drawer title with the `NavMenu` icons with `dialog.scrollLeft === 0`, shows `NavMenu` + `ShellUserCard`, leaves `twe.shellNav` untouched, closes on Escape / backdrop tap (returning focus to the menu button) / destination navigation (`/Counter`); profile menu displays `Profile`, `Settings`, `Switch theme` (toggles `body[data-theme="dark"]`), and `Sign out` (or `Sign-in` + `Switch theme` when signed out); at 1280px, the 240px sidebar, horizontal logo, Ctrl-K search field, desktop theme toggle, width toggle, and first-paint geometry remain unchanged.

## Session

- Created: 1b3df116-dfdf-4057-8b87-e407247d6cd9 (2026-12-01)
- Implemented: 5a0ef017-24a5-4fa2-80c0-fa4b6113f734 (2026-12-01) — added FluentLayoutHamburger drawer + ApplicationState nav-drawer actions, 360px phone header with BrandOptions.Icon192Src and search icon button, moved narrow-screen theme toggle into Profile menu, updated Design region and `skills/tw-blazor-layout/SKILL.md`, added render and Playwright tests, captured evidence screenshots via in-process host (no Aspire AppHost), and passed build, tests, skill lint, and repo audit.
- Implement oracle: implemented by implementer-antigravity (antigravity, vendor google, model gemini-4-neon-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-01T14:19:31Z
- Evidence pass: 4eeb4370-d6a9-4521-bd4b-a481f2841d77 (2026-12-01) — renamed and re-captured evidence screenshots (`evidence/time-warp-page.png`, `evidence/profile.png`, `evidence/home-360-drawer.png`, `evidence/home-1280.png`) via `narrow-shell-playwright-tests.cs` (waited for signed-in profile avatar on the 360px header shot) so each touched `.razor` file matches the evidence gate filenames, updated `evidence/readme.md` and `## Results`, and re-verified build, Playwright tests, and `ganda repo audit`.
- Implement oracle: implemented by implementer-antigravity (antigravity, vendor google, model gemini-4-neon-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-01T14:28:59Z
- Review round 1: reviewer-claude (Claude Code, Opus 5.5), session id not exposed to the oracle, max-turns 200, Blocked for a fix pass on M1–M4. 2026-12-01
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 08e625a5-e769-41c1-940e-37cd5362cdd4, max-turns 200, artifacts general.md, merged.md — 2026-12-01T14:33:01Z
- Fix pass (round 2): e7eaeae1-fe17-4bd0-95d7-b4bac5350cf9 (2026-12-01) — addressed M1–M4 from `review/round-1/merged.md`: documented upstream FluentUI v5.1.0 wrapper-div `aria-expanded` gap in `TimeWarpPage.razor` Design region, markup comment, Playwright test, and `## Results` (M1); added `overflow-wrap: anywhere` to `PageTitleBar.razor.css` and 360px Playwright check (M2); replaced empty drawer-sync catch with commented teardown catch + `JSException` `SyncedNavDrawerOpen` retry reset (M3); fixed drawer horizontal scroll on close-button focus (`border-box`, `grid-template-columns: minmax(0, 1fr)`, `overflow: hidden`, `min(306px, 85vw)`) and aligned drawer title inset to `NavMenu` item icons (`TitleLeft = 19`, `HomeIconLeft = 19`, `DialogScrollLeft = 0`) with Playwright assertions (M4); refreshed evidence screenshots and verified build, tests, and `ganda repo audit`.
- Evidence pass (round 2): 95465738-bdc5-440b-9d1e-315d057cafb4 (2026-12-01) — added `evidence/page-title-bar.png` capture to `narrow-shell-playwright-tests.cs` for `PageTitleBar.razor.css`, saved and visually verified the 360px screenshot, added its `evidence/readme.md` entry and `## Results` link, and verified `./bin/dev build`, `narrow-shell-playwright-tests.cs`, and `ganda repo audit`.
- Implement oracle: implemented by implementer-antigravity (antigravity, vendor google, model gemini-4-neon-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-01T15:05:58Z
- Review round 2: reviewer-claude (Claude Code, Opus 5.5), session id not exposed to the oracle, effort 2, max-turns 120, artifacts `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`; disposition clean. 2026-12-01

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Done
## Notes

Reported by Steven 2026-12-01 with a phone screenshot: "notice on mobile no nav menu at all".
He asked for both parts filed: the menu button that opens the navigation as a drawer, and the
header that fits a phone. They are one task because both change the app bar in
`TimeWarpPage.razor` and its CSS.

Do not run this worktree's Aspire AppHost: worktree AppHosts share user secrets with the main
checkout. Use the page-test host or a Playwright test file. If the evidence gate needs a running
app, stop and say so in `## Session`.

## Resume note

2026-12-01

```text
Launch with: ganda task work 552 --profile implementer-antigravity --model gemini-4-neon-high --review-profile reviewer-claude. Steven asked for agy Neon high and Opus 5.5 on 2026-12-01. The default pick is implementer-cursor, and cursor-agent is not logged in on this machine. The filing session (terminal t7j) published this note and released its claim right after opening this tab, so the task is unclaimed.
```
