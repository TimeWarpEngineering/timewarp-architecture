# Review framework

## Budget (by-diff)

- Lines changed: 163
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Round 1 scope

- **Date:** 2026-12-12
- **Host task:** kanban/in-progress/572-typed-id-generator-emits-the-span-and-utf-8-formatting-interfaces/
- **Diff scope:** branch `task/572-typed-id-generator-emits-the-span-and-utf-8` vs `master` (merge base), commits 8deb66bd4 and 76ce8b412
- **Reviewer roster:** general (review oracle, claude-opus-5-5)
- Ground rules: tw-implementation-review defaults. Reviewers do not re-run build, test, audit, or hooks; they read the diff and the recorded `## Results`.

## Round 2 scope

- **Date:** 2026-12-12
- **Diff scope:** fix delta since round 1: commit 7dfc03a0f (`typed-id-source-generator-tests.cs` and kitchen) and f61d536a4 (kitchen land)
- **Reviewer roster:** general (review oracle, claude-opus-5-5), effort 1, turn cap 80
- Re-verify M1 by reading the fix diff and the updated `## Results`; scan the delta for new defects. No gate re-run.
