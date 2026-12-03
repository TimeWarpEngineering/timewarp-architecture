# Review framework

## Budget (by-diff)

- Lines changed: 3669
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

# Review framework — task 562-005

**Date:** 2026-12-04
**Host task:** kanban/in-progress/562-005-turn-the-comment-rule-on-for-tests/
**Diff scope:** branch `task/562-005-turn-the-comment-rule-on-for-tests` from 39e839222 (move to in-progress) to ca90397cd: commit 53d2b4e92 (456 files, `.editorconfig` plus `tests/**.cs`) and the evidence commit 621378f77
**Plan / brief:** task.md Description, `## Goal (implementer restatement)`, and the parent 562 "How every strip child handles a comment" list
**Effort:** 3 (by-diff budget above); roster axes: general
**Reviewer roster:** general (review oracle, claude-opus-5-5)
**Session IDs:** review oracle under ganda task work (Claude Code headless; no vendor session id exposed to this session)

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
