# Round 2 — merged findings
**Date:** 2026-12-03
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 1 | 0 |
| nit | 1 | 1 | 0 |

## Issues

### M1 — Severity: bug — Status: fixed
- File: source/container-apps/web/projects/web-spa/features/base/base-handler.cs, source/analyzers/timewarp-architecture-analyzers/generators/state-access-source-generator.cs, and the other widened files
- Description: Already-internal types and members had been made public (round 1).
- Disposition notes: Fixed in `a03e65c8c`. Against base `4758a6f0c`, the diff under `source/` and `tests/` contains only `public` → `internal` edits (133). None goes from `internal` to `public`. The generator, its test, `base-handler.cs`, `design-system/`, `FilterBar.razor`, and `LoginPage.razor` match the base again. The CA1055 suppression is removed. The suppression baseline is down to 96 CA1515 sections in `.editorconfig`.

### M2 — Severity: suggestion — Status: fixed
- File: .editorconfig CA1515 sections
- Description: Opt-out comments gave either/or reasons and were one section per file (round 1).
- Disposition notes: Fixed in `a03e65c8c`. Each section names a consumer or the member that exposes the type, CS0122 is spelled out, and files with the same reason share a brace-glob section. Ten named consumers were checked against the source; nine are accurate. The tenth is new finding M4.

### M3 — Severity: nit — Status: fixed
- File: .editorconfig
- Description: Runs of blank lines among the StateJsonContext sections (round 1).
- Disposition notes: Fixed. The CA1515 block uses single blank lines. The only two-line run left in `.editorconfig` is at line 293, which predates this task.

### M4 — Severity: nit — Status: open
- File: .editorconfig:609-613
- Description: The `IWebServerApiService` opt-out names `web-spa-integration-tests` `ScriptedProfileApi` as the consumer and says a non-friend assembly reports CS0122. `web-spa-integration-tests` is a friend (`web-spa.csproj:120`), so that consumer does not need the type public. The non-friend consumer that does is web-server: `HostedIdentitySessionAuthenticationStateProvider`, at `source/container-apps/web/platform/identity-host/hosted-identity-session-authentication-state-provider-server.cs:47`. The `-server` layer compiles into web-server per `feature-filename-grammar.g.props:18`, and the file takes an `IWebServerApiService` constructor parameter. The opt-out stays, but its stated reason is wrong.
- Suggestion: Name web-server's `HostedIdentitySessionAuthenticationStateProvider` constructor as the consumer, and drop the CS0122 claim about the friend test.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. Single reviewer.

## Observations (not findings)

- The goal restatement's second paragraph, added on the fix pass, matches the task's rules: no internal type becomes public, and each opt-out names its consumer. No misread.
- `## Results` and `### How to validate` cover this fix pass: build, the StateAccess generator test class, the web-spa integration suite (728 passed), template smoke, and audit. No gate was run by this review.
- Types that the friend test assemblies name and that were public at base stay public under the task's rule ("a type another assembly uses stays public"). Round 1 already noted that the friend assemblies would allow them to be internal, and that changing this is Steven's call on the spec.

## Evidence

Both screenshots were opened and judged as product pages. The fix pass returned `LoginPage.razor` and `FilterBar.razor` to the base, so neither page changes in the final diff. The shots are from the first pass.

- `evidence/login-page.png` — `/Login`, anonymous. The TimeWarp logo sits above a centered card titled "Sign in". The card holds a primary "Sign in with a passkey" button and the line "Don't have an account?" with a "Create account" button. The title matches the content, the placement is centered and clean, and the copy is plain. No defect.
- `evidence/filter-bar.png` — `/Admin/Feedback`, administrator. The page is titled "Feedback review", with the subtitle "Review filings. Filter by title, status, kind, and severity." and the breadcrumb Home / Feedback review. The Filter card has Search titles…, Status (Open (default)), Kind (All kinds), Severity (All severities), and Show closed. The Feedback table shows "No feedback matches this filter" and "Try another status, kind, or severity." The title and subtitle match the content, and the filter sits above the results. In the nav, Feedback review is selected under Admin. No defect.
