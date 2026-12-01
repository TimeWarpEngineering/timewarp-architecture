# Round 2 — general
**Date:** 2026-12-01
**Scope reviewed:** fix delta `git diff cb50529e0..HEAD` (c11aa54b4, c2cfd732b), the refreshed
evidence, and the updated `## Results` and `### How to validate` record.

## Summary

The fix pass addresses all four round-1 findings. The `aria-expanded` gap is now described
truthfully in the Design region, a markup comment, the test, and Results, and is left to Steven
as an upstream FluentUI question (M1). The page title wraps at 360px (M2). The drawer-sync catch
is split and commented, and a `JSException` resets the sync flag so the next render retries (M3).
The drawer title lines up with the nav icons and the drawer no longer scrolls sideways (M4). The
new Playwright assertions measure M2 and M4 directly. No new defects found in the delta.

## Re-verified round-1 findings

- **M1 — fixed.** `TimeWarpPage.razor` Design region (lines 88–93) and the markup comment above
  `FluentLayoutHamburger` now say the attribute lands on the wrapper `div`, that FluentUI v5.1.0
  has no parameter or slot to move it, and why our binding stays. The test comment says the same,
  and Results names the upstream gap as a decision for Steven. That is the documentation-and-
  surface outcome round 1 asked for, without a script patch.
- **M2 — fixed.** `overflow-wrap: anywhere` on `.twe-page__title`. `evidence/time-warp-page.png`
  and `evidence/page-title-bar.png` show "TimeWarp.Architec / ture" inside the viewport. The test
  asserts `right <= 360` and `scrollWidth <= clientWidth + 1`.
- **M3 — fixed.** `catch (JSException)` restores `previousSynced`. `JSDisconnectedException`
  does not derive from `JSException`, so the second filtered catch still sees it. No render is
  forced from the catch, so there is no retry loop.
- **M4 — fixed.** Header inset is `calc(--twe-space-2 + --spacingHorizontalMNudge)`, matching
  the nav item padding. The test asserts title-left within 2px of the first nav icon, dialog
  `scrollLeft == 0`, and the close button inside the dialog. `evidence/home-360-drawer.png` shows
  the alignment. The new `overflow: hidden` on `fluent-drawer-body` does not stop the nav from
  scrolling: `NavMenu.razor.css` keeps `overflow-y: auto` on the nav column inside the
  `minmax(0, 1fr)` row.

## Issues

None.
