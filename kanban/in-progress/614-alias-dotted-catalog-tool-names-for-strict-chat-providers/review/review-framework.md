# Review framework — task 614

**Date:** 2026-12-15
**Host task:** kanban/in-progress/614-alias-dotted-catalog-tool-names-for-strict-chat-providers/
**Diff scope:** branch `task/614-alias-dotted-catalog-tool-names-for-strict-chat` vs `master` (3 commits, 1046 lines). Product changes are the catalog wire alias, Ask and WebMCP publication and dispatch, the Ask approval and reasoning labels, the fake chat client, `llms.txt`, and the tests that pin those names.
**Plan / brief:** task.md — alias dotted catalog tool names so strict chat providers accept them, and keep the dotted name as the catalog identity.
**Effort:** 3 (by-diff). Roster axes: general.
**Reviewer roster:** general
**Session IDs:** review oracle, 2026-12-15. Implementer session 7478ab93-e810-4cf8-af8b-f13b271676f2.

## Budget (by-diff)

- Lines changed: 1046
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
