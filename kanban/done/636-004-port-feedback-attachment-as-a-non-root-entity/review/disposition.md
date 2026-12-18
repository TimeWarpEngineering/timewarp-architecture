# Disposition — task 636-004

**Date:** 2026-12-18
**Outcome:** accepted-exceptions
**Rounds:** 1
**Final open count:** 0

## Summary

One general reviewer, effort 2. The port meets every requirement: an «Entity» partial with no
`IAggregateRoot`, the hand-written configuration kept and proven by its mapping test, `Invariants` deleted,
the length constants renamed once, the golden committed, and both link rejections proven separately. One
suggestion (M1) was raised and marked wontfix: generated attributes are privately settable where they were
get-only. That comes from the domain generator, and changing the generator is out of scope for this task.

## Exception log (if accepted-exceptions)

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M1 | suggestion | Generator-wide `private set` emission (Role has it too); fixing it is generator work outside this task; no method assigns the affected properties | review oracle |

## Escalations

- None.
