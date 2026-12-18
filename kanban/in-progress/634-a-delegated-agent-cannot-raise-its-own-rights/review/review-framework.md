# Review framework — task 634

**Date:** 2026-12-18
**Host task:** kanban/in-progress/634-a-delegated-agent-cannot-raise-its-own-rights/
**Diff scope:** branch `task/634-a-delegated-agent-cannot-raise-its-own-rights` vs `master` (4 commits, 774 lines). Product files: delegation rules, `DelegatedRightsGuard`, five admin handlers, web-server registration, and `delegated-rights-guard-tests.cs`. Untracked at review start: this `review/` tree only.
**Plan / brief:** `task.md` — on a delegated request, refuse standing-rights writes that target the actor, the subject's roles, or a role the actor holds; 403 `delegated_self_escalation` before any write; one rule beside `DelegationRules`; a recurrence check for new rights-manage writes.
**Effort:** 2 (general only; Budget.ByDiff)
**Reviewer roster:** general
**Session IDs:** Grok review oracle `01a286ad-ce90-7d43-a441-3225f246ff0d`

## Budget (by-diff)

- Lines changed: 774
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
