# Review framework — task 564

**Date:** 2026-12-05
**Host task:** kanban/in-progress/564-template-smoke-uses-a-per-run-package-cache-so-concurrent-smokes-do-not-collide/
**Diff scope:** branch `task/564-template-smoke-uses-a-per-run-package-cache-so` vs merge-base `c0f886cd` (master). Product files: `.github/workflows/workflow.yml`, `tools/Directory.Build.props`, `tools/dev-cli/services/template-smoke/` (generation, initializer assets, packaging, runner, new package-cache helper), `tests/tools/dev-cli-tests/dev-cli-tests.csproj`, `tests/tools/dev-cli-tests/template-smoke-package-cache-tests.cs`. 427 insertions, 104 deletions.
**Plan / brief:** `dev template-smoke` restores `2.0.0-smoke` into `artifacts/template-smoke/nuget-packages` for that worktree, with the user cache as a read-only fallback, so two smokes do not share `~/.nuget/packages/*/2.0.0-smoke`. Task.md Goal is the brief.
**Effort:** 2 (general only; host budget roster is general)
**Reviewer roster:** general
**Session IDs:** round 1 general, grok session `4fffad54-a7b9-4350-adb6-aa0fc28bf7b3` (ganda session 4162579); implementer claude session `a4e2eb49-7f4c-4ca1-b3b1-c13861100856`. Round 2 general, grok session `1ff71065-3343-4633-bb52-beb5f1f1fa84` (ganda session 311949, model grok-4.7, max-turns 120); CI-fix implementer claude session `065379ea-76fe-44a0-995b-9457bce0b03c`.

## Round 2 scope

Post-round-1 product delta (`9a5ee0d40..HEAD`): `Directory.Packages.props` bumps TimeWarp.Nuru and TimeWarp.Nuru.DevCli to 4.0.0-beta.20, and the three `workflow-template-*` endpoints follow the renamed members. Smoke isolation files are unchanged. Prior round stays in `review/round-1/`.

## Budget (by-diff)

- Lines changed: 672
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
