# Review framework — task 637

## Budget (by-diff)

- Lines changed: 201
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

**Date:** 2026-12-18
**Host task:** kanban/in-progress/637-confirm-all-template-feature-choices-before-scaffolding/
**Diff scope:** branch `task/637-confirm-all-template-feature-choices-before` vs `master` (skill, eval, use-case model, diagram, and the tests that lock that model). Untracked `review/` is this round, not product.
**Plan / brief:** `task.md` — present all five template flags with includes, defaults, and dependencies; ask about now and later; confirm all five before `dotnet new timewarp-architecture`; Hello World eval that requires the five options and confirmation before generation.
**Effort:** 2 (general only)
**Reviewer roster:** general
**Session IDs:** implementer 91f0ae09-c629-49b0-aa30-97d50d3ece62 (claude). Reviewer: this review oracle (general); no separate vendor session id was issued.

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/` and the kitchen `work.md` sections this review owns
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
