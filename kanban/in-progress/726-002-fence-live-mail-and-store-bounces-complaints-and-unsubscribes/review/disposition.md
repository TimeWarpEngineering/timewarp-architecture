# Disposition — task 726-002

**Date:** 2027-01-01
**Outcome:** accepted-exceptions
**Rounds:** 4
**Final open count:** 0

## Summary

Round 4 reviewed the M11 fix, de5fa9d4e..e8cdc64e8. Both mail contracts now accept linked agents that hold `admin.access`, and the delegation test has no mail exemption. M1–M9 and M11 are fixed. M10 and one new nit, M12, are recorded as wontfix.

## Exception log

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M10 | nit | The read-only palette command is limited to administrators and changes nothing. The Mail page entry is in the same palette. It does not justify another fix pass. | round 2 reviewer |
| M12 | nit | The example list in the Design region of `authentication-scheme-names-contracts.cs` omits mail. The rule beside it says every delegable permission, and a test enforces that rule. | round 4 reviewer |

## Escalations

- None
