# Round 2 — general
**Date:** 2026-12-10
**Scope reviewed:** fix delta since round 1, commit `da0277991` (fix: make the user-card picture sample read as a photo and match its usage snippet) plus land commit `0b275e6ef`. Product files: `features/design-system/samples/UserCardSample.razor` and `features/design-system/design-system-parts.cs`. Evidence re-captures: `evidence/user-card.png`, `evidence/user-card-sample.png`, new `evidence/user-card-usage.png`.

## Summary

The fix pass resolves both round-1 findings. The third sample row now uses an inline SVG person silhouette (`#46627a` on `#cfe3f2`), so it reads as a picture beside the brand-fill initials circles. The row carries realistic copy (Grace Hopper, `grace@example.test`) and `OnClick`. The Usage snippet now matches that row's name, detail, and `OnClick`, and it shows the image source the shell really uses (`Image="@ProfileState.ProfileResponse?.Avatar"`, the same expression as `ShellUserCard.razor:83`). The sample stays in the design-system slice and does not reference `ProfileState` in code. The snippet is a string literal, so it does not compile, and TWA0009 does not apply to it. Risk is low. The change touches only sample markup and a doc string.

## Prior findings re-verified

- M1 (suggestion): fixed. `UserCardSample.razor:8` has the silhouette data URI, and `UserCardSample.razor:18` renders the Grace Hopper row. Both screenshots show a person silhouette on light blue, clearly different from the purple "AL" circles.
- M2 (nit): fixed. `design-system-parts.cs:241` snippet matches the rendered row, and `user-card-usage.png` shows it on the page.

## Issues

None.

## Recorded gates

`## Results` records a fix-pass `./bin/dev build` (0 errors, 0 warnings) and the design-system page contract test (PASS), which renders `UserCardSample` and the part table. That covers the two changed product files. No search found a test that pinned the old `Photo` detail or the old snippet text. No build, test, audit, or hook was run in this review.
