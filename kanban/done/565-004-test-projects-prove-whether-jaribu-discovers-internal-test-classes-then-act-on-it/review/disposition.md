# Disposition — task 565-004

**Date:** 2026-12-03
**Outcome:** clean
**Rounds:** 2
**Final open count:** 0

## Summary

Round 1 (general) raised one bug, M1: the record did not have per-project before → after test counts. The fix pass (`1b56a3d4c`) added a table for all 22 fast and integration projects, taken from CI run 46926059053 and from this worktree, and every row matches. It also recorded the Playwright project's 51 discovered tests and its one failure, which was already there at the base. Round 2 confirmed the table's before source and the pre-existing failure with read-only git and found nothing new. M1 is fixed.

## Exception log (if accepted-exceptions)

None.

## Escalations

- None.
