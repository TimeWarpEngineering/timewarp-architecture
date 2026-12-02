# Review framework

## Budget (by-diff)

- Lines changed: 349
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope — task 554

**Date:** 2026-12-02
**Host task:** kanban/in-progress/554-setup-checklist-for-the-administrator-on-the-admin-authentication-page/
**Diff scope:** branch `task/554-setup-checklist-for-the-administrator-on-the-admin` vs `master` (merge base), commits c80cfdc85..fd713aedc
**Plan / brief:** task.md `## Goal (implementer restatement)` and `## Requirements`
**Effort:** 3, roster general only (by-diff budget)
**Reviewer roster:** general (review oracle, claude-opus-5-5)
**Evidence viewed:** evidence/authentication-page.png, evidence/setup-checklist-point.png

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Re-verify falsifiable claims by reading the diff and the `## Results` / `### How to validate` record
- No full build, full test run, audit, or hooks; one targeted command may check one suspected bug and is named in the finding
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2 scope

**Date:** 2026-12-02
**Diff scope:** fix delta `fd713aedc..d165e2b66` (round-1 fix pass), plus the updated `## Results` and the recaptured evidence
**Effort:** 2, roster general only (by-diff budget above)
**Reviewer:** general (review oracle, claude-opus-5-5)
**Evidence viewed:** evidence/authentication-page.png, evidence/setup-checklist-point.png
