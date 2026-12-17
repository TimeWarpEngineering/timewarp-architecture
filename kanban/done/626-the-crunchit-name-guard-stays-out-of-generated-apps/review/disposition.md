# Disposition — task 626

**Date:** 2026-12-17
**Outcome:** accepted-exceptions
**Rounds:** 3
**Final open count:** 0

## Summary

Round 1 raised M1 (suggestion): the shipping-source scan skipped `tools/dev-cli`. The fix pass replaced the hand-kept root list with a scan driven by the unconditional excludes in `.template.config/template.json`. Round 2 verified M1 fixed. Round 2 also raised M2 (nit): the walked set is a conservative superset of what the template pack ships, while the Purpose calls it exact. M2 was accepted as wontfix. After that, PR CI `template-smoke` failed with IDE2000: stripping the helper region left two blank lines in the generated fixture. Fix-3 removed the extra blank line and added a probe assertion against the pattern. Round 3 verified the fix and raised M3 (nit): no `template-smoke` run is recorded after fix-3. M3 was accepted as wontfix because PR CI runs that gate and the host `ci` node blocks the merge on it.

## Exception log (if accepted-exceptions)

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M2 | nit | The superset only adds possible false failures on non-shipping files (`evals/`, `goldens/ingress`, one `kanban/done` research script). It never misses a shipped file. Intersecting with the pack csproj adds a second parser to keep in sync. Revisit only if a non-shipping file trips the test. | review oracle (round 2) |
| M3 | nit | The only error in the failed run was the IDE2000 this fix removes, and the probe now guards that pattern. PR CI re-runs `template-smoke` on head `ab1634f5f`, and the host `ci` node gates the merge. | review oracle (round 3) |

## Escalations

- None.
