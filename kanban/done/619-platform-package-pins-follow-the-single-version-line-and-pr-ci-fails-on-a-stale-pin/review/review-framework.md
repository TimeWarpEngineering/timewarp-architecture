# Review framework — task 619

**Date:** 2026-12-16
**Host task:** kanban/in-progress/619-platform-package-pins-follow-the-single-version-line-and-pr-ci-fails-on-a-stale-pin/
**Diff scope:** branch `task/619-platform-package-pins-follow-the-single-version` vs `master` (4 commits, `01b52e0a2`..`cf2abda2f`)
**Plan / brief:** `task.md`. The 11 platform pins stay aligned with `<Version>`, a stale pin fails before merge and is named, and both are 2.0.0-beta.40.
**Effort:** 2 (general only)
**Reviewer roster:** general
**Session IDs:** implementer session `419b9885-aea3-46ae-a2ce-f57edcf9d4a3` (recorded in `work.md`). Review oracle is Grok print mode; the prompt exposes no reviewer session id.

## Budget (by-diff)

- Lines changed: 106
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
**Diff scope:** commits after `cf2abda2f` (`b16110a87`, `f6e12cb6d`, `e4b40af00`). Kitchen only. Re-review of M1 against the re-recorded gates. Effort 1, roster general, as in Budget above.
**Session IDs:** review-2 oracle is Grok print mode; the prompt exposes no reviewer session id.
