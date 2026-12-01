# Round 1 — general
**Date:** 2026-12-01
**Scope reviewed:** `git diff master...HEAD` (TimeWarpPage.razor and .css, Profile.razor and .css,
command-palette.ts, the ApplicationState nav-drawer actions, narrow-shell render and Playwright
tests, the tw-blazor-layout skill), the kitchen `## Results`, and the evidence screenshots.

## Summary

The change does what the task asks. Below 880px a FluentLayoutHamburger opens the single NavMenu
(NavigationDeferredLoading) in Fluent's modal drawer. Open and close go through
`ApplicationState.OpenNavDrawer` and `CloseNavDrawer` and do not touch `twe.shellNav`. The 360px
header fits in one row with 44px targets, and the theme toggle moves into the profile menu. The
1280px shell is unchanged in the evidence. The gate record is complete: build, the targeted render
and Playwright classes, lint-skills, and audit. The open points: the menu button's expanded state
is set on a wrapper `div` that assistive technology does not read, and the shell's page title is
clipped at 360px in the task's own evidence. Two nits.

To check the a11y claim I decompiled `FluentLayoutHamburger` (Microsoft.FluentUI.AspNetCore.Components
5.1.0) with `ilspycmd` and read the `HamburgerInitialize` code in the package's
`lib.module.js`. Reason: the Design region says Fluent sets `aria-expanded` on its root, and I
needed to know which element that is. I ran no build, test, or audit.

## Issues

### Issue 1 — Severity: suggestion
- File: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor:197 (and Design region lines 86–88)
- Description: The requirement says "The button has an accessible name and reports expanded or
  collapsed." `FluentLayoutHamburger` renders `<div class="fluent-layout-hamburger" …>` with a
  `<fluent-button Title=IconTitle>` inside it. The `aria-expanded` passed here, and the one
  Fluent's `HamburgerInitialize` sets, both land on that wrapper `div`. The `div` has no role and
  is not focusable. The focusable element, the inner `fluent-button`, has no `aria-expanded`, so a
  screen reader never hears expanded or collapsed. The Playwright test asserts `aria-expanded` on
  `[data-qa=NavMenuButton]`, which is the wrapper, so it passes without proving the requirement.
  The Goal restatement, the Design region, and `## Results` all say the button exposes
  `aria-expanded`.
- Suggestion: Do not patch Fluent's script (repo policy). Make the record accurate: the Design
  region and `## Results` should say the expanded state sits on Fluent's wrapper `div` and is not
  exposed on the button. Name this as an upstream FluentUI gap for Steven to decide on (filing
  upstream is his call, not this walk's). Then either drop the redundant `aria-expanded`
  attribute in our markup or keep it with a comment saying why. If a supported way to put the
  state on the button exists (a parameter, or a template slot for the trigger), use it instead,
  and point the test at the button.
- Status: open

### Issue 2 — Severity: suggestion
- File: source/container-apps/web/projects/web-spa/components/PageTitleBar.razor.css (title heading)
- Description: In `evidence/time-warp-page.png` (360px home) the page heading reads
  "TimeWarp.Architectur". The title is clipped at the right edge because the one-word title has
  no wrap point and the content column hides the overflow. The task's goal is a shell that fits a
  phone, and this is the first thing a phone user sees under the new header. The task's own
  evidence shows it. `scrollWidth <= 360` passes because the overflow is clipped, not scrolled.
  This was already broken before the change, but it is in the shell's heading and a one-rule fix.
- Suggestion: Let the shell title wrap on narrow screens (for example `overflow-wrap: anywhere`
  on the PageTitleBar heading, isolated CSS, no new tokens). Re-capture `time-warp-page.png`.
- Status: open

### Issue 3 — Severity: nit
- File: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor:161
- Description: `catch (Exception exception) when (exception is JSException or JSDisconnectedException or InvalidOperationException) { }`
  is an empty catch with no comment. `SyncedNavDrawerOpen` is already set before the call, so if
  `ShowAsync` or `HideAsync` throws a `JSException`, state and the drawer stay out of sync and
  nothing retries.
- Suggestion: Add a one-line comment saying which case this covers (a disconnected circuit or
  a disposed module during navigation). Narrow the filter to that case, or reset
  `SyncedNavDrawerOpen` in the catch so the next render retries.
- Status: open

### Issue 4 — Severity: nit
- File: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor.css:310
- Description: In `evidence/home-360-drawer.png` the drawer title "TimeWarp.Architecture" starts
  about 5px from the left edge. The nav icons below it start about 13px in, so the title looks
  cramped and out of line with the list. The `::part(header)` padding rule
  (`var(--twe-space-3)` on the left) does not seem to produce the intended inset.
- Suggestion: Line the title up with the nav item icons. Check that the padding rule applies
  (the part exists in Fluent 5.1.0; the slotted `title` span may need the inset instead).
- Status: open
