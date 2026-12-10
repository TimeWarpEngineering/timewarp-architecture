# Review framework

## Budget (by-diff)

- Lines changed: 478
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope (task 578)

**Date:** 2026-12-10
**Host task:** kanban/in-progress/578-support-custom-profile-avatar-upload-with-shared-validation-and-ai-prompt/
**Diff scope:** branch `task/578-support-custom-profile-avatar-upload-with-shared` vs `master` (merge base), commits 201b126e6 and 60faad0c1
**Plan / brief:** task.md Requirements 1–4 and `## Goal (implementer restatement)`: shared PNG/JPEG/WebP header checker and prompt in web-contracts, PUT/GET/DELETE `api/users/current/profile/avatar`, in-memory and Postgres avatar stores, ProfileState upload/delete/copy actions, `/Profile` UI
**Effort:** 3 (roster axis: general)
**Reviewer roster:** general
**Session IDs:** review oracle, Claude Code (claude-opus-5-5), headless ganda task work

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

**Date:** 2026-12-10
**Diff scope:** fix commit f324b6036 (review round 1 M1, M2, M3) on top of round 1's scope
**Effort:** 2 (by-diff budget above), roster general
**Session IDs:** review oracle round 2, Claude Code (claude-opus-5-5), headless ganda task work
