# Review framework

## Budget (by-diff)

- Lines changed: 428
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

# Review framework — task 575-002

**Date:** 2026-12-09
**Host task:** kanban/in-progress/575-002-dns-aid-and-dnssec-deployment-guide-and-arch-timewarp-work-operator-runbook/
**Diff scope:** branch `task/575-002-dns-aid-and-dnssec-deployment-guide-and-arch` vs merge-base `701f26839` (3 commits ahead of that base; `master` is 1 commit ahead with an unrelated land). Product delta: `skills/tw-deploy/SKILL.md`, `skills/tw-deploy/references/dns-aid-and-dnssec.md`, and `runbook-dns-aid.md` in this folder. The task file moved from `kanban/to-do/` to `kanban/in-progress/`.
**Plan / brief:** DNS-AID and DNSSEC operator guide in `skills/tw-deploy/`, plus a copy-paste runbook for `arch.timewarp.work` on `timewarp.work` (grey cloud, no `_mcp` until 575-006).
**Effort:** 2 (general only; roster axes: general)
**Reviewer roster:** general
**Session IDs:** grok session `01a256a6-190d-7a71-b40d-204a76c5ca7a` (review oracle, 2026-12-09). Implementer session `b7cd132b-37aa-4b0c-9cc9-0eff7810e215` is on `task.md`.

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
