# Review framework — task 615

**Date:** 2026-12-15
**Host task:** kanban/in-progress/615-move-the-administrator-setup-checklist-to-its-own-page/
**Diff scope:** branch `task/615-move-the-administrator-setup-checklist-to-its-own` vs `master` (`03d61b4f2` plus the kanban land commit). Product diff is the setup-checklist move; kitchen evidence and `task.md` ride along.
**Plan / brief:** Move the administrator setup checklist from `/Admin/Authentication` to `/Admin/Setup`. Catalog and wire item gain page path and dismissable. Six existing rows stay dismissable and still point at Authentication. No new production row.
**Effort:** 3 (by-diff, 952 lines)
**Reviewer roster:** general
**Session IDs:** review oracle grok session `01a277b3-b74f-70f3-875d-5be71c4d188f`

## Budget (by-diff)

- Lines changed: 952
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
