# Review framework — task 621

**Date:** 2026-12-16
**Host task:** kanban/in-progress/621-platform-pins-read-one-version-property-and-the-template-pack-stamps-the-literal/
**Diff scope:** branch `task/621-platform-pins-read-one-version-property-and-the` vs merge-base `0514f437ca2645eb1ecabfffba386f9c0c090bcf` (4 commits, 19 files, 769 lines). Includes audit commit `7a3285c98`.
**Plan / brief:** `task.md`. One `<Version>` line in `source/Directory.Build.props` feeds the 11 platform pins. The template pack stamps literals into the generated app. The pin check covers both shapes.
**Effort:** 2 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle, grok, 2026-12-16. Implementer session recorded in `work.md` (`0a1b1412-29da-4455-9bfa-d1155f0a667a`).

## Budget (by-diff)

- Lines changed: 199
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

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

**Date:** 2026-12-16
**Diff scope:** product delta `8a87e3a1c..c788d2802` (fix of M1). `source/Directory.Build.props`, `tools/dev-cli/services/template-smoke/platform-pin-rules.cs`, `tools/dev-cli/services/template-smoke/template-smoke-platform-pins.cs`, `tools/dev-cli/services/template-smoke/template-smoke-runner.cs`, `tests/tools/dev-cli-tests/platform-pin-rules-tests.cs`.
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle, grok, round 2, 2026-12-16

The by-diff budget above is this round (199 lines, effort 1, turn cap 80). The header scope and effort are round 1.
