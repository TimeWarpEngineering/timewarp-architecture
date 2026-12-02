# Footer is a navigation placement

## Depends on

- 556

## Description

Task 556 lets a page declare its menu with `[Nav(NavGroup.X, Order = n)]`, where each
`NavGroup` member names a `NavPlacement`. Its placements are the sidebar and the account menu.
The shell footer in `components/TimeWarpPage.razor` (`<footer class="twe-footer">`) shows the
render mode badge and no links.

Steven asked on 2026-12-02 for the footer to be a placement too.

Paths are under `source/container-apps/web/projects/web-spa/`.

## Requirements

- Add `NavPlacement.Footer` and a `NavGroup.Footer` member that uses it.
- The shell footer renders that placement's pages as a row of links from the registry, policy
  filtered, in `Order`. It uses the same registry query the sidebar and account menu use. No
  footer link is hand-written.
- Feedback is the first member: it carries a second `[Nav]` for the footer and stays in the
  account menu. When task 558 has landed, its Site map page is a member too; if 558 has not
  landed, leave that to 558.
- A person who may open none of the footer's pages sees no link row. The render mode badge
  keeps its place.
- At 360px wide the footer does not scroll sideways and does not cover page content. Links wrap
  or the row hides below 880px; say which in `## Results`.
- Footer links keep the same navigation form task 556 chose for the account menu.
- Styles are isolated CSS with role tokens only (`tw-blazor-css-strategy`).
- Update the `TimeWarpPage.razor` Design region and `skills/tw-blazor-layout/SKILL.md`.

## Checklist

- [ ] `NavPlacement.Footer` and `NavGroup.Footer`
- [ ] Footer renders its placement from the registry
- [ ] Feedback listed in the footer and still in the account menu
- [ ] Render or Playwright tests: signed in, signed out, 360px and 1280px
- [ ] Design region and `tw-blazor-layout` updated
- [ ] `dev build` 0 warnings 0 errors, `dev template-smoke`, `dev check-version`, `ganda repo audit`
- [ ] Evidence screenshots of the footer at 1280px and 360px

## Session

- Created: 1b3df116-dfdf-4057-8b87-e407247d6cd9 (2026-12-02)

## Notes

Do not run this worktree's Aspire AppHost. Worktree AppHosts share user secrets, and a worker
run rewrote the local postgres password before. Use the page-test host or a Playwright test
file. If the evidence gate needs a running app, stop and say so in `## Notes`.
