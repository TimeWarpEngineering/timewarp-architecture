# Review framework — task 569

**Date:** 2026-12-05
**Host task:** kanban/in-progress/569-redaction-markers-for-what-page-context-reads-off-the-page/
**Diff scope:** branch `task/569-redaction-markers-for-what-page-context-reads-off` vs merge-base `d2561135e` (master...HEAD). Product diff is `page-surface.ts`, the four marker call sites, `tw-blazor`, the redaction Playwright tests, and the shared `MemoryProtectedSecretStore`.
**Plan / brief:** Task 569. Honor `data-agent-hidden` and `data-agent-secret` in the page_context walk, mark secrets and personal data the walk reads, and document the markers for component authors.
**Effort:** 2 (host by-diff budget: 724 lines, roster general only, turn cap 120)
**Reviewer roster:** general
**Session IDs:** Implementer sessions f30bdbfd-5298-4698-accc-a3806716fa63 and abc62ba7-f8df-47d3-83bc-1ff7e927064c (claude). Review oracle: grok, this Cursor session, 2026-12-05.

## Budget (by-diff)

- Lines changed: 724
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
