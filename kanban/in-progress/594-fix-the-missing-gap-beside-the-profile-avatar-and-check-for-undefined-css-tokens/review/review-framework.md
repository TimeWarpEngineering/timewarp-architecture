# Review framework

## Budget (by-diff)

- Lines changed: 545
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope (task 594)

**Date:** 2026-12-10
**Host task:** kanban/in-progress/594-fix-the-missing-gap-beside-the-profile-avatar-and-check-for-undefined-css-tokens/
**Diff scope:** branch `task/594-fix-the-missing-gap-beside-the-profile-avatar-and` vs `master` (5 commits, 545 lines). Product change is `ProfilePage.razor.css` (`--twe-space-3`), `CssTokenScan` on `dev build`, scan tests, and the profile-avatar Playwright gap assertion. Evidence: `evidence/profile-page.png` and `evidence/profile-avatar-section.png`.
**Plan / brief:** task.md Description and Checklist, checked against `## Goal (implementer restatement)`. The profile avatar gap used an undefined `--twe-space-4`, so `gap` computed to 0. Use a token on the existing scale, and fail `dev build` when a tracked `source/` stylesheet references a `--twe-*` token nothing defines.
**Effort:** 2 (by-diff budget above; roster axis general)
**Reviewer roster:** general
**Session IDs:** review oracle, Grok 4.7, headless ganda task work (print mode). No vendor session id was on the prompt.

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
