# Review framework

## Budget (by-diff)

- Lines changed: 2308
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Scope (task 601)

**Date:** 2026-12-12
**Host task:** kanban/in-progress/601-add-well-known-ai-provider-presets-and-model-list-discovery-to-chat-target-ui/
**Diff scope:** branch `task/601-add-well-known-ai-provider-presets-and-model-list` vs `master` (commits 0d3e1e1af, 5b244097c, 9ba5a66a6)
**Plan / brief:** task.md Requirements and `## Goal (implementer restatement)`: provider preset catalog + Other, `/models` discovery with stored-key endpoint-match guard, shared ChatTargetEditor on Admin → AI and Profile, copy alignment.
**Effort:** 3 (by-diff), roster general
**Reviewer roster:** general
**Session IDs:** review oracle claude-opus-5-5 (Claude Code, ganda task work review node)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
