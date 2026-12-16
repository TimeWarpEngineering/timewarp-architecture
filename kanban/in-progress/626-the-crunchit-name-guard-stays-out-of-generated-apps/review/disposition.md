# Disposition — task 626

**Date:** 2026-12-17
**Outcome:** accepted-exceptions
**Rounds:** 2
**Final open count:** 0

## Summary

Round 1 raised M1 (suggestion): the shipping-source scan skipped `tools/dev-cli`. The fix pass replaced the hand-kept root list with a scan driven by the unconditional excludes in `.template.config/template.json`, and round 2 verified M1 fixed. Round 2 raised M2 (nit): the walked set is a conservative superset of what the template pack ships, while the Purpose calls it exact. M2 was accepted as wontfix. The scan cannot miss a shipped file, and the recorded run passes.

## Exception log (if accepted-exceptions)

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M2 | nit | The superset only adds possible false failures on non-shipping files (`evals/`, `goldens/ingress`, one `kanban/done` research script). It never misses a shipped file. Intersecting with the pack csproj adds a second parser to keep in sync. Revisit only if a non-shipping file trips the test. | review oracle (round 2) |

## Escalations

- None.
