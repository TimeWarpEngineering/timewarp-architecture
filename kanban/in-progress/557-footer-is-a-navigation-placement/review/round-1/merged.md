# Round 1 — merged findings
**Date:** 2026-12-02
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues

### M1 — Severity: nit — Status: open
- File: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor:485
- Description: The comment above the footer `FluentLayoutItem` says the item keeps its default
  `height: var(--layout-footer-height)`. This change sets `.fluent-layout-item[area=footer]` to
  `height: auto !important; min-height: var(--twe-footer-height)` in `TimeWarpPage.razor.css`, so
  the comment now contradicts the CSS in a file every generated app gets.
- Suggestion: Say the item's height is `auto` with `min-height: var(--twe-footer-height)` (task 557)
  so wrapped footer links grow the row, and that `--layout-footer-height` is still overridden for
  the layout's own calculations.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None (single reviewer).

## Evidence

Each screenshot was opened and judged as a product page.

- `evidence/time-warp-page.png` (1280px, signed in, `/`): title "TimeWarp.Architecture" fits the
  home content. Footer reads render mode icon, a thin rule, the `Feedback` link, the spinner in the
  middle, and the version on the right. Feedback is not in the sidebar. Placement and copy are
  right for a footer link.
- `evidence/feedback-list-page.png` (1280px, signed in, `/Feedback`): title "Feedback" matches the
  filing form, the breadcrumb reads Home / Feedback, and the footer `Feedback` link is underlined
  after the click. Pre-existing copy note, not in this diff: the card heading "File feedback" is
  followed by a second "Feedback" heading inside the form, which repeats the page title.
- `evidence/footer-360-signed-in.png` (360px, signed in, `/`): badge and `Feedback` fit one row
  with the version, no sideways scroll, and the footer sits below the content. Pre-existing, not in
  this diff: the page title breaks mid-word ("TimeWarp.Architec / ture").
- `evidence/footer-1280-signed-out.png` (1280px, signed out, `/`): no link row; the badge keeps
  the left corner and the version keeps the right.
- `evidence/footer-360-signed-out.png` (360px, signed out, `/`): no link row; the badge keeps the
  left corner.

## Gates record

`## Results` records `./bin/dev build`, the targeted generator, destinations, render, and
Playwright test files, `lint-skills`, `check-version`, `template-smoke` (default and
`SmokeNoPostgres`), and `ganda repo audit`. That covers the change. This review ran no gates and
no targeted command.
