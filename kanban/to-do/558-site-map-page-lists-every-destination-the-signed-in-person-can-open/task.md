# Site map page lists every destination the signed-in person can open

## Depends on

- 556

## Description

After task 556 a `Navigable` page may be in no menu. A person can then reach it only through
Ctrl-K. The agent already has a full list: `features/application/agent/agent-site-map.cs` builds
its site map from `NavigationDestinations`, the policy-filtered registry. There is no page that
shows a person the same list.

Steven asked on 2026-12-02 for a site map page.

Paths are under `source/container-apps/web/projects/web-spa/`.

## Requirements

- Add a Site map page at `/SiteMap`. It lists every `NavigationDestinations` entry the current
  principal may open, with its title and description, and each entry navigates to its page.
- Entries are grouped by `NavGroup` in the enum's declaration order, then `Order`. Pages with no
  `[Nav]` come last under one heading. A page in two groups is listed once, under its first.
- The list comes from the same source as the agent's site map and the Ctrl-K pages, so the
  three cannot differ. Add a test that the page's entries equal `NavigationDestinations` for the
  same principal.
- Signed out, the page shows the public destinations.
- The page is `Navigable` and reachable from a menu. If task 557 has landed, put it in the
  footer group. If not, put it in the account menu and say so in `## Results`.
- No new generator output: the page is a component over the existing registry.
- Follow `tw-feature-placement` for where the page lives, and `tw-blazor` for navigation as a
  TimeWarp.State action.

## Checklist

- [ ] `/SiteMap` page grouped by `NavGroup`, policy filtered
- [ ] Test: entries equal `NavigationDestinations` for an admin, a plain user, and signed out
- [ ] Reachable from a menu
- [ ] `dev build` 0 warnings 0 errors, `dev template-smoke`, `ganda repo audit`
- [ ] Evidence screenshots signed in and signed out

## Session

- Created: 1b3df116-dfdf-4057-8b87-e407247d6cd9 (2026-12-02)

## Notes

Do not run this worktree's Aspire AppHost. Worktree AppHosts share user secrets, and a worker
run rewrote the local postgres password before. Use the page-test host or a Playwright test
file. If the evidence gate needs a running app, stop and say so in `## Notes`.
