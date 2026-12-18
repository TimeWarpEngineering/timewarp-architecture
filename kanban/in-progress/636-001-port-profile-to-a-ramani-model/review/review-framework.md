# Review framework

## Budget (by-diff)

- Lines changed: 365
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Framework — task 636-001

**Date:** 2026-12-18
**Host task:** kanban/in-progress/636-001-port-profile-to-a-ramani-model/
**Diff scope:** branch `task/636-001-port-profile-to-a-ramani-model` vs `master`, 659ed8690..149292797 (product commit 1360047d4)
**Plan / brief:** `task.md`: port Profile's structure and EF mapping to a Ramani class model (`profiles-model.cs`), behavior stays hand-written, constants renamed to `DisplayNameMaxLength` / `EmailMaxLength`, golden committed.
**Effort:** 2 (general axis only)
**Reviewer roster:** general
**Session IDs:** review oracle (claude, Opus 5.5), session id not exposed in print mode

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
