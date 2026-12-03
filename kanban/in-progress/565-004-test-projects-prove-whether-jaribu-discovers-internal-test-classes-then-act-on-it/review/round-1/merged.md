# Round 1 — merged findings
**Date:** 2026-12-03
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: bug — Status: open
- File: kanban/in-progress/565-004-test-projects-prove-whether-jaribu-discovers-internal-test-classes-then-act-on-it/task.md (Checklist item 3, `## Notes`)
- Description: The checklist item "every affected test project still discovers and passes the same number of tests as before (counts in the notes)" is ticked. Before and after counts exist for only one csproj project (`foundation-infrastructure-tests` 11 → 11) and one runfile (permission-ids 8 → 8). About 20 other test projects had classes made internal and were not run. They include `dev-cli-tests`, `agent-identity-cli-tests`, the analyzer and foundation test projects, the library tests, the web, api, yarp, and aspire integration projects, `web-spa-integration-tests`, and `web-spa-playwright-tests`. The web-jaribu-tests aggregator's 518/518 has no before figure. A class Jaribu stops registering does not fail a run. It only lowers the count, so the count comparison is the check this task asked for.
- Suggestion: Run the affected projects on the branch and record a per-project before → after table. Before counts come from base `bd69dd9f4` or master's last CI run. Where a project cannot run locally (Playwright, Testcontainers), name the CI job that reports its count.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None (single reviewer).

## Evidence

- Viewed `evidence/page-registry-tests.png`. It shows the home page at `/` for an anonymous visitor. The page title "TimeWarp.Architecture" and the "Welcome to TimeWarp.Architecture" card match the home content. The Home nav item is selected. The command palette is open in the center and lists Home (`/`), Sign in (`/Login`), and Site map (`/SiteMap`), each tagged "Page", above the keyboard hint row. Placement and copy read correctly for a signed-out visitor. One small existing wording mismatch: the Sign in entry's hint says "Log in: go to /Login" while its label says "Sign in". This task does not touch that, so it is not a finding here. This change edits no product page. The screenshot satisfies the evidence gate but does not prove anything about the visibility change.
