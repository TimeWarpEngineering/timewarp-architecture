# Review framework

## Budget (by-diff)

- Lines changed: 15786
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

# Review framework — task 576

**Date:** 2026-12-08
**Host task:** kanban/in-progress/576-update-aspire-to-17-0-1-and-remove-stale-static-aspire-skill-copies/
**Diff scope:** branch `task/576-update-aspire-to-17-0-1-and-remove-stale-static` vs `master` (`git diff master...HEAD`), commits `6b8ea0ef3` (product) and `a6ca0437e` (kitchen)
**Plan / brief:** Aspire 17.0.0 → 17.0.1 (`<AspireVersion>`, the EF preview pin), keep-or-drop check on `UnshareEnvironmentCallbacks`, refresh the `ASPIRECOMPUTE003` comments, delete the 14 vendored Aspire 13.6.1 skill directories
**Effort:** 3 (by-diff budget; 15786 lines changed, of which 15700 are the skill-directory deletions)
**Reviewer roster:** general
**Session IDs:** review oracle claude `aa4af91e-bb10-4c6b-8e98-23f91a343a89` (model claude-fable-5-2)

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
