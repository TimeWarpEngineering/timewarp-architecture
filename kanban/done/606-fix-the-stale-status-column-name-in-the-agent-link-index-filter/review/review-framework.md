# Review framework — task 606

**Date:** 2026-12-12
**Host task:** kanban/in-progress/606-fix-the-stale-status-column-name-in-the-agent-link-index-filter/
**Diff scope:** branch `task/606-fix-the-stale-status-column-name-in-the-agent-link` against merge-base with `master`. Product commit `adc422487` (`fix(agent-links): name AgentHumanLinkStatus in the open-link index filter`). Files: `agent-human-link-entity-type-configuration-infrastructure.cs`, migration `20261212120000_FixAgentHumanLinkOpenIndexFilter` plus its Designer, `PostgresDbContextModelSnapshot.cs`, `agent-human-link-open-index-tests.cs`, and this task's `task.md`.
**Plan / brief:** Task 606. The open-link unique index filter still named `"Status"` after migration `20261204125937_RenameTypeStemColumns` renamed the column to `AgentHumanLinkStatus`. Fix the model filter, add a migration when the snapshot changes, and test the filtered unique index.
**Effort:** 3 (host by-diff budget). Roster axes: general only.
**Reviewer roster:** general
**Session IDs:** review oracle grok 4.7, 2026-12-12. The launch prompt did not supply a vendor session id. Implementer session is on `task.md`.

## Budget (by-diff)

- Lines changed: 914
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
