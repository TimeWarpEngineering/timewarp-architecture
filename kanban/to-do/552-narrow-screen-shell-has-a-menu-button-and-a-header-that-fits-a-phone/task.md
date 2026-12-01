# Narrow-screen shell has a menu button and a header that fits a phone

## Description

Below 880px wide the app has no navigation. Seen on a phone at arch.timewarp.work on 2026-12-01:
the header shows the logo, a box that reads "Ctrl-K", and "Ask Akili". There is no sidebar, no
menu button, no theme toggle, and no avatar menu.

- **No way to open the navigation.** `components/TimeWarpPage.razor` builds the shell on
  `FluentLayout`. Below 880px `FluentLayout` hides the navigation item and shows it as a drawer
  when a menu button asks for it. The shell has no menu button: nothing in web-spa uses
  `FluentLayoutHamburger` or an equivalent. The Design note says "Below 880px Fluent's drawer is
  unchanged and the toggle is hidden", and `TimeWarpPage.razor.css` hides
  `.twe-nav-column__toggle` at that width. So the drawer exists and nothing opens it.
- **The header does not fit.** `.twe-appbar` lays out brand, search, and actions in one row.
  On a phone the theme toggle and the profile menu (`features/profiles/components/Profile.razor`)
  are pushed past the right edge. Profile, Settings, and Sign out are then unreachable from the
  header.
- **The search box is labelled for a keyboard.** At that width it shows only its "Ctrl-K" hint.

A signed-in phone user can reach other pages only through links that happen to be on the page.

Paths are under `source/container-apps/web/projects/web-spa/`.

## Requirements

### Menu button and drawer

- Below 880px the header shows a menu button at its left edge. It opens the existing `NavMenu`
  as a drawer. Use FluentUI v5's own layout support for this (check `FluentLayout` and
  `FluentLayoutHamburger` with the `fluentui-mcp` tool first). Do not build a second navigation
  component and do not patch FluentUI internals with script.
- The drawer shows the same destinations as the desktop column, including the pinned bottom
  group and the user card. They still come from `NavigationDestinations`, so the list cannot
  drift.
- Choosing a destination closes the drawer. So do Escape, a tap outside it, and the browser
  back gesture if FluentUI supports that.
- The button has an accessible name and reports expanded or collapsed. Focus moves into the
  drawer when it opens and returns to the button when it closes.
- Opening and closing is a TimeWarp.State action, like the existing `ToggleMenu`. The stored
  full or rail choice (`twe.shellNav`) applies from 880px up only and is not changed by the
  drawer.
- From 880px up nothing changes: full column from 1280px, rail from 880px to 1279px, the
  existing collapse and expand toggle.

### Header that fits a phone

- At 360px wide the header shows, in one row with no horizontal scroll and nothing clipped:
  the menu button, the logo, a search button, the Ask button, and the profile menu.
- The search field becomes an icon button that opens the command palette. It has an accessible
  name and does not show "Ctrl-K".
- The brand uses the icon mark alone when the wordmark does not fit. It reads `BrandOptions`
  (`tw-brand`); do not add a second logo setting if an icon source already exists.
- The profile menu stays visible and keeps Profile, Settings, and Sign out. Signed out, the
  sign-in entry stays reachable.
- The theme toggle may move into the profile menu or the drawer below 880px. Say which in
  `## Results`.
- Touch targets in the header are at least 44 by 44 CSS pixels.
- Follow `tw-blazor-css-strategy` and `tw-blazor-layout`: isolated CSS in the shell, role
  tokens only, no `<style>` element, no inline `style`.

### Out of scope

- Whether Profile and Settings stay in the sidebar as well as the profile menu. That decision
  waits for this task.
- The Ask panel's narrow-screen layout, which already covers the viewport.

## Checklist

- [ ] FluentUI v5 layout drawer and hamburger API checked
- [ ] Menu button below 880px opens `NavMenu` as a drawer
- [ ] Drawer closes on navigation, Escape, and outside tap; focus is managed
- [ ] Open and close is a State action; `twe.shellNav` untouched below 880px
- [ ] Header fits 360px: menu, logo mark, search button, Ask, profile menu
- [ ] Theme toggle has a home below 880px
- [ ] 880px and wider unchanged (full, rail, toggle)
- [ ] Playwright test at a phone viewport: open the drawer, go to a page, drawer closed; open
      the profile menu, Profile, Settings, and Sign out present
- [ ] Shell Design region in `TimeWarpPage.razor` and the `tw-blazor-layout` skill updated
- [ ] `dev build` is 0 warnings and 0 errors
- [ ] Screenshots at 360px (header, drawer open, profile menu open) and 1280px in `## Results`

## Session

- Created: 1b3df116-dfdf-4057-8b87-e407247d6cd9 (2026-12-01)

## Notes

Reported by Steven 2026-12-01 with a phone screenshot: "notice on mobile no nav menu at all".
He asked for both parts filed: the menu button that opens the navigation as a drawer, and the
header that fits a phone. They are one task because both change the app bar in
`TimeWarpPage.razor` and its CSS.

Do not run this worktree's Aspire AppHost: worktree AppHosts share user secrets with the main
checkout. Use the page-test host or a Playwright test file. If the evidence gate needs a running
app, stop and say so in `## Session`.

## Resume note

2026-12-01

```text
Launch with: ganda task work 552 --profile implementer-antigravity --model gemini-4-neon-high --review-profile reviewer-claude. Steven asked for agy Neon high and Opus 5.5 on 2026-12-01. The default pick is implementer-cursor, and cursor-agent is not logged in on this machine. The filing session (terminal t7j) published this note and released its claim right after opening this tab, so the task is unclaimed.
```
