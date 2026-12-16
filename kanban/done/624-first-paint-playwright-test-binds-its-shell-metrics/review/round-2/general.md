# Round 2 — general
**Date:** 2026-12-17
**Scope reviewed:** fix delta `35b95085a` (`fix(tests): report a missing app bar as an assertion`)
on `tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs`, and the
updated `work.md` `## Results`. Reviewer: claude-opus-5-5. Rubric: `tw-review-standards`
(Evidence policy, Review rubric).

## Summary

The fix moves the measurement script into `ReadShellMetricsAsync`. It makes `css`, the
search-end read, and the render-mode read null-safe, and calls `RequireBoxes` first in
`AssertShellLayout`. `MissingBox_Should_FailWithAnAssertion` now runs that script on a page with
no `.twe-appbar`, so it covers the browser path. M1 and M2 are fixed. The new null-safe defaults
introduce one misleading assertion message (a missing `.search-end` reports "wrapped"), and one
Design line still names `MeasureAsync` as the home of the script.

## Prior findings

- M1 (bug): fixed. `css` returns null for a missing element (line 367–371). `AssertShellLayout`
  calls `RequireBoxes` first (line 236). The missing-box test runs the real script on a page
  without `.twe-appbar` (lines 117–138). The recorded class run is +4/x0.
- M2 (nit): fixed. The comparison loop (lines 100–106) no longer calls `RequireBoxes`. Design
  line 29 says `AssertShellLayout` asserts each box before it is read.

## Issues

### Issue 1 — Severity: nit
- File: tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs:382
- Description: When `.search-end` is missing, the script now returns `searchEndLines: 0`.
  `AssertShellLayout` then fails with `"Ctrl-K" wrapped` (line 244). A missing hint is not a
  wrapped hint, so the message points the reader at CSS wrapping when the element is gone. The
  fix delta brings this in: before it, the missing element threw in the page script. The task
  asks that a missing element fail with an assertion that names the cause.
- Suggestion: Return `null` for a missing `.search-end` (make `SearchEndLines` an `int?`) and
  assert it is present with a "search-end hint is missing" message before the line count. Or
  keep `0` and word the count assertion so it covers both cases, for example
  `"Ctrl-K" hint is missing or wrapped`.
- Status: open

### Issue 2 — Severity: nit
- File: tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs:28
- Description: The Design line starts `MeasureAsync: the script keys are the ShellMetrics
  property names…`. The script now lives in `ReadShellMetricsAsync` (line 356), which
  `MeasureAsync` and `MissingBox_Should_FailWithAnAssertion` both call. The line names the wrong
  member, and line 30 ("runs that script") points back to it.
- Suggestion: Change the prefix to `ReadShellMetricsAsync:`.
- Status: open
