# Round 2 — merged findings
**Date:** 2026-12-01
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor:88
- Description: `aria-expanded` sits on Fluent's non-focusable wrapper `div`, not the button.
- Source: general (round 1)
- Disposition notes: Design region, markup comment, Playwright test comment, and `## Results` now
  state where the attribute lives and name the FluentUI v5.1.0 gap. Whether to file upstream is
  left to Steven, as round 1 asked. No script patch.

### M2 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/components/PageTitleBar.razor.css:3
- Description: The 360px page title was clipped at the right edge.
- Source: general (round 1)
- Disposition notes: `overflow-wrap: anywhere`; Playwright asserts the title fits; evidence
  re-captured.

### M3 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor:218
- Description: Empty catch around `ShowAsync` / `HideAsync` with no retry.
- Source: general (round 1)
- Disposition notes: `JSException` resets `SyncedNavDrawerOpen`; teardown exceptions caught
  separately with a comment.

### M4 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor.css:169
- Description: Drawer title inset did not match the nav icons.
- Source: general (round 1)
- Disposition notes: Header padding now matches the nav item inset; Playwright asserts alignment
  within 2px and no horizontal scroll; evidence re-captured.

## New findings

None.

## Duplicates / conflicts

- None. Single reviewer.

## Gate record

`## Results` records reruns after the fix pass: `dev build`, the narrow-shell render tests, the
`TimeWarpPage` render tests, brand-options tests, the narrow-shell Playwright class (which now
holds the M2 and M4 assertions), and `ganda repo audit`. That covers the delta. No gate was run
by this review.

## Evidence

Each screenshot was opened and judged as a product page.

- `evidence/page-title-bar.png` (360×260 crop, signed in, home): header row with menu button,
  brand mark, search icon, "Ask Akili", avatar. The heading "TimeWarp.Architecture" now wraps to
  "TimeWarp.Architec / ture" inside the viewport with no clipping, and the Home breadcrumb sits
  under it. The mid-word break is the expected cost of an unspaced product name at this size; the
  title matches the page.
- `evidence/time-warp-page.png` (360px home, signed in): same header, nothing clipped, wrapped
  heading, Welcome card and Built-with card fit the width, footer bar with the version. Title
  matches the content; placement and copy are fine.
- `evidence/profile.png` (360px `/Counter` after drawer navigation): drawer closed, title
  "Counter" with breadcrumb Home / Counter matches the counter cards below. The profile menu is
  right-aligned inside the viewport with Profile, Settings, Switch theme, Sign out. Copy is clear.
- `evidence/home-360-drawer.png` (also viewed): drawer title "TimeWarp.Architecture" now lines up
  with the nav icons, close button inside the drawer, full NavMenu with Demos expanded, pinned
  Member card, backdrop strip on the right. No sideways scroll.
