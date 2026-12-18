# Disposition — task 636-003

**Date:** 2026-12-18
**Outcome:** accepted-exceptions
**Rounds:** 3
**Final open count:** 0

## Summary

AgentHumanLink's structure and EF mapping now come from a Ramani class model. The behavior
partial is still hand-written, and the recorded tests and EF pending-model check show the
schema did not change. Round 1 raised M1: the three creation values lost get-only
immutability. Round 2 confirmed the Design-region fix and raised M2: the follow-up card
636-007 was an empty template. Round 3 confirmed that the 636-007 spec is published on master.
It also raised nit M3, the card's missing `## Parent` heading, which is wontfix on this id.

## Exception log

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M3 | nit | The 636-007 card is held by a separate claim (session 893309) and is not on this branch, so a 636-003 fix pass cannot edit it. The child id already names parent 636. The launcher's resume note in `task.md` says M2 needs no further change here. Add the heading the next time that card is edited. | review oracle round 3, following the launcher's resume note |

## Escalations

- 2026-12-18: the launcher (session 8617ceed) published the 636-007 spec from this task's
  `work.md` to master and recorded M2 as resolved in `task.md`.
