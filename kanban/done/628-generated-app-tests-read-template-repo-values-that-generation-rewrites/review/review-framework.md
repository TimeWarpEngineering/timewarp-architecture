# Review framework — task 628

**Date:** 2026-12-17
**Host task:** kanban/in-progress/628-generated-app-tests-read-template-repo-values-that-generation-rewrites/
**Diff scope:** branch `task/628-generated-app-tests-read-template-repo-values-that` vs `master` (4 commits, 1392 lines). Product diff is `4800e4be6`. Kitchen commits on the branch are the task move and the results record. Untracked: this `review/` tree.
**Plan / brief:** `task.md` — generated agent skills and their index digests come from code, and `Description_Attribute_Should_Reach_The_Document` derives its OpenAPI schema key from the app's types.
**Effort:** 3 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle, this walk (general). Implementer session `2367b704-3433-44fb-af46-bc5487823ac9` (implementer-claude).

## Budget (by-diff)

- Lines changed: 1392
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
