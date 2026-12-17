# Review framework — task 409

**Date:** 2026-12-17
**Host task:** kanban/in-progress/409-a-linked-agent-acts-on-behalf-of-its-human-delegation-not-impersonation/
**Diff scope:** branch `task/409-a-linked-agent-acts-on-behalf-of-its-human` vs `master` (6 commits, 86 files). Untracked kitchen review files are this round, not product.
**Plan / brief:** `task.md` (delegation, not impersonation) and `work.md` `## Goal (implementer restatement)`
**Effort:** 3 (by-diff, 3663 lines)
**Reviewer roster:** general
**Session IDs:** review oracle (grok), print mode, 2026-12-17. Implementer session is in `work.md` `## Session`.

## Budget (by-diff)

- Lines changed: 1192
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/` and the kitchen `work.md` review notes
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
- Screenshots listed for this round are judged as product pages (title, placement, copy), and `merged.md` names each file viewed

## Round 2

**Date:** 2026-12-18
**Diff scope:** fix delta `95488e82a..3213f44d9` (M1 and M2), not the whole branch. Kitchen land `377507a44` is `work.md` only.
**Effort:** 3 (by-diff, 1192 lines). Roster: general. Turn cap 200.
**Session:** review oracle (grok), print mode, 2026-12-18.
