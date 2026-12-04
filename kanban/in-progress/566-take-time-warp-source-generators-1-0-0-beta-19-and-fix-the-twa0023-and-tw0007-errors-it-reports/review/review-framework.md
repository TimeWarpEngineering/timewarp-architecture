# Review framework — task 566

**Date:** 2026-12-05
**Host task:** kanban/in-progress/566-take-time-warp-source-generators-1-0-0-beta-19-and-fix-the-twa0023-and-tw0007-errors-it-reports/
**Diff scope:** branch `task/566-take-time-warp-source-generators-1-0-0-beta-19-and` vs `master` (11 commits, 1578 files, about 78509 lines). Evidence screenshots under this task's `evidence/`.
**Plan / brief:** Take TimeWarp.SourceGenerators past 1.0.0-beta.19 (landed on 1.0.0-beta.21), drop the `package-pin-currency.hold`, and make the tree meet TWA0023, TW0007, and TWA0055 with no severity downgrade.
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** review oracle, this walk (cursor, grok). Implementer sessions are on `task.md` ## Session.

## Budget (by-diff)

- Lines changed: 158
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
- Screenshots listed for a round are judged as product pages (title against the content, placement, and copy). Round 1 names each file in `review/round-1/merged.md` ## Evidence. Round 2 names each file in `review/round-2/merged.md` ## Evidence.

## Round 2

**Date:** 2026-12-05
**Diff scope:** delta since round 1 (`3697b8e39..HEAD`). Product edits are the three M1 test fixes: `enumeration-tests.cs`, `open-api-typed-id-tests.cs`, `form-prefill-convention-tests.cs`. The kitchen records the fast and integration group runs. The same 37 screenshots are judged again; no product UI file changed in this delta.
**Effort:** 1 (general), matching the by-diff budget above (158 lines, turn cap 80)
**Session:** grok session `ed252705-f2a5-4801-bfbf-e1cc0a4af6ee` (GANDA_SESSION 1704192)
