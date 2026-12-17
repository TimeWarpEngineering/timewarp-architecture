# Round 2 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 2 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs:367
- Description: Carried from round 1. A missing app bar threw inside the page script before any
  box assertion.
- Source: general (round 1)
- Disposition notes: Checked in round 2. `css` returns null for a missing element.
  `AssertShellLayout` calls `RequireBoxes` first. `MissingBox_Should_FailWithAnAssertion` runs the
  real script on a page without `.twe-appbar` and expects "app bar box is missing". The recorded
  class run is +4/x0.

### M2 — Severity: nit — Status: fixed
- File: tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs:100
- Description: Carried from round 1. The comparison loop repeated `RequireBoxes` calls that could
  not fail.
- Source: general (round 1)
- Disposition notes: Checked in round 2. Both calls are gone, and Design line 29 matches.

### M3 — Severity: nit — Status: open
- File: tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs:382
- Description: A missing `.search-end` now gives `searchEndLines: 0`, and `AssertShellLayout`
  fails with `"Ctrl-K" wrapped` (line 244). The message blames wrapping when the element is
  absent. The fix delta introduced this. Before it, the missing element threw in the script.
- Suggestion: Return null for a missing `.search-end` (`int? SearchEndLines`) and assert it is
  present with "search-end hint is missing" before the line count. Or word the count message to
  cover both cases.
- Source: general
- Disposition notes:

### M4 — Severity: nit — Status: open
- File: tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs:28
- Description: The Design line starts with `MeasureAsync:`, but the script it describes now
  lives in `ReadShellMetricsAsync` (line 356).
- Suggestion: Change the prefix to `ReadShellMetricsAsync:`.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

- No screenshots were listed under `evidence/` for this round. The change is test-only and
  changes no product page, so I viewed no screenshot.
- Recorded gates in `work.md` `## Results`: `./bin/dev build` PASS (0 errors, 0 warnings). The
  class run `./bin/dev test --no-build …/first-paint-playwright-tests.cs` PASS +4/x0, including
  `MissingBox_Should_FailWithAnAssertion` on the real script. The record covers the fix delta. I
  ran no gates and no targeted command.

## Goal check

`## Goal (implementer restatement)` still matches `task.md`. I found no misread.
