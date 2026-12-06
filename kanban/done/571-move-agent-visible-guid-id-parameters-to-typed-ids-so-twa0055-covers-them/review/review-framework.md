# Review framework — task 571

**Date:** 2026-12-06
**Host task:** kanban/in-progress/571-move-agent-visible-guid-id-parameters-to-typed-ids-so-twa0055-covers-them/
**Diff scope:** branch `task/571-move-agent-visible-guid-id-parameters-to-typed-ids` vs merge-base `b3e5a216d` (13 commits, 176 files, +1532/−495). Product change, the CI palette-opt-out fix (`a972e70cf`), and task evidence screenshots.
**Plan / brief:** Move agent-visible Guid id parameters (`CredentialId`, `FeedbackItemId`, `RoleId`) onto typed ids so TWA0055 checks them. Shared `web-ids` project holds `RoleId` and `FeedbackItemId`. CredentialId stays in TimeWarp.Identity.
**Effort:** 3 (by-diff, 1836 lines). Roster axis is general only.
**Reviewer roster:** general
**Session IDs:** review oracle (grok-4.7), 2026-12-06, rounds 1 and 2. Implementer sessions are on `task.md` `## Session`.

## Round 2

Re-review after the CI fix. Prior round had no findings. Scope is the post-fix delta plus the task, the implementer restatement, the recorded `## Results`, and every screenshot under `evidence/`. Round 1 files stay as they were.

## Budget (by-diff)

- Lines changed: 2027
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
- Judge each screenshot under `evidence/` as a product page: title against the content, placement, and copy. `merged.md` names each file viewed.
