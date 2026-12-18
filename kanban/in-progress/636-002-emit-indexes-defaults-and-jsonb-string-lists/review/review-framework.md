# Review framework

## Budget (by-diff)

- Lines changed: 426
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

# Review framework — task 636-002

**Date:** 2026-12-18
**Host task:** kanban/in-progress/636-002-emit-indexes-defaults-and-jsonb-string-lists/
**Diff scope:** branch `task/636-002-emit-indexes-defaults-and-jsonb-string-lists` vs `master` (merge base), commit fca80f342
**Plan / brief:** `task.md` (G1 index, G2 column default, G3 jsonb string list; TWE021 kept for the other refused shapes; skill section "Refused vs. not expressible")
**Effort:** 2 (by-diff budget above); roster axis general
**Reviewer roster:** general
**Session IDs:** review oracle (Claude Opus 5.5, ganda task work), session id not exposed

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
