# Review framework — task 590

**Date:** 2026-12-10
**Host task:** kanban/in-progress/590-report-unlisted-projects-from-muundo-conformance/
**Diff scope:** branch `task/590-move-the-muundo-conformance-pin-to-1-0-0-beta-5` vs merge-base `196cc1058` (`master`). Product change is `tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs`. The rest of the branch diff is the task kitchen (rename, move to in-progress, Results). The branch is 2 commits behind `master`; those commits only land this kanban folder.
**Plan / brief:** `task.md` Requirements and Goal (implementer restatement). Print `ConformanceCheckResult.UnlistedProjects`, record a keep-out or add-to-slnx decision for each, and set `UnlistedProjectsAreErrors` only if Muundo can exclude the known projects. Pin stays `TimeWarp.Muundo.Conformance` 1.0.0-beta.6.
**Effort:** 2 (general only)
**Reviewer roster:** general
**Session IDs:** implementer-claude session 5a932cd5-5056-487c-a57c-5a116104104f (2026-12-10). Review oracle: grok (xAI, Grok 4.7), this walk, 2026-12-10.

## Budget (by-diff)

- Lines changed: 201
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
