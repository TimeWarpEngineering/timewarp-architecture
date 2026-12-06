# Review framework — task 561

**Date:** 2026-12-06
**Host task:** kanban/in-progress/561-passkey-audience-setting-anyone-existing-accounts-or-administrators-only/
**Diff scope:** branch `task/561-passkey-audience-setting-anyone-existing-accounts` vs `master` (merge-base). Commits `f7e186daa`, `d3ac13962`, `af201b50c`. 78 files, +2331/−722. Product change is the PasskeyAudience setting, its migration, server enforcement, SPA pages, and tests. Kitchen evidence and `task.md` are in the same range.
**Plan / brief:** task.md Requirements and `## Goal (implementer restatement)`: replace `AllowNewPasskeyAccounts` with `PasskeyAudience` (`Anyone`, `ExistingAccounts`, `AdministratorsOnly`) and enforce it on new-account registration, add-passkey, and passkey sign-in.
**Effort:** 3 (by-diff, 3053 lines)
**Reviewer roster:** general
**Session IDs:** review oracle, ganda task-work, grok, 2026-12-06. Implementer session `802a65cf-17a4-4991-90a5-b43194e40c02` is already on `task.md`.

## Budget (by-diff)

- Lines changed: 3186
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

## Round 2

**Date:** 2026-12-06
**Diff scope:** same branch vs `master`, plus the fix delta `ac9950500` (authentication draft test and `task.md` only). Round 1 files stay frozen.
**Session IDs:** review oracle grok, session `641c7cba-8fa6-4661-96c1-bd46183242b2`, effort 3, roster general, turn cap 200.
