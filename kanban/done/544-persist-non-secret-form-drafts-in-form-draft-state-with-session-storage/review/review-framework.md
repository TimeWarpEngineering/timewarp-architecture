# Review framework

## Budget (by-diff)

- Lines changed: 2711
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Framework (review oracle, round 1)

- **Date:** 2026-11-30
- **Host task:** kanban/in-progress/544-persist-non-secret-form-drafts-in-form-draft-state-with-session-storage/
- **Diff scope:** branch `task/544-persist-non-secret-form-drafts-in-form-draft-state` vs `master` (merge base), 29 files
- **Plan / brief:** task.md `## Goal (implementer restatement)` and `## Description` (RFC 541 decision 3, SessionStorage drafts)
- **Effort:** 3 (by-diff budget); roster axes: general
- **Reviewer roster:** general (review oracle, Claude Opus 5.5)
- **Session IDs:** review oracle session not exposed to the oracle

### Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit. Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` / `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2

- **Date:** 2026-11-30
- **Diff scope:** delta since round 1, `94b770496..cbc9eb4a4` (fix `1223d6cce`, evidence `cbc9eb4a4`)
- **Effort:** 3 (by-diff budget, 995 lines); roster axes: general
- **Reviewer roster:** general (review oracle, Claude Opus 5.5)
- **Ground rules:** as above; round 1 is frozen

## Round 3

- **Date:** 2026-11-30
- **Diff scope:** delta since round 2, `cbc9eb4a4..5b6c416e9` (fix and evidence recapture in `5b6c416e9`)
- **Effort:** 2 (by-diff budget, 513 lines); roster axes: general
- **Reviewer roster:** general (review oracle, Claude Opus 5.5)
- **Ground rules:** as above; rounds 1 and 2 are frozen

## Round 4

- **Date:** 2026-11-30
- **Diff scope:** full product diff against the merge base with `master`. The delta since round 3 (`5b6c416e9..df5cf4cfd`) is kitchen files only.
- **Effort:** 3 (by-diff budget, 2711 lines); roster axes: general
- **Reviewer roster:** general (review oracle, Claude Opus 5.5)
- **Ground rules:** as above; rounds 1 to 3 are frozen
