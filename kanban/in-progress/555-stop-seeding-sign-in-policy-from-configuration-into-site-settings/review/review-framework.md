# Review framework — task 555

**Date:** 2026-12-06
**Host task:** kanban/in-progress/555-stop-seeding-sign-in-policy-from-configuration-into-site-settings/
**Diff scope:** branch `task/555-stop-seeding-sign-in-policy-from-configuration` vs merge-base `a6ca24ff30d83150bf7a571d6754d7c1435ee0c8` (master). 100 files, +1565 / −2195. Product commits `8b9efc9f1` and `361aed999`, plus the kanban land commit.
**Plan / brief:** Stop copying sign-in policy from configuration into the site settings row. Configuration wires Microsoft 365; the administrator's choices live only on the site settings row.
**Effort:** 3 (by-diff, 3760 lines)
**Reviewer roster:** general
**Session IDs:** grok `f6b612f1-4296-4702-9c4f-6c8889fa0b49` (2026-12-06)

## Budget (by-diff)

- Lines changed: 3760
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
- Judge listed evidence screenshots as product pages (title, placement, copy), and name each viewed file under `## Evidence` in `merged.md`
