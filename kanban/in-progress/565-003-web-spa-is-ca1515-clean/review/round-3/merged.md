# Round 3 — merged findings
**Date:** 2026-12-03
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 0 | 2 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- Disposition notes: Fixed in `a03e65c8c` (verified in round 2). Not touched by this delta.

### M2 — Severity: suggestion — Status: fixed
- Disposition notes: Fixed in `a03e65c8c` (verified in round 2). Not touched by this delta.

### M3 — Severity: nit — Status: fixed
- Disposition notes: Fixed in `a03e65c8c` (verified in round 2). Not touched by this delta.

### M4 — Severity: nit — Status: fixed
- File: .editorconfig:609-612
- Description: The `IWebServerApiService` opt-out named the friend test `ScriptedProfileApi` as its consumer (round 2).
- Source: general
- Disposition notes: Fixed in `a61127fd9`. The comment now names web-server's `HostedIdentitySessionAuthenticationStateProvider` constructor (`hosted-identity-session-authentication-state-provider-server.cs:46-48`, which takes `IWebServerApiService`). web-server is not in web-spa's InternalsVisibleTo list (`web-spa.csproj:120-124`), so the CS0122 claim holds. The friend-test claim is gone.

## Duplicates / conflicts

- None. Single reviewer, no new findings.

## Evidence

Both screenshots were opened and judged as product pages. `LoginPage.razor` and `FilterBar.razor` match the base, and this delta changes only a comment, so neither page changes. The shots are from the first pass.

- `evidence/login-page.png` — `/Login`, anonymous. The TimeWarp logo sits above a centered card titled "Sign in". The card holds a primary "Sign in with a passkey" button, then "Don't have an account?" with a "Create account" button. The title matches the content, the placement is centered, and the copy is plain. No defect.
- `evidence/filter-bar.png` — `/Admin/Feedback`, administrator. The page title is "Feedback review", with the subtitle "Review filings. Filter by title, status, kind, and severity." and the breadcrumb Home / Feedback review. The Filter card holds Search titles…, Status (Open (default)), Kind (All kinds), Severity (All severities), and Show closed. Below it, the Feedback table shows "No feedback matches this filter" and "Try another status, kind, or severity." Feedback review is selected under Admin in the nav. The title matches the content, and the filter sits above the results. No defect.
