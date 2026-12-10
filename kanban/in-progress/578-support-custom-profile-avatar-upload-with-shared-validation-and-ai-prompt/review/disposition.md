# Disposition — task 578

**Date:** 2026-12-10
**Outcome:** accepted-exceptions
**Rounds:** 2
**Final open count:** 0

## Summary

Round 1 raised three suggestions and two nits against the avatar upload change. The fix pass
(f324b6036) fixed the three suggestions: the picture has its own "Profile picture" heading, every
refusal message builds its size and format text from the rule constants, and the tests cover 403,
the Kestrel-size 413, and the page avatar src. Round 2 verified those fixes and found nothing new.
The two nits stay wontfix.

## Exception log (if accepted-exceptions)

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M4 | nit | Page and action both run the checker; the result is correct and matches the `FeedbackListPage` file-pick pattern | review oracle |
| M5 | nit | "Copied" label stays for the session; cosmetic, copy still works | review oracle |

## Escalations

- None.
