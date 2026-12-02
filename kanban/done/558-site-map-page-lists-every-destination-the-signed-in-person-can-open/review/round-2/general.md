# Round 2 — general
**Date:** 2026-12-02
**Scope reviewed:** fix delta `eebb8bc4c..be169ee20` (commit be169ee20, "use reader-facing site map
headings and capture full evidence"), re-verifying round 1 M1–M3, plus the kitchen `## Results`
fix-pass gate record and both evidence screenshots.

## Summary

The fix pass gives `NavGroup.Footer` the title "Resources" and changes the blank-title fallback
from the enum name to a `SiteMapGroups.UntitledGroupHeading` constant ("General"). It captures the
signed-in evidence at full height (1280×2305), and the site-map Playwright test now uses the shared
`NarrowShellLayoutMetrics` wait helpers. The render, unit, and Playwright tests now assert the
headings. All three round-1 findings are fixed. The delta adds no new defects.

## Re-verification of round 1

- **M1 (fixed).** `nav-group.cs:39` sets `[NavGroupIn(NavPlacement.Footer, Title = "Resources")]`.
  `site-map-groups.cs:77` falls back to `UntitledGroupHeading`. The Design region was updated to
  match. `site-map-page-tests.cs` asserts headings `General … Resources` for admin and signed out,
  and asserts the fallback constant in the unit grouping test. `site-map-playwright-tests.cs`
  asserts the rendered `h2` text in the browser for both principals. Group *names* (the
  `data-sitemap-group` attribute) stay as enum names, so nothing keyed on names broke.
  The footer title has one other reader: `AgentSiteMap` reports `NavPlacements[0].GroupTitle`, so
  the agent now lists Site map as `[Resources]` instead of `[Footer]`. That is consistent with the
  page and is not asserted anywhere as "Footer" (`rg '"Footer"'` over tests shows no stale
  expectation). The shell footer's `aria-label="Footer"` in `TimeWarpPage.razor` is a fixed
  string and is unaffected.
- **M2 (fixed).** The test measures header + content `scrollHeight` + footer, sets the viewport to
  that height before the screenshot, then restores 1280×800 before the click-through. The new
  `evidence/site-map-page.png` shows all six sections and the footer. The readme and `## Results →
  Evidence` captions match the images.
- **M3 (fixed).** The local `WaitInteractiveAsync` and `WaitProfileLoadedAsync` copies were removed,
  and `using static NarrowShellPlaywright_.NarrowShellLayoutMetrics;` brings in the `internal
  static` helpers from the same test assembly.

## Gate record

`## Results → Gates` records a fix-pass `./bin/dev build`, `site-map-page-tests.cs`,
`navigation-destinations-tests.cs`, `site-map-playwright-tests.cs`, and `ganda repo audit`, all
passing. Template-smoke was not re-run after the fix. The delta changes one attribute argument and
one fallback string, with no `#if` region touched, so the initial smoke results still cover it.
No gate was re-run in this review.

## Issues

None.
