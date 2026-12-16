# Review framework — task 620

**Date:** 2026-12-16
**Host task:** kanban/in-progress/620-scope-ask-answers-to-this-app-unless-the-person-brings-their-own-key/
**Diff scope:** branch `task/620-scope-ask-answers-to-this-app-unless-the-person` vs `master` (7 commits, 48 files, +3605/−33). Untracked kitchen review files are this round, not product changes.
**Plan / brief:** `task.md` — scope Ask on a host or site key to this app unless the turn uses the person's own key. `work.md` `## Goal (implementer restatement)` matches that brief (the `AssistantScopeMode` property name is a recorded spec correction for TWA0023, not a misread).
**Effort:** 3 (by-diff, 3638 lines). Roster axis is general only.
**Reviewer roster:** general
**Session IDs:** review oracle, this session. Implementer sessions are in `work.md` `## Session`.

## Budget (by-diff)

- Lines changed: 3638
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
