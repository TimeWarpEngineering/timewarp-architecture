# Review framework — task 589

**Date:** 2026-12-09
**Host task:** kanban/in-progress/589-declare-a-package-model-and-check-dependencies-with-muundo-conformance/
**Diff scope:** branch `task/589-declare-a-package-model-and-check-dependencies` vs `master` (three-dot: 878 insertions, 72 deletions, 14 files). The worktree is dirty only for untracked `review/` files.
**Plan / brief:** `task.md` Description, Requirements, and Goal (implementer restatement). One monorepo-only test project pins TimeWarp.Muundo.Conformance 1.0.0-beta.3, declares a Ramani package model of `timewarp-architecture.slnx`, and runs `SolutionConformance.Check`.
**Effort:** 3 (by-diff, 950 lines changed)
**Reviewer roster:** general
**Session IDs:** review oracle grok `01a25a48-1d7c-7623-abcc-75519a20853d`

## Budget (by-diff)

- Lines changed: 950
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
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, a full test run, or an audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
