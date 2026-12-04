# Review framework

## Budget (by-diff)

- Lines changed: 1532
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Framework — task 562-006

**Date:** 2026-12-04
**Host task:** kanban/in-progress/562-006-turn-the-comment-rule-on-for-tools-then-repo-wide/
**Diff scope:** branch `task/562-006-turn-the-comment-rule-on-for-tools-then-repo-wide` vs
`origin/feature/comment-rule-web-tools-repo-wide` (1714dfd86, the work-set base) — commits d5702aea3..437419141.
`git diff 1714dfd86..HEAD`: 122 files, +158 / −1374. The earlier 562-004 commits on the branch belong to
the base and are out of scope.
**Plan / brief:** task.md `## Goal (implementer restatement)` and `## Description`: strip `tools/` (and
yarp) comments outside Purpose / Design / Open Questions; reasons and constraints move into Design and name
the member; TWA0053 / TWA0054 become warnings at the root `[*.cs]`; per-area sections removed; AGENTS.md
Hard rules line.
**Effort:** 3, roster general (one general reviewer plus one helper read pass over `tools/dev-cli/services`)
**Reviewer roster:** general
**Session IDs:** review oracle (Claude Code, claude-opus-5-5), 2026-12-04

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
