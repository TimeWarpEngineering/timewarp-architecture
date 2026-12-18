# Review framework — task 637

## Budget (by-diff)

- Lines changed: 104
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

**Date:** 2026-12-18
**Host task:** kanban/in-progress/637-confirm-all-template-feature-choices-before-scaffolding/
**Diff scope:** round 3 re-review of the fix delta since round 2 (`caa5fe0a6`: `Repo_Should_FindEveryEvalSpec` in `tests/tools/dev-cli-tests/skill-spec-lint-tests.cs`). Round 2 scope was the fix delta since round 1 (`7ff7aeeb7`: the flag table in `skills/tw-architecture-start/SKILL.md` and `Skill_Given_.Text_Should_StateTheBootstrapFlow`). Prior rounds stay frozen.
**Plan / brief:** `task.md` — present all five template flags with includes, defaults, and dependencies; ask about now and later; confirm all five before `dotnet new timewarp-architecture`; Hello World eval that requires the five options and confirmation before generation.
**Effort:** 1 (general only). Round 1 was effort 2 on the whole branch. Rounds 2 and 3 are the by-diff budget above.
**Reviewer roster:** general
**Session IDs:** implement-fix-2 f7f3cc6e-41ee-4c40-b8af-6164425e5d5b (claude). implement-fix-3 ee43c977-91d5-465c-9af8-e6ec2bac3269 (claude). Reviewer rounds 2 and 3: this review oracle (general); no separate vendor session id was issued for either round.

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/` and the kitchen `work.md` sections this review owns
- Severity: bug | suggestion | nit — Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the `## Results` and `### How to validate` record in the kitchen `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
