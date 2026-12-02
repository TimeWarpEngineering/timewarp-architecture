# Review framework — task 557

**Date:** 2026-12-02
**Host task:** kanban/in-progress/557-footer-is-a-navigation-placement/
**Diff scope:** branch `task/557-footer-is-a-navigation-placement`, commits after `020514879` (merge of PR #735, task 556): `d146d3c5f`, `5bfd5dffa`, `35802f5a8`, `7618c962d`
**Plan / brief:** task.md `## Goal (implementer restatement)` and `## Requirements`: `NavPlacement.Footer` / `NavGroup.Footer`, registry-driven shell footer `RouteLink` row, Feedback in footer and account menu, wrap at 360px, Design regions and `tw-blazor-layout` updated
**Effort:** 2 (general only, per by-diff budget below)
**Reviewer roster:** general
**Session IDs:** review oracle (Claude Code, claude-opus-5-5), session id not exposed in print mode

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

## Budget (by-diff)

- Lines changed: 620
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)
