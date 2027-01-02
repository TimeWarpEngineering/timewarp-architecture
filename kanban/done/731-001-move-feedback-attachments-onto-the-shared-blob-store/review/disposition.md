# Disposition: task 731-001

**Date:** 2027-01-02
**Outcome:** accepted-exceptions
**Rounds:** 2
**Final open count:** 0

## Summary

Round 1 raised M1 through M9. The fix pass in 8dfd5fc02 resolved all nine, checked in round 2 by
reading the delta and the recorded results. Round 2 added two nits that do not hold the walk.

## Exception log

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M10 | nit | Constructed trigger. An Azure host that upgrades and changes provider in the same release has no recorded marker, so startup accepts the new store. No Azure connection string was found in the org repos' checked-in configuration. `tw-deploy` and the guide tell operators to upgrade on the original store first. | reviewer |
| M11 | nit | The startup marker insert runs outside the retry strategy. The window is the moment between the retried site settings seed and this insert, the statement is idempotent, and a restart recovers. | reviewer |

## Escalations

None.
