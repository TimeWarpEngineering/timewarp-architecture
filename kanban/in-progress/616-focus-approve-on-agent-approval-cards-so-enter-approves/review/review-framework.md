# Review framework — task 616

**Date:** 2026-12-15
**Host task:** kanban/in-progress/616-focus-approve-on-agent-approval-cards-so-enter-approves/
**Diff scope:** branch `task/616-focus-approve-on-agent-approval-cards-so-enter` vs `master` (3 commits, product diff plus the task kitchen). Untracked kitchen writes from this review stay unstaged.
**Plan / brief:** Focus Approve on a pending Ask card and the WebMCP banner so Enter approves a non-destructive tool. A contract with `DestructiveHint == true` gets no button default. Escape rejects. A non-empty draft keeps focus.
**Effort:** 3 (by-diff, 1035 lines). Roster axes: general. Turn cap: 200.
**Reviewer roster:** general
**Session IDs:** review oracle Grok `01a277f6-5e0d-7d03-8910-16bb65027b07` (GANDA_SESSION 1145398). Implementer session `37384ade-e59f-402b-86ed-7cbed38546ea`.

## Budget (by-diff)

- Lines changed: 1035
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
