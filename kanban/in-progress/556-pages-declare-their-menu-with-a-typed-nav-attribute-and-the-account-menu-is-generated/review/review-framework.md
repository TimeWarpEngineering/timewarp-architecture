# Review framework

## Budget (by-diff)

- Lines changed: 2904
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Scope — task 556

**Date:** 2026-12-02
**Host task:** kanban/in-progress/556-pages-declare-their-menu-with-a-typed-nav-attribute-and-the-account-menu-is-generated/
**Diff scope:** branch `task/556-pages-declare-their-menu-with-a-typed-nav` vs `master` (`git diff master...HEAD`, head `c73e2c03a`, 79 files)
**Plan / brief:** task.md `## Goal (implementer restatement)` and `## Requirements`: typed `[Nav]` / `[NavGroupIn]` / `NavPlacement`, app-owned `NavGroup` enum, TWE016–TWE020, placement-aware `PageRegistry`, generated account menu in `Profile.razor`, Design regions, `tw-blazor-layout`, evidence screenshots.
**Effort:** 3 (by-diff budget), roster general only
**Reviewer roster:** general (review oracle, Claude Opus 5.5, single pass)
**Session IDs:** review oracle round 1 — Claude Code headless, session id not exposed to the oracle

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
