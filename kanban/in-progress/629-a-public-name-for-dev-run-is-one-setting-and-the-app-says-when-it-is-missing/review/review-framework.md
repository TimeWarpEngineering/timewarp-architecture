# Review framework — task 629

**Date:** 2026-12-17
**Host task:** kanban/in-progress/629-a-public-name-for-dev-run-is-one-setting-and-the-app-says-when-it-is-missing/
**Diff scope:** branch `task/629-a-public-name-for-dev-run-is-one-setting-and-the` vs `master` (3 commits, 1339 lines). Untracked kitchen files under `review/` are this review, not the product diff.
**Plan / brief:** `task.md` — one `Ingress:PublicUrl` setting allows passkeys at that host in run mode; a refused ceremony explains itself; Admin → Setup shows a not-dismissable row; the readme and `dev run` tell the operator how; Linux Chromium dashboard trust is fixed or the commands are printed; tests cover the three behaviours; version stays the unpublished `2.0.0-beta.42`.
**Effort:** 3 (by-diff). Roster axes from the host budget: general only.
**Reviewer roster:** general
**Session IDs:** implementer session `322499cc-2bf9-45de-9de6-8deb5b39e2fb` (claude). Review oracle: Grok, 2026-12-17.

## Budget (by-diff)

- Lines changed: 333
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2

**Date:** 2026-12-17
**Diff scope:** product delta since round 1, commit `910a8c348` (M1–M5) and the kitchen line in `0dd9ced16`. Seven product files. The unstaged budget edit in this file is the host's by-diff note for this round.
**Effort:** 2 (by-diff). Roster: general.
**Reviewer:** general
**Session:** Grok review oracle, 2026-12-17.
