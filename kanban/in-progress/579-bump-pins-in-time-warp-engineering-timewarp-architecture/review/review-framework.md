# Review framework — task 579

**Date:** 2026-12-07
**Host task:** kanban/in-progress/579-bump-pins-in-time-warp-engineering-timewarp-architecture/
**Diff scope:** branch `task/579-bump-pins-in-time-warp-engineering-timewarp` vs `master` (product: `Directory.Packages.props`, `source/Directory.Build.props`, `timewarp-templates/Directory.Build.props`). Ahead 5, behind 2; the two missing master commits only land this task's kitchen.
**Plan / brief:** Move the wave's central pins to the released versions and set `<Version>` to `2.0.0-beta.37`.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** implementer-claude session 5631f393-6ded-4898-a15d-fbfc986e75f2; reviewer grok session 74ee02d2-2c52-4be3-93a8-31dde278fd01 (ganda session 2747736)

## Budget (by-diff)

- Lines changed: 108
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
