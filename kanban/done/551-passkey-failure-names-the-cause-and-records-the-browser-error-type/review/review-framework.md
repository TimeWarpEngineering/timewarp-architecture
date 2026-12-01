# Review framework

## Budget (by-diff)

- Lines changed: 1876
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Review framework — task 551

**Date:** 2026-12-01
**Host task:** kanban/in-progress/551-passkey-failure-names-the-cause-and-records-the-browser-error-type/
**Diff scope:** branch `task/551-passkey-failure-names-the-cause-and-records-the` vs merge-base with `master` (commits 2269cc0f3, 2ef7c741f; 19 files, +1478 / -398)
**Plan / brief:** task.md `## Goal (implementer restatement)` and `## Requirements`: typed WebAuthn ceremony result from `web-authn.ts`, `PasskeyCeremonyFailure` OneOf branch through `WebAuthnJsModule` / `PasskeyCeremonyClient`, one shared name→notification mapping, span tag + one warning log, tests, `/Login` evidence screenshot
**Effort:** 3 (by-diff budget); roster axes: general
**Reviewer roster:** general
**Session IDs:** reviewer-claude (claude-opus-5-5), session id not exposed in print mode

### Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
