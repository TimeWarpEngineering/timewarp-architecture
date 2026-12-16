# Round 1 — merged findings
**Date:** 2026-12-17
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs:362
- Description: A missing app bar does not fail with an assertion. When `.twe-appbar` matches
  nothing, the in-page `css('.twe-appbar', …)` helper calls `getComputedStyle(null)`, the script
  throws a JS `TypeError`, and `EvaluateAsync` throws before `RequireBoxes` can run. Requirement 2
  ("fails with an assertion message, not a null reference, when a box is missing") therefore
  holds for three of the four boxes. `MissingBox_Should_FailWithAnAssertion` (line 118) omits
  exactly `appBarBox` and calls `AssertShellLayout` directly, so it covers a payload the browser
  run cannot produce.
- Suggestion: Make `css` null-safe like `box`. Call `RequireBoxes` first in `AssertShellLayout`,
  so a missing app bar reports "app bar box is missing" and not "is not flex". Then update the
  `MeasureAsync` Design line.
- Source: general
- Disposition notes: `css` returns null when the selector matches nothing, and the search-end and
  render-mode reads that follow it do too (a missing app bar also removes `.search-end`, so the
  next line would have thrown). `AssertShellLayout` calls `RequireBoxes` before the flex check.
  `MissingBox_Should_FailWithAnAssertion` runs that script on a page with no app bar and expects
  "app bar box is missing". The `MeasureAsync` Design line records the null return.

### M2 — Severity: nit — Status: fixed
- File: tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs:101
- Description: `RequireBoxes(name, earlyShellMetrics)` and `RequireBoxes("settled", …)` in the
  comparison loop cannot fail. `AssertShellLayout` already ran `RequireBoxes` on all three
  snapshots in the loop above, and the settled call repeats inside the loop. The Design region
  records this duplicate as intent.
- Suggestion: Delete both calls at lines 101–102. Reword the Design line to say that
  `AssertShellLayout` asserts each box before it is read.
- Source: general
- Disposition notes: Both comparison-loop calls are gone. The Design line says
  `AssertShellLayout` asserts each box before it is read.

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

- No screenshots were listed under `evidence/` for this review. The change is a test-only fix with
  no product page change, so I viewed no screenshot.
- Recorded gates I read in `work.md`: `./bin/dev build` PASS with 0 errors and 0 warnings. The
  class run `./bin/dev test --no-build …/first-paint-playwright-tests.cs` PASS (+4/x0). It
  includes `FirstPaint_Should_MatchTheSettledShell` with bound boxes and
  `MissingBox_Should_FailWithAnAssertion`. The pre-fix run is recorded: NRE at
  `AssertShellLayout`, all four boxes empty. I re-ran no gates.
- One read-only search: `RespectNullableAnnotations|RespectRequiredConstructorParameters` across
  the worktree found no hits. That confirms a missing box deserializes as null and not as a
  `JsonException`, which the M1 analysis relies on.

## Goal check

`## Goal (implementer restatement)` matches `task.md`: the key/property mismatch, recording
whether the box assertions ran before the fix, and failing on an assertion for a missing box. I
found no misread.
