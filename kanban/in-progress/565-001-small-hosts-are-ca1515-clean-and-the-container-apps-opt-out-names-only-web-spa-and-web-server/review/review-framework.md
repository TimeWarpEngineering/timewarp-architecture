# Review framework

## Budget (by-diff)

- Lines changed: 250
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-12-03
**Host task:** kanban/in-progress/565-001-small-hosts-are-ca1515-clean-and-the-container-apps-opt-out-names-only-web-spa-and-web-server/
**Diff scope:** branch `task/565-001-small-hosts-are-ca1515-clean-and-the-container` vs `master` (commits 04dd4efab, d5cdc9c04; kanban landing commits excluded from product review)
**Plan / brief:** task.md `## Description` and `## Goal (implementer restatement)`
**Effort:** 2 (by-diff budget)
**Reviewer roster:** general
**Session IDs:** review oracle claude-opus-5-5 (headless print mode, round 1)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
