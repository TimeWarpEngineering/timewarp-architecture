# Review framework

## Budget (by-diff)

- Lines changed: 231
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope

**Date:** 2026-12-18
**Host task:** kanban/in-progress/636-004-port-feedback-attachment-as-a-non-root-entity/
**Diff scope:** branch `task/636-004-port-feedback-attachment-as-a-non-root-entity` vs `master`
(merge base; commits bcbdc5896 and caf8bf6bd), product paths plus the generated golden.
**Plan / brief:** `task.md`: port FeedbackAttachment to a non-root «Entity» class model, keep the
hand-written EF configuration, delete the nested `Invariants`, rename the length constants to the
generated names, commit the golden.
**Effort:** 2 (budget by diff); roster axis general only
**Reviewer roster:** general
**Session IDs:** review oracle claude (claude-opus-5-5), session id not exposed to the oracle

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
