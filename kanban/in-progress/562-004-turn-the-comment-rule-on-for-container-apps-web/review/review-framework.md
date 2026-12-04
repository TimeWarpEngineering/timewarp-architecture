# Review framework

## Budget (by-diff)

- Lines changed: 911
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Scope (round 1)

**Date:** 2026-12-04
**Host task:** kanban/in-progress/562-004-turn-the-comment-rule-on-for-container-apps-web/
**Diff scope:** branch `task/562-004-turn-the-comment-rule-on-for-container-apps-web` vs `master`
(`git diff master...HEAD`, commits 0a856781d, 528172c52; 532 product files, +436 / −2,867).
**Plan / brief:** task.md `## Goal (implementer restatement)` and the parent 562 handling list
(`kanban/in-progress/562-c-…/task.md`, "How every strip child handles a comment").
**Effort:** 3, roster axis `general` (one general reviewer; a read-only helper subagent sampled
the deleted `//` comments for lost why/constraint text, and each reported loss was re-checked by hand).
**Reviewer roster:** general
**Session IDs:** review oracle, Claude Code (claude-opus-5-5), ganda task work review node

## Scope (round 2)

**Date:** 2026-12-04
**Diff scope:** fix delta since round 1, commit 3563b21ca (123 product files plus kitchen). Round 1 IDs
are re-verified against the post-fix tree. The branch's added comment lines (`git diff 091a7675a..HEAD`)
were scanned for the round 1 classes: ids, strip artifacts, width, and `[Description]`.
**Effort:** 3, roster axis `general` (one general reviewer, no helper subagent).
**Session IDs:** review oracle round 2, Claude Code (claude-opus-5-5), ganda task work review node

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
