# Review framework — task 595

**Date:** 2026-12-11
**Host task:** kanban/in-progress/595-add-a-thin-dev-tools-host-to-the-template/
**Diff scope:** branch `task/595-add-a-thin-dev-tools-host-to-the-template` vs `master` (product diff plus this kitchen). Round 1 reviewed the host and AppHost wiring. Round 2 re-reads that diff and the CI-fix delta: `WebDevToolsHost` in the Muundo package model after `ci (fast)` refused an unbound `dev-tools-host` project. Review reads the diff and the recorded `## Results`. Gates were not re-run.
**Plan / brief:** Thin app-owned DevTools host under `source/container-apps/web/projects/dev-tools-host`, composed with the built-in About plugin only, added by the AppHost in run mode as `timewarp-dev-tools` beside the packaged State inspector. The conformance model binds that project as `WebDevToolsHost` under `Web`.
**Effort:** 2
**Reviewer roster:** general
**Session IDs:** round 1 review oracle grok session 01a263d9-1d54-70d2-bebc-5b4ed48ab218 (2026-12-11). Round 2 review oracle grok session 01a263f2-2976-70a0-bef2-2127b6247971 (2026-12-11). Implementer sessions are on `task.md`.

## Budget (by-diff)

- Lines changed: 469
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
