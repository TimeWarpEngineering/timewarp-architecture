# Disposition — task 612

**Date:** 2026-12-14
**Outcome:** clean
**Rounds:** 1
**Final open count:** 0

## Summary

Round 1 (effort 2, roster general) raised no findings. The template generator writes a one-offer `x-payment-info` in the draft-01 shorthand and keeps `{offers: [...]}` when an operation has two or more methods, moves payable paths first, and emits `x-service-info` from `MppDiscoveryOptions` when categories are set. The recorded build and targeted tests cover that shape. The restatement leaves cause 2 (the scanner's method list has no `evm`) out of its acceptance list. That misread is under `## Learnings` and is not an open finding.

## Exception log (if accepted-exceptions)

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| — | — | none | — |

## Escalations

- none
