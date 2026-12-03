# Round 2 — merged findings
**Date:** 2026-12-03
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: kanban/in-progress/565-004-test-projects-prove-whether-jaribu-discovers-internal-test-classes-then-act-on-it/task.md (`## Notes` → `### Per-project counts (review M1)`)
- Description (round 1): the ticked checklist item claimed same-count discovery for every affected test project, and the record had counts for only one csproj project and one runfile.
- Source: general
- Disposition notes: Fixed in `1b56a3d4c`. Notes now hold a before → after table for all 22 fast and integration projects. Before is CI run 46926059053 (`230526ce4`, an ancestor of base `bd69dd9f4`; the only `tests/` change between them is a two-line comment in the `timewarp-testing` library). After is this worktree. Every row matches, including `web-jaribu-tests` 518 and `api-jaribu-tests` 9. `web-spa-playwright-tests`: 51 discovered locally, 1 failure from the guard `Not_Reference_Kanban_As_A_Path`, which was already failing at `bd69dd9f4` (checked with `git grep`). Fix-pass gates are recorded under `### How to validate` with exit codes.

## New findings

None.

## Duplicates / conflicts

- None (single reviewer).

## Evidence

- Viewed `evidence/page-registry-tests.png`. It shows the home page at `/` for an anonymous visitor. The page heading "TimeWarp.Architecture" and the "Welcome to TimeWarp.Architecture" card match the home content. The Home breadcrumb and the selected Home nav item agree. The Account card offers "Sign in" for a signed-out visitor. The command palette is centered over the page and lists Home (`/`), Sign in (`/Login`), and Site map (`/SiteMap`), each tagged "Page", above the keyboard hint row. Placement and copy are correct. The Sign in hint "Log in: go to /Login" uses different words from its label. That wording was already there and this task does not touch it, so it is not a finding. This task changes no product page, so the screenshot only satisfies the evidence gate.
