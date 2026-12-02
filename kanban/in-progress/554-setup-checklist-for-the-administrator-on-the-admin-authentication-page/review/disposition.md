# Disposition — task 554

**Date:** 2026-12-02
**Outcome:** pending (round 3 reopened the loop)
**Rounds:** 3
**Final open count:** 1 (N2 nit)

## Summary

Round 1 raised two bugs and two nits: the checklist link sent the administrator Home (M1); the Microsoft 365 rows showed while Microsoft 365 sign-in was not offered (M2); `SignInOptions` was optional with a silent default (M3); and the page CSS repeated component styles (M4). The fix pass in d165e2b66 fixed all four, and round 2 verified each one. Round 2 also raised N1, earlier gate results dropped from `## Results`, and the reviewer restored them in the kitchen. Round 2 closed `clean`.

The PR then failed CI because the action-catalog roster did not list the new action. `76ec0d559` added it, and round 3 found that fix correct. Round 3's new pass over the branch raised N2 (nit): the Mark contract's Design region says an id that is not on the checklist is ignored, but the handler returns 400 `NotOnChecklist`. N2 is open, and a fix pass on this id is requested. The outcome is written after the next round re-verifies N2. The live ledger is `review/round-3/merged.md`.

## Exception log (if accepted-exceptions)

None.

## Escalations

- None.
