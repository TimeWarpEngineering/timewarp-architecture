# Review framework — task 409

**Date:** 2026-12-18
**Host task:** kanban/in-progress/409-a-linked-agent-acts-on-behalf-of-its-human-delegation-not-impersonation/
**Diff scope:** round 4 reviews the fix delta `9f6f03305..HEAD` (two CI test updates in `e24f55fe5`, plus the kitchen land `78fd914b2`), not the whole branch.
**Plan / brief:** `task.md` (delegation, not impersonation) and `work.md` `## Goal (implementer restatement)`
**Effort:** 1 (by-diff, about 20 lines)
**Reviewer roster:** general
**Session IDs:** review oracle (grok), print mode, 2026-12-18. Implementer session is in `work.md` `## Session`. Earlier round scopes stay in the sections below.

## Budget (by-diff)

- Lines changed: about 20 (round 4). Round 3 was 109.
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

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

## Round 3

**Date:** 2026-12-18
**Diff scope:** fix delta `3213f44d9..e0e87c28e` (review round 2 M3). Two Design-region edits: `delete-profile-avatar-contracts.cs` and `add-feedback-note-contracts.cs`. Not the whole branch.
**Effort:** 1 (by-diff, 109 lines). Roster: general. Turn cap 80.
**Session:** review oracle (grok), print mode, 2026-12-18.

## Round 4

**Date:** 2026-12-18
**Diff scope:** fix delta `9f6f03305..HEAD`. `agent-link-onboarding-prompt-tests.cs` skips null serialized command members. `open-api-operation-security-tests.cs` uses the approve-link route as the cookie-only example. `work.md` records the CI causes and the gate results. Not the whole branch.
**Effort:** 1 (by-diff, about 20 lines). Roster: general. Turn cap 80.
**Session:** review oracle (grok), print mode, 2026-12-18.
