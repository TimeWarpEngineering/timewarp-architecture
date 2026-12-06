# Review framework — task 573

**Date:** 2026-12-07
**Host task:** kanban/in-progress/573-analyzer-a-guid-named-as-an-id-must-be-a-typed-id/
**Diff scope:** branch `task/573-analyzer-a-guid-named-as-an-id-must-be-a-typed-id` vs `master` (18 commits, 358 files, +3024/−2045)
**Plan / brief:** TWA0056 requires a Guid named as an id to be a `[TypedId]` or `[ExternalId(reason)]`, and this change brings the tree under that rule
**Effort:** 3 (general only)
**Reviewer roster:** general
**Session IDs:** grok `a5d939cb-2de9-4168-ade8-b7ba1ba53185` (ganda session 3245269)

## Budget (by-diff)

- Lines changed: 5069
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
- Screenshot evidence is judged as a product page (title against the content, placement, and copy), and `merged.md` names each file viewed
