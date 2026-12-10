# Review framework — task 585

**Date:** 2026-12-10
**Host task:** kanban/in-progress/585-time-warp-domain-profile-with-domain-and-ef-mapping-generators-on-a-throwaway-model/
**Diff scope:** branch `task/585-time-warp-domain-profile-with-domain-and-ef` vs `master` (3 commits, 32 files, 2423 insertions / 61 deletions). Kitchen `review/` is untracked and is this review.
**Plan / brief:** Task 585 card plus task 580 `rfc/rfc.md` (Steven's resolution 2026-12-09 and fold-in item 5) and `rfc/role-generated-output-sketch.md`. Throwaway Widgets/Gadgets models, not Role.
**Effort:** 3
**Reviewer roster:** general
**Session IDs:** implementer-claude session 7b1a884e-a474-4ff7-8ef3-5f0f23d0fa6c (2026-12-10). Reviewer: grok review oracle (2026-12-10).

## Budget (by-diff)

- Lines changed: 2703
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
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2

**Date:** 2026-12-10
**Diff scope:** branch `task/585-time-warp-domain-profile-with-domain-and-ef` vs `master`, including `7e02fb322` (typed-id shared-framework references, foundation-domain compiled from source) after round 1. Re-read the generators, goldens, profile, tests, and the `## Results` record. Gates were not re-run.
**Reviewer:** grok review oracle, effort 3, roster general.
