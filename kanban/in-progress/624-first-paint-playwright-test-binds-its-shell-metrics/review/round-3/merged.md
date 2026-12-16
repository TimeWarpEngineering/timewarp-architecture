# Round 3 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 3 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs:259
- Description: Carried from round 1. A missing app bar threw inside the page script before any
  box assertion.
- Source: general (round 1)
- Disposition notes: Confirmed in round 2. The round-3 delta does not touch this path.

### M2 — Severity: nit — Status: fixed
- File: tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs:100
- Description: Carried from round 1. The comparison loop repeated `RequireBoxes` calls that could
  not fail.
- Source: general (round 1)
- Disposition notes: Confirmed in round 2.

### M3 — Severity: nit — Status: fixed
- File: tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs:260
- Description: Carried from round 2. A missing `.search-end` gave a line count of 0, so the
  check failed with the message that "Ctrl-K" wrapped.
- Source: general (round 2)
- Disposition notes: Checked in round 3 (`1aacd4cc7`). The script returns `null` for a missing
  `.search-end` (line 406). `SearchEndLines` is `int?` (line 462). `AssertShellLayout` asserts
  "search-end hint is missing" (line 260) before the line count. The new test
  `MissingSearchEnd_Should_FailWithAnAssertion` (line 140) runs the real script on a page that
  has the four boxes and no hint, and expects that message. The recorded class run is +5/x0.

### M4 — Severity: nit — Status: fixed
- File: tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs:28
- Description: Carried from round 2. The Design line named `MeasureAsync`, but the script lives in
  `ReadShellMetricsAsync`.
- Source: general (round 2)
- Disposition notes: Checked in round 3. Line 28 now starts with `ReadShellMetricsAsync:`. Lines
  29–30 describe the search-end null and the new test.

## Duplicates / conflicts

- None. Single reviewer, and no new findings on the fix delta.

## Evidence

- The prompt listed no screenshots under `evidence/`. The change is test-only and changes no
  product page, so I viewed no screenshot.
- Recorded gates in `work.md` `## Results`: `./bin/dev build` PASS (0 errors, 0 warnings, 177.3s).
  `./bin/dev test --no-build …/first-paint-playwright-tests.cs` PASS, +5/x0 (Components,
  FirstPaint, MissingBox, MissingSearchEnd, Rail). The record covers the fix delta. I ran no
  gates and no targeted command.

## Goal check

`## Goal (implementer restatement)` still matches `task.md`, and the delta does not change it. I
found no misread.
