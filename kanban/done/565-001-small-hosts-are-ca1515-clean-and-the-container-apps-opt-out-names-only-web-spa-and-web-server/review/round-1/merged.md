# Round 1 — merged findings
**Date:** 2026-12-03
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: .editorconfig:429 (`[source/container-apps/**/*-tests.cs]`), with
  kanban/to-do/565-004-test-projects-prove-whether-jaribu-discovers-internal-test-classes-then-act-on-it/task.md
- Description: The new co-located runfile CA1515 opt-out names task 565-004, but the 565-004 card
  only tells its worker to resolve the `tests/Directory.Build.props` opt-out. A worker following
  the card can close 565-004 and leave this path-wide silence under `source/container-apps`
  behind. The card and the code must agree.
- Suggestion: In this PR, add one line to the 565-004 card's `### What`: the co-located runfile
  shape is silenced by the `.editorconfig` section `[source/container-apps/**/*-tests.cs]` (added
  by 565-001), and 565-004 removes it or rewrites its reason, together with the
  `tests/Directory.Build.props` line and the matching `.timewarp/suppression-baseline.json` counts.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None (single reviewer).

## Notes

- No misread. The restatement adds the `**/*-tests.cs` opt-out beyond the spec's "web-spa and
  web-server only". It is a disclosed, justified addition (template-smoke failed without it), and
  565-004 owns that shape.
- Targeted command run: `./bin/dev db --help`, to check that internal `[NuruRouteGroup]` bases keep
  their route prefix. They do.

## Evidence

- No screenshots were listed for this review. The change has no UI.
