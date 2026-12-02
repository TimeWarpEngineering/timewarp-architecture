# Round 1 — general
**Date:** 2026-12-02
**Scope reviewed:** `020514879..HEAD` (task 557 commits), plus surrounding call sites
(`RouteLink.razor`, `Profile.razor` placement read, `tokens.css` footer height, FluentLayout
footer item comment in `TimeWarpPage.razor`), the five evidence screenshots, and `task.md`
`## Results` / `### How to validate`.

## Summary

The change adds `NavPlacement.Footer = 3`, a `NavGroup.Footer` member, a second
`[Nav(NavGroup.Footer, Order = 1)]` on `FeedbackListPage`, and a policy-filtered footer link row
in `TimeWarpPage.razor` that reads `NavigationDestinations.ForPlacementAsync(..., Footer)` with the
same auth-state reference cache `Profile.razor` uses, rendering `RouteLink`s (which dispatch
`RouteState.ChangeRoute`, no TWA0050 opt-out). The row is omitted when empty, and the badge keeps
its corner (Playwright asserts its left position within 2px across signed-in and signed-out).
CSS uses role and spacing tokens; the `!important` on the footer item's height follows the file's
existing pattern for FluentLayoutItem inline styles. Generator, render, destinations, and
Playwright tests cover signed in, signed out, no permission, 360px, and 1280px, with
`#if postgres` branches for the no-postgres variant (Feedback is postgres-only). The recorded
gates cover the change (build, targeted tests, both template-smoke variants, check-version,
lint-skills, audit). Risk is low. One stale comment remains.

The goal restatement matches the task: the requirements say links wrap or hide below 880px and
the implementer chose wrap and said so in Results; "same navigation form as the account menu"
is read as the action-based `RouteState.ChangeRoute` form, which is what 556 chose. No misread.

## Issues

### Issue 1 — Severity: nit
- File: source/container-apps/web/projects/web-spa/components/TimeWarpPage.razor:485
- Description: The comment above the footer `FluentLayoutItem` still says "no Height parameter,
  so the item keeps its default height: var(--layout-footer-height); TimeWarpPage.razor.css
  overrides the variable." This change made `TimeWarpPage.razor.css` set
  `.fluent-layout-item[area=footer]` to `height: auto !important; min-height: var(--twe-footer-height)`,
  so the item no longer keeps a fixed `--layout-footer-height` height; it grows when links wrap.
  The comment now describes behavior the CSS overrides, in a template file every generated app gets.
- Suggestion: Rewrite the comment to say the item's height is `auto` with
  `min-height: var(--twe-footer-height)` (set in `TimeWarpPage.razor.css`, task 557) so wrapped
  footer links grow the row, and that `--layout-footer-height` is still overridden for the layout's
  own calculations.
- Status: open
