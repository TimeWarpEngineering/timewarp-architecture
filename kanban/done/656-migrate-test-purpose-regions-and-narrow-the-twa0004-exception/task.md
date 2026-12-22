# Migrate test Purpose regions and narrow the TWA0004 exception

## Description

Tests/Directory.Build.props disables TWA0004 because Purpose regions were not yet adopted in test files. Finish the test migration so this broad exception no longer hides omissions.

## Propagation

likely

## Checklist

- [x] Identify maintained tests and runfiles affected by the broad exception and add useful Purpose regions following the shipped guidance.
- [x] Keep generated tests under their existing treatment and preserve justified Jaribu conventions such as underscored test names.
- [x] Remove or tightly narrow the blanket TWA0004 exception. Confirm targeted test lanes, dev build, and audit with the stricter scope.

## Session

- Created: 01a29d80-08d3-7292-b175-c43a4f8573ff (2026-12-22)

## Notes

Avoid duplicating reusable test rationale across every file, and leave unrelated test exemption cleanup to its owning task.
