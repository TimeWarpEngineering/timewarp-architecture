# Review framework

## Budget (by-diff)

- Lines changed: 468
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope (reviewer)

**Date:** 2026-12-03
**Host task:** kanban/in-progress/565-005-switch-ca1515-off-for-web-spa-and-web-server-and-delete-their-per-file-opt-outs/
**Diff scope:** branch `task/565-005-switch-ca1515-off-for-web-spa-and-web-server-and` vs `master` (merge base; master is 1 kanban-only commit ahead)
**Plan / brief:** turn CA1515 off in web-spa.csproj and web-server.csproj with one reasoned line each; delete the per-file `.editorconfig` CA1515 sections for files those projects compile; update the suppression baseline
**Effort:** 2 (by-diff budget); roster general only
**Reviewer roster:** general (review oracle, Claude Opus 5.5)
**Session IDs:** review oracle session not reported by the host

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
