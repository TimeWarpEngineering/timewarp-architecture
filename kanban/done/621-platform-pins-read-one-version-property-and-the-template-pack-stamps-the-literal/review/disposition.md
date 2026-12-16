# Disposition — task 621

**Date:** 2026-12-16
**Outcome:** accepted-exceptions
**Rounds:** 2
**Final open count:** 0

## Summary

Round 2 re-checked the M1 fix on the product delta since round 1. The generated app's `<Version>` comment describes the app's own version, and template-smoke rejects a generated `source/Directory.Build.props` that still names the version read. No new findings. M2 stays wontfix: the original gate log still quotes `2.0.0-beta.40` after the audit bump the task allows, and the fix pass recorded the later tree separately.

## Exception log (if accepted-exceptions)

| ID | Severity | Rationale | Decided by |
|----|----------|-----------|------------|
| M2 | nit | The pre-audit Results and How to validate stay as that run's log. The task allows the one-line audit bump to `2.0.0-beta.41`, the pins read that line, and the fix-pass gate block records build, pin-rule tests, and template-smoke on that tree. | reviewer, round 1, kept in round 2 |

## Escalations

- None.
