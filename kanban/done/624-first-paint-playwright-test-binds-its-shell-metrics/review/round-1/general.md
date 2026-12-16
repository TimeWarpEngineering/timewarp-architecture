# Round 1 — general
**Date:** 2026-12-17
**Scope reviewed:** branch `task/624-first-paint-playwright-test-binds-its-shell` vs `master`:
`tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs`, plus the
kitchen `work.md` record (`## Results`, `### How to validate`).

## Summary

The change renames the measurement script's keys to `appBarBox`, `logoBox`, `searchBox`, and
`searchInputBox` so they bind to `ShellMetrics`. The script's `box` helper returns null when a
selector matches nothing, and the C# side now asserts each box before reading it. `work.md`
records the state before the fix (NRE at `AssertShellLayout`, all four boxes empty) and a passing
class run after it, so the main requirement is met. The missing-box guard is incomplete: for the
app bar, the in-page `css(...)` helper throws before any C# assertion can run, and the new
regression test uses exactly that box. There is also a redundant set of `RequireBoxes` calls.

## Issues

### Issue 1 — Severity: bug
- File: tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs:362
- Description: Requirement 2 says the test fails with an assertion message, not a null
  reference, when a box is missing. That holds for the logo, search, and search-input boxes,
  because `box` returns null and `RequireBoxes` fires. It does not hold for the app bar box. When
  `.twe-appbar` matches nothing, `css('.twe-appbar', 'display')` calls
  `getComputedStyle(null)` and the page script throws a JS `TypeError`. `EvaluateAsync` then
  surfaces it as a `PlaywrightException`, so no assertion runs. `MissingBox_Should_FailWithAnAssertion`
  (line 118) builds a payload with no `appBarBox` and calls `AssertShellLayout` directly. It
  proves the C# helper handles a null app bar box, but the browser run cannot produce that
  payload, so the test covers a path the real script never reaches.
- Suggestion: Make the in-page `css` helper null-safe the same way as `box`
  (`const e = document.querySelector(s); return e ? getComputedStyle(e)[p] : null;`). In
  `AssertShellLayout`, call `RequireBoxes` before the colour and display checks so a missing app
  bar reports "app bar box is missing" and not "is not flex". Keep the regression test, or switch
  it to a box the script can actually return as null. Note the null-safe `css` in the Design line
  about `MeasureAsync`.
- Status: open

### Issue 2 — Severity: nit
- File: tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs:101
- Description: The first loop (lines 93–97) calls `AssertShellLayout` for js-off,
  pre-interactive, and settled, and `AssertShellLayout` calls `RequireBoxes` (line 241). By the
  second loop, all three snapshots have already passed `RequireBoxes`. The calls at lines 101–102
  can never fail, and `RequireBoxes("settled", …)` runs twice inside the loop. The Design line
  "AssertShellLayout and the settled comparison assert each box" records the duplicate as intent.
- Suggestion: Delete the two `RequireBoxes` calls in the comparison loop, and change the Design
  line to say that `AssertShellLayout` asserts each box before it is read.
- Status: open
