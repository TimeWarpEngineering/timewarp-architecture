# Round 1 — general
**Date:** 2026-12-02
**Scope reviewed:** task commits `e5570d71b..HEAD`: `site-map-groups.cs`, `SiteMapPage.razor` / `.razor.cs` /
`.razor.css`, the `navigation-destinations.cs` Design note, `site-map-page-tests.cs`,
`navigation-destinations-tests.cs` and its fixture, `narrow-shell-render-tests.cs`,
`narrow-shell-playwright-tests.cs`, `narrow-shell-layout-metrics.cs`, `site-map-playwright-tests.cs`,
and the evidence screenshots and readme.

## Summary

The change adds an anonymous `/SiteMap` page in the footer group. It renders
`NavigationDestinations.ForAsync` through a pure `SiteMapGroups.Group` helper, so the page, Ctrl-K, and
the agent site map read one source. It adds no generator output. Grouping, dedup under the first
`[Nav]`, the trailing "Other" group, ordering, and auth refresh (the same `ReferenceEquals` pattern as
`TimeWarpPage`) are correct. The tests check the page against `NavigationDestinations` for four
principals, plus a synthetic unit case. The footer test changes follow from the new anonymous footer
page, and they are not a weakened check: the old "no footer nav" case is kept as a deny-all
authorization case. The goal restatement matches the task. The `## Results` record covers build,
targeted tests, both smoke variants, and audit.

The problems are in what a person sees. Two section headings are internal layout names, and the
signed-in screenshot does not show what its caption says it shows.

## Issues

### Issue 1 — Severity: suggestion
- File: source/container-apps/web/projects/web-spa/features/application/navigation/site-map-groups.cs:72
- Description: Section headings show internal placement names. `NavGroup.Main` has `Title = ""`
  (flat sidebar), so it falls back to its enum name "Main". `NavGroup.Footer` has no title, so it
  shows as "Footer". In both screenshots the page has a "Main" card holding Home. The signed-out page
  has a "Footer" card whose only entry is "Site map". "Footer" names where a link sits on the
  screen, not what the pages are. Signed out, that is half the page. This template ships to every
  generated app.
- Suggestion: Give the site map reader-facing headings that do not depend on the menu layout. For
  example, add an optional site-map heading to `[NavGroupIn]` and set it for Main and Footer (for
  example "General" and "About this site"). Or give `NavGroup.Footer` a real `Title` and use a
  better fallback than the enum name for a blank title. Update the heading assertions in
  `site-map-page-tests.cs` and the evidence.
- Status: open

### Issue 2 — Severity: suggestion
- File: kanban/in-progress/558-site-map-page-lists-every-destination-the-signed-in-person-can-open/evidence/readme.md:5
- Description: `evidence/site-map-page.png` shows only the Main and Account cards. The page scrolls
  inside the shell's content area, so `FullPage = true` in `site-map-playwright-tests.cs` still
  captures only the 1280×800 viewport. The evidence readme and `## Results → Evidence` say the image
  shows the sections "Main, Account with Feedback listed once, Admin, Demos, Developer, Footer with
  Site map". Admin, Demos, Developer, and Footer are not in the image. The tests do assert the group
  order, but the evidence overstates what it shows, and a reviewer cannot judge the lower sections.
- Suggestion: Capture the whole site map. Use a viewport tall enough for all groups, screenshot the
  `[data-qa=SiteMap]` element, or add a second scrolled capture. Or correct the readme and Results
  text to describe only what the image shows.
- Status: open

### Issue 3 — Severity: nit
- File: tests/container-apps/web/web-spa-playwright-tests/site-map-playwright-tests.cs:160
- Description: `WaitInteractiveAsync` and `WaitProfileLoadedAsync` are copied word for word from the
  helpers this same diff moved into `NarrowShellLayoutMetrics` as `internal static` (same test
  assembly). Two copies of the profile-ready JS predicate can drift.
- Suggestion: Call `NarrowShellLayoutMetrics.WaitInteractiveAsync` / `WaitProfileLoadedAsync`, or
  move the shared waits into one helper both test classes use.
- Status: open
