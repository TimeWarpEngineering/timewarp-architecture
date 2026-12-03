# Round 2 — general
**Date:** 2026-12-03
**Scope reviewed:** fix delta `99fd21b4c..1b56a3d4c` (kanban kitchen only: `task.md` Goal restatement, `## Notes` per-project counts, `## Results`, `### How to validate`, `## Session`). No product file changed since round 1.

## Summary

The fix pass answers M1 with a per-project before → after table for the 22 projects in the `ci (fast)` and `ci (integration)` groups. Before totals come from master CI run 46926059053 (`230526ce4`). After totals come from this worktree. Every row matches, including the runfile aggregators `web-jaribu-tests` 518 → 518 and `api-jaribu-tests` 9 → 9. `web-spa-playwright-tests` is outside those jobs. Its local run discovered 51 tests, and the record explains why 51 is every test. The one failure is a guard test that was already failing at the base. The fix-pass gates are recorded with exit codes.

## Checks made (read-only git)

- `230526ce4` is an ancestor of the branch base `bd69dd9f4` (`git merge-base --is-ancestor`).
- `git diff --name-only 230526ce4 bd69dd9f4 -- tests/ '*-tests.cs'` lists one file: `tests/common/timewarp-testing/in-proc-test-ports.cs`. Its diff adds two comment lines. It is the shared library, not a test class, so the before totals still apply to the branch base. The Notes sentence "No test `.cs` file changed" is a little too broad, but the one change is a comment and does not affect any count. This is an observation, not a finding.
- The failing guard `Not_Reference_Kanban_As_A_Path` is in `tests/container-apps/web/web-spa-playwright-tests/screenshot-path-guard-tests.cs` at `bd69dd9f4`. The `"kanban/..."` literals it flags are in `green-key-tests.cs` and `workflow-path-classes-tests.cs` at `bd69dd9f4` (`git grep`). The failure was there before this branch.
- Project count: fast 15 + integration 8 = 23 groups, and the table has 22 rows. Notes say the fast run includes `timewarp-testing` with no tests, which accounts for the 23rd entry.

## Goal restatement check

The fix pass rewrote `## Goal (implementer restatement)`. It still matches the task: check discovery on both shapes, then either make types internal and remove the silence or keep one honest opt-out, keep methods `public static`, keep `timewarp-testing` public, no `InternalsVisibleTo`, 0 warnings. It adds the count comparison, which is checklist item 3. It does not mention the `.editorconfig` co-located section or the suppression baseline, which round 1 confirmed were done. That is a shorter restatement, not a misread. For Playwright the restatement says to name the CI job that reports its count. The record says the nightly run failed before reporting a count, then argues from structure (51 = every parameterless `public static Task` on a registered class, and the playwright diff only changes visibility). The restatement allows that substitute ("any suite that cannot run here"), and the argument holds.

## Issues

None. M1 is fixed.

## Evidence

- Viewed `evidence/page-registry-tests.png` again; see `merged.md`.
