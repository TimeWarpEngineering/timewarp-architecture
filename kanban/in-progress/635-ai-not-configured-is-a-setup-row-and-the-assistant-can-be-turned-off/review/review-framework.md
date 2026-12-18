# Review framework — task 635

**Date:** 2026-12-18
**Host task:** kanban/in-progress/635-ai-not-configured-is-a-setup-row-and-the-assistant-can-be-turned-off/
**Diff scope:** branch `task/635-ai-not-configured-is-a-setup-row-and-the-assistant` vs `master` (4 commits; product diff plus kitchen). Untracked kitchen files under `review/` are this review.
**Plan / brief:** `task.md` — AI not configured is a Setup row, and the in-app assistant can be turned off at runtime. No template flag.
**Effort:** 3 (general only)
**Reviewer roster:** general
**Session IDs:** implementer session 5a8c6759-629a-4cb3-8438-ddb97f8570f9; review oracle, this session

## Budget (by-diff)

- Lines changed: 2746
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
