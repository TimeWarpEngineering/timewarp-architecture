# Round 2 — merged findings
**Date:** 2026-12-02
**Sources:** general
**Scope:** fix delta `eebb8bc4c..be169ee20` (commit be169ee20)

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 1 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/application/navigation/site-map-groups.cs:77
- Description: Site map section headings showed internal layout names ("Main", "Footer").
- Source: general (round 1)
- Disposition notes: Fixed in be169ee20. `NavGroup.Footer` has `Title = "Resources"`, and a blank
  title falls back to `SiteMapGroups.UntitledGroupHeading` ("General"). Render, unit, and
  Playwright tests assert the headings. Both screenshots show General and Resources.

### M2 — Severity: suggestion — Status: fixed
- File: tests/container-apps/web/web-spa-playwright-tests/site-map-playwright-tests.cs:97
- Description: The signed-in screenshot showed only two of the six sections its caption listed.
- Source: general (round 1)
- Disposition notes: Fixed in be169ee20. The viewport is set to the full shell height before
  capture (1280×2305) and restored afterwards. The image shows all six sections and the footer.
  The captions match.

### M3 — Severity: nit — Status: fixed
- File: tests/container-apps/web/web-spa-playwright-tests/site-map-playwright-tests.cs:33
- Description: Duplicated Playwright wait helpers.
- Source: general (round 1)
- Disposition notes: Fixed in be169ee20. The local copies were removed, and the test uses
  `NarrowShellLayoutMetrics` through `using static`.

No new findings on the fix delta.

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

Viewed as product pages:

- `evidence/site-map-page.png` (signed in, 1280×2305 full height). The title "Site map" and the
  subtitle "Every page you can open, grouped by section." match the content. The breadcrumb is
  Home / Site map. Sections run General (Home), Account (Profile, Settings, Agent links,
  Feedback), Admin, Demos, Developer, and Resources (Site map), in sidebar order. Feedback appears
  once, under Account. Each entry shows a title link, its route, and a one-line description. The
  footer shows Feedback and Site map, so the page is reachable from a menu. The headings now
  describe the pages rather than screen placement. The cards are evenly spaced, with no overflow
  or clipping.
- `evidence/site-map-page-signed-out.png` (signed out, 1280×800). Only the public destinations
  show: General (Home) and Resources (Site map). The footer shows only Site map, and the sidebar
  shows only Home. This meets "signed out, the page shows the public destinations".

## Verified (no finding)

- The goal restatement still matches the task's Requirements. Its parenthetical "falling back to
  the group's enum name" describes the round-1 design that review changed. `## Results` records
  the new fallback. This is not a misread of the task.
- Changing the footer group title also changes the agent site map group label to "Resources",
  which matches the page. No test or code expects the old "Footer" title.
- The fix-pass gate record covers build, the affected render, unit, and Playwright tests, and
  audit.
