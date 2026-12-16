# Disposition — task 622

**Date:** 2026-12-16
**Outcome:** accepted-exceptions
**Rounds:** 1
**Final open count:** 0

## Summary

Round 1 (general, effort 2) found no behavior defect. Generated apps take new `UserSecretsId` values, the two constants follow the web-server id, two generations differ, and the template repository keeps its own ids. M1 is a wontfix: one Design sentence says the package readme's `--id` lines are rewritten, and they are not.

## Exception log (if accepted-exceptions)

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M1 | nit | The Design clause names the package readme as generated content. The pack allow-list, the readme prose, and the smoke trees agree the readme is not generated and keeps the template id. Editing the sentence does not change the fix. | review oracle (2026-12-16) |

## Escalations

- None.
