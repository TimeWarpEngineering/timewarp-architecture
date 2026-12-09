# Disposition — task 575-003

**Date:** 2026-12-09
**Outcome:** accepted-exceptions
**Rounds:** 2
**Final open count:** 0

## Summary

Round 1 (effort 3, general) raised 2 suggestions and 3 nits and no bugs. The fix pass (c57a5bc35) fixed M1, M2, M3, and M5. Round 2 (effort 2, general) checked those fixes against the delta and found no new findings. M4 stays wontfix. Final counts: suggestion 2 fixed; nit 2 fixed, 1 wontfix; 0 open.

## Exception log

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M4 | nit | Requirement 5 explicitly lists `/.well-known/search` in `sitemap.xml`, and the scanner checks that path. Linking `?q=passkey` instead would depart from the spec. | review oracle (round 1) |

## Escalations

- None.
