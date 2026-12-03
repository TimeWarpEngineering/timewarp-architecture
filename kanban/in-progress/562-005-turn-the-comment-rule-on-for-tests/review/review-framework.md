# Review framework

## Budget (by-diff)

- Lines changed: 685
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Review framework — task 562-005

**Date:** 2026-12-04
**Host task:** kanban/in-progress/562-005-turn-the-comment-rule-on-for-tests/
**Diff scope:** round 1: 39e839222..ca90397cd (strip commit 53d2b4e92 and the evidence commit).
Round 2: the fix delta ca90397cd..2922d14ed (fix commit 437013404; 2922d14ed lands round-1 artifacts only).
**Plan / brief:** task.md Description, `## Goal (implementer restatement)`, and the parent 562 "How every strip child handles a comment" list
**Effort:** round 1 effort 3; round 2 effort 2 (by-diff budget above)
**Reviewer roster:** general (review oracle, claude-opus-5-5)
**Session IDs:** review oracle under ganda task work (Claude Code headless; vendor session ids are on task.md `## Session`)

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
