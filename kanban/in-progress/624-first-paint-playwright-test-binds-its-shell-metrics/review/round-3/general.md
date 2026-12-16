# Round 3 — general
**Date:** 2026-12-17
**Scope reviewed:** fix delta `1aacd4cc7` on
`tests/container-apps/web/web-spa-playwright-tests/first-paint-playwright-tests.cs`, plus the
`work.md` record in `674a4ced6`.

## Summary

The fix pass closes the two round-2 nits. The page script now returns `null` for a missing
`.search-end`, and `ShellMetrics.SearchEndLines` is `int?`. `AssertShellLayout` asserts the hint
is present ("search-end hint is missing") after `RequireBoxes` and before the line count. A new
test, `MissingSearchEnd_Should_FailWithAnAssertion`, runs the real script on a page that has all
four boxes and no `.search-end`, and expects that message. The Design note now names
`ReadShellMetricsAsync`, and its lines describe the new null and the new test. The risk is low.
The change is test-only and does not weaken any assertion: the `ShouldBe(1, "\"Ctrl-K\"
wrapped")` check still runs whenever the hint exists.

Checked:

- The new fixture has `.twe-appbar`, `.twe-brand__logo`, `.twe-appbar__search`, and
  `.twe-appbar__search fluent-text-input`, so `RequireBoxes` passes. The first assertion to fail
  is the new search-end one, which runs before the `AppBarDisplay` and `HeaderBackground` checks
  that this fixture would also fail. The test is therefore deterministic for the message it
  expects.
- `SearchEndLines.ShouldBe(1, …)` on an `int?` uses Shouldly's generic `ShouldBe<T>`. The
  recorded build is 0 errors and 0 warnings.
- Only `AssertShellLayout` reads `SearchEndLines`. The settled comparison loop does not.
- The recorded class run is +5/x0 and includes `MissingSearchEnd`. That record covers this delta.

## Issues

None.
