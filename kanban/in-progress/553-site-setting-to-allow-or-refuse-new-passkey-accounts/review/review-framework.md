# Review framework

## Budget (by-diff)

- Lines changed: 178
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-12-02
**Host task:** kanban/in-progress/553-site-setting-to-allow-or-refuse-new-passkey-accounts/
**Diff scope:** branch `task/553-site-setting-to-allow-or-refuse-new-passkey` vs `master` (`git diff master...HEAD`, commits 8b9200885 and 66c6fcd66; the branch is 13 kanban-only commits behind master, none touching product files)
**Plan / brief:** task.md Requirements and `## Goal (implementer restatement)`: `AllowNewPasskeyAccounts` site setting, admin checkbox, 403 "Registration closed" on new-account start and complete, sign-in-methods flag, login page hides Create account, identity package bump to 2.0.0-beta.35
**Effort:** 3 (by-diff budget); roster axis general only
**Reviewer roster:** general (review oracle, claude-opus-5-5)
**Session IDs:** review oracle session not exposed to the agent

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

## Round 2 scope

- **Date:** 2026-12-02
- **Diff scope:** round-1 fix delta, `git diff 1f27b34d8 34850e4d9` (commit 34850e4d9), plus the fix-pass record in `task.md`
- **Effort:** 1 (by-diff budget above); roster general (review oracle, claude-opus-5-5)
- **Session IDs:** review oracle session not exposed to the agent
