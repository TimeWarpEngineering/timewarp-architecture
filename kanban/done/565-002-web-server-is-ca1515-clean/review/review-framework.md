# Review framework

## Budget (by-diff)

- Lines changed: 330
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-12-03
**Host task:** kanban/in-progress/565-002-web-server-is-ca1515-clean/
**Diff scope:** branch `task/565-002-web-server-is-ca1515-clean` vs `master` (commit 0e7960d5a plus kanban landings)
**Plan / brief:** sort web-server's 54 CA1515 reports, make the no-caller types internal, drop the project `NoWarn`, keep a per-file `.editorconfig` opt-out for types another assembly names
**Effort:** 2
**Reviewer roster:** general
**Session IDs:** review oracle (claude-opus-5-5, ganda task work review node, headless)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks
- One targeted command may check one suspected bug; the finding names it
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
