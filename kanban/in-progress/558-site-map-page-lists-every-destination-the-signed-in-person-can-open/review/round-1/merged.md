# Round 1 — merged findings
**Date:** 2026-12-02
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: source/container-apps/web/projects/web-spa/features/application/navigation/site-map-groups.cs:72
- Description: Site map section headings show internal layout names. "Main" is the enum name used
  because `NavGroup.Main` has `Title = ""`. "Footer" is the placement name. Signed out, the page is
  a "Main" card and a "Footer" card that holds only "Site map". These headings describe where
  links sit on the screen, not what the pages are.
- Suggestion: Use reader-facing headings for the site map. For example, add an optional site-map
  heading on `[NavGroupIn]` for Main and Footer, or give `NavGroup.Footer` a real `Title` and use a
  better fallback than the enum name. Update the heading assertions in `site-map-page-tests.cs` and
  re-capture the evidence.
- Source: general
- Disposition notes:

### M2 — Severity: suggestion — Status: open
- File: kanban/in-progress/558-site-map-page-lists-every-destination-the-signed-in-person-can-open/evidence/readme.md:5
- Description: `evidence/site-map-page.png` shows only the Main and Account cards. The shell scrolls
  inside its content area, so `FullPage = true` still captures only the viewport. The evidence
  readme and `## Results → Evidence` say the image shows Admin, Demos, Developer, and Footer too.
- Suggestion: Capture the whole list (a taller viewport, an element screenshot of
  `[data-qa=SiteMap]`, or a second scrolled shot). Or make the caption match the image.
- Source: general
- Disposition notes:

### M3 — Severity: nit — Status: open
- File: tests/container-apps/web/web-spa-playwright-tests/site-map-playwright-tests.cs:160
- Description: `WaitInteractiveAsync` and `WaitProfileLoadedAsync` copy the `internal static` helpers
  that this diff moved into `NarrowShellLayoutMetrics` in the same test assembly.
- Suggestion: Reuse the `NarrowShellLayoutMetrics` helpers, or move the shared waits into one helper.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

Viewed as product pages:

- `evidence/site-map-page.png` (signed in, 1280×800). The title "Site map" and the subtitle "Every
  page you can open, grouped by section." match the content. The breadcrumb is Home / Site map. The
  footer shows Feedback and Site map, so the page is reachable as required. Each entry shows its
  title link, route, and description, and the layout is clean. Only the Main and Account cards are
  visible; the rest is below the fold (M2). The heading "Main" is an internal name (M1).
- `evidence/site-map-page-signed-out.png` (signed out, 1280×800). It shows only the public
  destinations, Home and Site map, and the footer shows only Site map, which meets "signed out, the
  page shows the public destinations". The "Footer" section heading is placement jargon, and with
  "Main" it is the whole page (M1).

## Verified (no finding)

- The page and `SiteMapGroups.ForAsync` both read `NavigationDestinations.ForAsync`, with no new
  generator output. The test fixture checks that the flattened groups equal the destination list for
  every principal.
- A page in two groups is listed once, under its first group (`NavPlacements[0]`). Pages with no
  `[Nav]` come last under "Other". Groups are ordered by `GroupOrder`, items by `Order`, and empty
  groups are omitted.
- Each entry navigates through `<RouteLink>` (`RouteState.ChangeRoute`), with no TWA0050 opt-out.
- The CSS uses role, neutral, and spacing tokens only, and reaches `RouteLink`'s anchor with an
  anchored `::deep`.
- The auth refresh uses the same `ReferenceEquals(LoadedAuthenticationState, …)` pattern as
  `TimeWarpPage.razor`.
- The footer and navigation test edits follow from the stated spec change (`/SiteMap` is anonymous
  and in the footer). The old "no footer row" invariant is kept as a deny-all authorization case.
  This is not a weakened check.
- The goal restatement matches the task's Requirements. No misread.
- The `## Results` gates cover build, the targeted render, unit, and Playwright tests, both
  template-smoke variants, and audit. No gate was re-run in this review.
