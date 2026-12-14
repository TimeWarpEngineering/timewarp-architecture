# Review framework — task 613

**Date:** 2026-12-14
**Host task:** kanban/in-progress/613-chat-target-probe-works-with-every-provider-preset/
**Diff scope:** branch `task/613-chat-target-probe-works-with-every-provider-preset` vs merge-base `8f7298ac` (master). Product diff is the agent-chat probe, request shape, header policy, problem copy, and Jaribu tests (986 lines changed on the budget count).
**Plan / brief:** task.md Description, Requirements, and `## Goal (implementer restatement)`. The probe must use one per-preset request shape, map provider 4xx to a scrubbed provider problem, and keep unreachable for transport, timeout, and 5xx.
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** review grok session 01a272f8-1833-7bd2-a063-20bc142a25af; implementer session bd19d348-9c68-4447-8289-15c7697c5519

## Budget (by-diff)

- Lines changed: 986
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/` and the task kitchen fields this skill allows (`## Results`, `## Session`, `## Learnings` for a misread)
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
