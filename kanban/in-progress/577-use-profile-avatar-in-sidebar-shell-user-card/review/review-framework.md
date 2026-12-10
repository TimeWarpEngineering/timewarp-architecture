# Review framework

## Budget (by-diff)

- Lines changed: 236
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-12-10
**Host task:** kanban/in-progress/577-use-profile-avatar-in-sidebar-shell-user-card/
**Diff scope:** branch `task/577-use-profile-avatar-in-sidebar-shell-user-card` vs `master` (merge base), product paths under `source/` and `tests/`, plus the kitchen evidence
**Plan / brief:** task.md Requirements 1–7 and `## Goal (implementer restatement)`
**Effort:** 2, roster general (one reviewer, this oracle)
**Session IDs:** review oracle, Claude Opus 5.5 (claude-opus-5-5), ganda task work review node

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit. Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
