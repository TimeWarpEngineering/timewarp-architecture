# Review framework

## Budget (by-diff)

- Lines changed: 362
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

# Review framework — task 549

**Date:** 2026-12-01
**Host task:** kanban/in-progress/549-authentication-page-accepted-tenant-list-has-no-spacing/
**Diff scope:** branch `task/549-authentication-page-accepted-tenant-list-has-no` vs `master`
(`AuthenticationPage.razor`, `AuthenticationPage.razor.cs`, new `AuthenticationPage.razor.css`, kitchen evidence)
**Plan / brief:** task.md Requirements + `## Goal (implementer restatement)`: lay the accepted
tenant field out as two entry rows plus list, error, and help, spaced with `--twe-space-*`
tokens, through isolated page CSS.
**Effort:** 2 (by-diff budget above)
**Reviewer roster:** general
**Session IDs:** review oracle (claude, claude-opus-5-5), session id not exposed to the oracle

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks
- Exception: one targeted command may check one suspected bug; the finding names it
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
