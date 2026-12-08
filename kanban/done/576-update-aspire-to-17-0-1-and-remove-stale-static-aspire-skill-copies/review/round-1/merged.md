# Round 1 — merged findings
**Date:** 2026-12-08
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 1 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: wontfix
- File: kanban/in-progress/576-update-aspire-to-17-0-1-and-remove-stale-static-aspire-skill-copies/task.md (`## Results`, Gates)
- Description: The task checklist names four suites to run and the record has two.
  `api-server-integration-tests` and `web-spa-integration-tests` were not run locally, and both boot
  the AppHost through `Aspire.Hosting.Testing`. `aspire-tests` was run as four files, not as the
  project. The restatement's last criterion ("the Aspire AppHost-booting suites pass") has no
  qualifier.
- Suggestion: Run the two projects and record the result, or leave them to CI's `ci (integration)` leg.
- Source: general
- Disposition notes: wontfix, decided by the review oracle. CI's `ci (integration)` leg runs the
  whole integration group (`*-integration-tests` and all of `aspire-tests`) on this pull request:
  `Directory.Packages.props` is a host path in `tools/dev-cli/services/workflow-path-classes.cs:90`,
  so the classifier keeps that leg, and the leg is part of the required `ci` check the walk waits on
  before it merges. The local run already covers the highest-risk path for this bump (IngressSmoke
  boots the AppHost with Postgres and web-migrations). The record states the deferral and leaves
  the two checklist boxes unchecked. A fix pass would repeat what the required check does. If
  `ci (integration)` goes red on the pull request, that failure is the fix-pass brief.

## Duplicates / conflicts

- One reviewer, one finding. Nothing to collapse.

## Evidence

- The prompt lists no screenshots and the kitchen has no `evidence/` folder. The change has no page
  or UI surface (package pins, C# Design comments, deleted agent skill files), so no screenshot was
  viewed.
- Claims re-verified by read-only inspection of the restored packages (details in `general.md`):
  the decompiled `Aspire.Hosting.EntityFrameworkCore` `17.0.0-preview.1.26567.5` and
  `17.0.1-preview.1.26602.2` differ only in `AssemblyInfo.cs`; `EnvironmentCallbackAnnotation` is
  identical in `Aspire.Hosting` 17.0.0 and 17.0.1; `ASPIRECOMPUTE003` is still in `Aspire.Hosting`
  17.0.1. No build, test run, audit, or hook was run by the reviewer.
