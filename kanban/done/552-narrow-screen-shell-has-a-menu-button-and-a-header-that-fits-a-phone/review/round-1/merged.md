# Round 1 — merged findings
**Date:** 2026-12-01
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor:197 (Design region lines 86–88)
- Description: `aria-expanded` (ours and the one Fluent's `HamburgerInitialize` sets) is on
  FluentLayoutHamburger's wrapper `div`. That `div` has no role and no focus. The focusable inner
  `fluent-button` does not report expanded or collapsed. The Playwright test checks the wrapper, so
  it passes without proving the requirement. The Goal restatement, the Design region, and Results
  all say the button reports it.
- Suggestion: No Fluent script patch. Correct the Design region and Results to say where the state
  lives, and name the upstream FluentUI gap for Steven to decide on. Drop our redundant attribute
  or comment why it stays. If a supported way exists to put the state on the button, use it and
  point the test at the button.
- Source: general
- Disposition notes:

### M2 — Severity: suggestion — Status: open
- File: source/container-apps/web/projects/web-spa/components/PageTitleBar.razor.css
- Description: At 360px the shell heading reads "TimeWarp.Architectur" because it is clipped at
  the right edge (`evidence/time-warp-page.png`). This was already broken before the change, but it
  is the shell's own title, directly under the new header, in the task's own evidence.
- Suggestion: Let the title wrap on narrow screens (for example `overflow-wrap: anywhere`,
  isolated CSS). Re-capture `time-warp-page.png`.
- Source: general
- Disposition notes:

### M3 — Severity: nit — Status: open
- File: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor:161
- Description: Empty catch with no comment around `ShowAsync` and `HideAsync`. The sync flag is
  set before the call, so a swallowed `JSException` leaves the drawer and state out of sync with
  no retry.
- Suggestion: Comment the case it covers, and narrow the filter or reset `SyncedNavDrawerOpen` in
  the catch.
- Source: general
- Disposition notes:

### M4 — Severity: nit — Status: open
- File: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor.css:310
- Description: The drawer title sits about 5px from the left edge while the nav icons sit about
  13px in (`evidence/home-360-drawer.png`). The header padding rule does not seem to take effect.
- Suggestion: Line the title up with the nav icons. Check that the `::part(header)` rule applies,
  or inset the slotted title span.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. Single reviewer.

## Checked and fine

- Goal restatement matches the task. No misread.
- One NavMenu copy: `FluentLayoutItem` renders Navigation unless `NavigationDeferredLoading && IsMobile`,
  and `FluentLayoutHamburger.RenderDrawer()` returns false for `NavigationDeferredLoading && !IsMobile`.
  Desktop prerender keeps the nav column, consistent with the passing first-paint tests.
- Choosing a destination closes the drawer: Fluent's script hides the drawer on a `.fluent-navitem`
  click. `LocationChanged` and the per-page `TimeWarpPage` first render also clear `IsNavDrawerOpen`.
- `OpenNavDrawer` and `CloseNavDrawer` do not touch `IsMenuExpanded`, `HasShellNavChoice`, or
  `twe.shellNav`. The render test and the Playwright `localStorage` check cover this.
- The command palette trigger ignores `focusin` on the button and opens on click, Enter, or Space.
  The focus fallback to `event.target` is sound.
- Brand: `<picture>` with `BrandOptions.Icon192Src`; no new brand setting.
- CSS: isolated `.razor.css` only, role tokens, no `<style>`, no inline `style=`.
- Gate record covers the change: `dev build`, targeted render, palette, brand, and Playwright
  classes, `dev lint-skills` (the skill changed), and `ganda repo audit`.

## Evidence

Each screenshot was opened and judged as a product page.

- `evidence/time-warp-page.png` (360px home, signed in): one header row with the menu button,
  the brand icon mark, the search icon (no "Ctrl-K"), "Ask Akili", and the avatar. Nothing in the
  header is clipped and the placement is right. The page heading "TimeWarp.Architecture" is clipped
  to "TimeWarp.Architectur" (M2). The body copy and cards fit. The narrow mark is the PWA icon
  (`icon-192.png`, the mascot), not the infinity mark from the desktop lockup. That follows the
  spec (use the existing icon source); whether the asset should match is a `tw-brand` question,
  not a finding here.
- `evidence/profile.png` (360px `/Counter` after choosing it in the drawer): the drawer is closed.
  The title "Counter" matches the content, and the breadcrumb Home / Counter is right. The profile
  menu sits right-aligned inside the viewport with Profile, Settings, Switch theme, and Sign out.
  The copy is clear.
- `evidence/home-360-drawer.png` (also viewed): the drawer has the product name as its title, a
  close button, the full NavMenu (Home, Settings, Profile, Agent links, Feedback, Admin, Demos
  expanded to Counter and Weather, Developer, External), the pinned Member card, and the backdrop
  strip. The title inset is cramped (M4). The Demos chevron was captured mid-rotation, which is
  only a capture artifact.
- `evidence/home-1280.png` (also viewed): the desktop shell is unchanged. 240px column with the
  width toggle, horizontal TimeWarp lockup, Ctrl-K search field, Ask Akili, theme toggle in the
  app bar, and the profile name. The heading matches the content.
