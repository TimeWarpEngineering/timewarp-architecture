# Round 2 — merged findings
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
- File: source/container-apps/web/projects/web-spa/features/design-system/samples/UserCardSample.razor:8
- Description (round 1): The image sample was a plain brand-fill circle that looked like an empty initials circle, with the reviewer-label detail `Photo`.
- Source: general
- Disposition notes: Re-verified in round 2. The row is now an inline SVG person silhouette on light blue (Grace Hopper, `grace@example.test`, `OnClick` to the profile page). `evidence/user-card.png` and `evidence/user-card-sample.png` show it as a picture.

### M2 — Severity: nit — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/design-system/design-system-parts.cs:241
- Description (round 1): The Usage snippet used an address that does not load and matched no rendered row.
- Source: general
- Disposition notes: Re-verified in round 2. The snippet now matches the Grace Hopper row (name, detail, `OnClick`) and shows the shell's real source, `Image="@ProfileState.ProfileResponse?.Avatar"`, the same expression as `ShellUserCard.razor:83`. `evidence/user-card-usage.png` shows it.

No new findings on the fix delta.

## Duplicates / conflicts

- None. One reviewer.

## Evidence

I opened each screenshot and judged it as a product page.

- `evidence/shell-user-card.png` (route `/`): The title "TimeWarp.Architecture" matches the home content. The sidebar card at the bottom left, under the nav and above the collapse toggle, shows the round profile picture beside "Member". It is the same picture as the header account menu and the "Signed in" card on the page. That is the task's goal. No problems.
- `evidence/user-card.png` (route `/DesignSystem/user-card`, sample crop): The heading "User card" and the subtitle ("A picture replaces the initials when Image is set; a blank Image keeps the initials circle") match the rows. Rows 1 and 2 show the "AL" initials. Row 3 (Grace Hopper, `grace@example.test`) shows a person silhouette on light blue and reads clearly as a picture. M1 is resolved.
- `evidence/user-card-sample.png` (route `/DesignSystem/user-card`, full page): The title "Design System" and the breadcrumb "Home / Design System / User card" match the content. The sidebar card and the header menu show the same signed-in picture. The picture differs from `shell-user-card.png` because it was captured in a separate signed-in session, and it is consistent within this page. The sample card shows the corrected third row. No problems.
- `evidence/user-card-usage.png` (same route, scrolled to Usage; an extra check for M2): The Usage block reads `<UserCard Name="Grace Hopper" Detail="grace@example.test" Image="@ProfileState.ProfileResponse?...`, which matches the rendered third row. M2 is resolved.

## Gates

No build, test, audit, or hook was run. The implementer's `## Results` records the fix-pass `./bin/dev build` (0 errors, 0 warnings) and the design-system page contract test (PASS), which renders `UserCardSample`. Those runs cover both changed product files.
