# Round 1 — general
**Date:** 2026-12-05
**Scope reviewed:** branch `task/566-take-time-warp-source-generators-1-0-0-beta-19-and` vs `master`, the task Goal restatement against the original task, the recorded `## Results` and `### How to validate`, and the 37 screenshots named in the review brief.

## Summary

The pin is `TimeWarp.SourceGenerators` 1.0.0-beta.21, the `package-pin-currency.hold` line is gone, and Directory.Build.props no longer says TWA0023 is disabled. TW0007 exclusions are one file per `.editorconfig` key with a reason, and the TWA0055 exemption list matches bases that throw or must not run (FastEndpoints configure/handle, `BuildRenderTree`, `NavigateToCore`, `SetNavigationLockState`, `WriteAsPropertyName`, the leave-prompt test override, `CorsPolicy.Apply`, and `BaseFastEndpoint.HandleAsync`). The EF migration `RenameTypeStemColumns` renames the same columns the snapshot diff renamed (`Type` to `CredentialType`, `RegisteredAttachment` to `RegisteredAuthenticatorAttachment`, and the feedback, principal, and agent-link stems). UI labels on the captured pages stay words such as Kind, Status, and Severity. The recorded gates do not include the full fast suite or the integration group. The Goal restatement narrowed that requirement to "tests touched by the change pass," and Results leave about 440 edited project test files for CI.

## Issues

### Issue 1 — Severity: bug
- File: kanban/in-progress/566-take-time-warp-source-generators-1-0-0-beta-19-and-fix-the-twa0023-and-tw0007-errors-it-reports/task.md:67
- Description: The task Gates require `dev workflow --phase test --group fast` and the integration group, because the renames reach serialized names. The Goal restatement (task.md:102) accepts "Tests touched by the change pass" instead. `### How to validate` and `### Gate record` record a build, template smoke, the three Jaribu aggregators, three named test projects, and a short list of edited files. They state that the other edited project test files (about 440) were not run. A clean compile does not cover those serialized-name cases. This review did not run the suite.
- Suggestion: Run the fast group and the integration group from the task Gates, and record the pass/fail counts in `## Results`. The checklist item for the full suite stays open until that record exists.
- Status: open
