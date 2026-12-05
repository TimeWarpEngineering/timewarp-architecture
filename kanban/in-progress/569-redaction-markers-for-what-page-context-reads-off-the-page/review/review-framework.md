# Review framework — task 569

**Date:** 2026-12-05
**Host task:** kanban/in-progress/569-redaction-markers-for-what-page-context-reads-off-the-page/
**Diff scope:** Round 1: branch `task/569-redaction-markers-for-what-page-context-reads-off` vs merge-base `d2561135e` (master...HEAD). Product diff is `page-surface.ts`, the four marker call sites, `tw-blazor`, the redaction Playwright tests, and the shared `MemoryProtectedSecretStore`. Round 2: fix delta since `cc610cff6` (profile status sentence, principals Email cell, redaction test probe and `/Admin/Principals` assertion, evidence for those two pages).
**Plan / brief:** Task 569. Honor `data-agent-hidden` and `data-agent-secret` in the page_context walk, mark secrets and personal data the walk reads, and document the markers for component authors. Round 2 re-checks the M1 and M2 fix.
**Effort:** 2 (host by-diff budget: round 1 was 724 lines; round 2 is 255 lines; roster general only, turn cap 120)
**Reviewer roster:** general
**Session IDs:** Implementer sessions f30bdbfd-5298-4698-accc-a3806716fa63, abc62ba7-f8df-47d3-83bc-1ff7e927064c, and fix pass 95dcb08c-1d1c-4a82-ba0a-1d556201b7d4 (claude). Review oracle: grok, Cursor, rounds 1 and 2, 2026-12-05.

## Budget (by-diff)

- Round 1 lines changed: 724
- Round 2 lines changed: 255 (fix delta)
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Round 2

Re-review the fix delta only. Carry M1 and M2. Write `review/round-2/`. Do not edit `review/round-1/`.

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
