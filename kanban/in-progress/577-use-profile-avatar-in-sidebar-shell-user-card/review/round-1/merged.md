# Round 1 — merged findings
**Date:** 2026-12-10
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/design-system/samples/UserCardSample.razor:7
- Description: The image sample is a plain circle in the brand fill `#55409c`, the same fill the initials circle uses. On `/DesignSystem/user-card` the third row looks like an initials circle with the letters missing, not a picture replacing the initials. Requirement 6 and the page subtitle say this row demonstrates the picture. Its detail line `Photo` is a label for the reviewer rather than realistic card copy.
- Suggestion: Use an inline SVG data URI that reads as a picture and differs from the brand fill (for example a person silhouette on a contrasting background). Keep it in the design-system slice; do not reference `ProfileState` (TWA0009). Give the row a realistic detail. Re-capture `evidence/user-card.png` and `evidence/user-card-sample.png`.
- Source: general
- Disposition notes: fixed in implement-fix-2. The image row is an inline SVG person silhouette on light blue (#cfe3f2 / #46627a), named Grace Hopper with grace@example.test and OnClick to the profile page. evidence/user-card.png and evidence/user-card-sample.png re-captured.

### M2 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/design-system/design-system-parts.cs:241
- Description: The Usage snippet shows `Image="https://example.test/ada.png"` together with `OnClick`. No rendered row has both, and the URL does not load if someone copies it.
- Suggestion: Make the snippet match a rendered row. Either add `OnClick` to the image row, or show the image usage with a source that loads.
- Source: general
- Disposition notes: fixed in implement-fix-2. The image row now has OnClick, and the Usage snippet is that row with Image="@ProfileState.ProfileResponse?.Avatar". evidence/user-card-usage.png shows it.

## Duplicates / conflicts

- None. One reviewer.

## Evidence

Each screenshot was opened and judged as a product page.

- `evidence/shell-user-card.png` (route `/`): The page title "TimeWarp.Architecture" matches the home content. The sidebar card at the bottom left shows the round profile picture beside "Member". It is the same picture as the header account menu and the "Signed in" card on the page, which is the goal of the task. The card is placed under the nav and above the collapse toggle, as the shell requires. Nothing is wrong.
- `evidence/user-card.png` (route `/DesignSystem/user-card`, sample crop): Rows 1 and 2 show the "AL" initials circle. Row 3 ("Photo") is a solid purple circle with the same fill and no letters. It looks like an empty initials circle, not a picture. See M1.
- `evidence/user-card-sample.png` (route `/DesignSystem/user-card`, full page): The title "Design System" and the breadcrumb "User card" match the content. The subtitle copy describes the Image behavior correctly. The sidebar card shows the signed-in picture. The third sample row has the M1 problem. The Usage block shows `Image="https://example.test/ada.png"` with `OnClick`, which matches no row. See M2.
- `evidence/home-nav-rail.png` (route `/`, 1100px viewport, extra check for Requirement 5): In the 68px rail the picture stays round and undistorted, and it is centered in the column. That confirms Requirement 5.

## Gates

No build, test, audit, or hooks were run. The implementer's recorded `## Results` lists `./bin/dev build` (0 errors, 0 warnings), the `UserCard` and `TimeWarpPage` render tests, the design-system contract test, and the shell-nav and narrow-shell Playwright runs. Those runs cover every product path in the diff.
