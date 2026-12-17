# Review framework

## Budget (by-diff)

- Lines changed: 391
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Round 1 scope

**Date:** 2026-12-17
**Host task:** kanban/in-progress/626-the-crunchit-name-guard-stays-out-of-generated-apps/
**Diff scope:** branch `task/626-the-crunchit-name-guard-stays-out-of-generated` vs `master` merge base
**Plan / brief:** `task.md`; `work.md` `## Goal (implementer restatement)` and `## Results`
**Reviewer roster:** general (review oracle, claude-opus-5-5)

## Ground rules

- Reviewers are read-only on product code. They write only under `review/round-N/`.
- Severity is bug, suggestion, or nit. Status starts as open.
- Apply the `tw-review-standards` Evidence policy and Review rubric.
- Do not re-run a full build, a full test run, an audit, or the hooks. Those belong to the recorded results, the host audit node, and CI.
- Prior rounds are immutable. New work goes in `round-(N+1)/`.

## Round 3 scope

**Date:** 2026-12-17
**Diff scope:** the delta since round 2, which is commit `ab1634f5f` (fix-3 for the PR CI `template-smoke` IDE2000 failure) plus kanban edits
**Effort:** 1 (general only)
**Reviewer roster:** general (review oracle, claude-opus-5-5)
