# Round 1 — general
**Date:** 2026-12-03
**Scope reviewed:** task commits `bd69dd9f4..99fd21b4c` (578 files): 571 test-source files, `.editorconfig`, `tests/Directory.Build.props`, `.timewarp/suppression-baseline.json`, `Directory.Packages.props`, and the kitchen record.

## Summary

The change does what the task asks. The discovery check is recorded for both shapes, with the command and the count before and after: `foundation-infrastructure-tests` 11/11 and the `permission-ids-tests.cs` runfile 8/8. The test types became internal, the `tests/Directory.Build.props` CA1515 line is gone, and the co-located `[source/container-apps/**/*-tests.cs]` section now silences CA1852, the same rule `tests/Directory.Build.props` already silences. The baseline counts match those edits. I checked every changed line in `tests/` and `source/` with a script: each `-`/`+` pair differs only by `public` → `internal` on the type declaration. No `public` was added, no method visibility changed, no `InternalsVisibleTo` was added, and `tests/common/timewarp-testing/` was not touched. No top-level `public` type is left in `tests/` outside `timewarp-testing`, or in any co-located `*-tests.cs`. The dev CLI's class-name regex in `tools/dev-cli/services/test-file-selection.cs:208` already accepts `internal`, so `--filter-class` and file selection still find the classes.

The one gap is the record. The checklist says every affected test project still discovers and passes the same number of tests as before, with the counts in the notes. That box is ticked, but only one csproj test project has counts.

## Issues

### Issue 1 — Severity: bug
- File: kanban/in-progress/565-004-test-projects-prove-whether-jaribu-discovers-internal-test-classes-then-act-on-it/task.md (Checklist item 3, `## Notes`, `### How to validate`)
- Description: The ticked checklist item "every affected test project still discovers and passes the same number of tests as before (counts in the notes)" has nothing behind it except for `foundation-infrastructure-tests` (11 → 11). The diff makes test classes internal in about 20 csproj test projects. Among them: `dev-cli-tests`, `agent-identity-cli-tests`, `architecture-start-tests`, both analyzer test projects, `foundation-application/contracts/domain-tests`, `timewarp-402-tests`, `timewarp-identity-tests`, the web, api, yarp, and aspire integration projects, `web-spa-integration-tests`, and `web-spa-playwright-tests`. None of these has a before or after count, and none was run (`./bin/dev test --project foundation-infrastructure-tests` is the only `dev test` in the record). The template-smoke aggregator figure (web-jaribu-tests 518/518) has no before figure. The runfile lines say "passed" with no counts, except permission-ids (8), set-principal-agent-scopes (3), feedback-attachment-submit (9), and complete-agent-chat (21). A class Jaribu stops registering does not fail anything. It only lowers the count. The count comparison is the check the task asked for, so a green CI run would not replace it.
- Suggestion: Run the affected test projects on this branch (`./bin/dev test`, or `./bin/dev test --project <name>` for each). Take the before counts from the base commit `bd69dd9f4` or from master's last CI run. Record a per-project before → after table in `## Notes`, including the web-jaribu-tests aggregator. If a project cannot run locally (Playwright, Testcontainers), say so and point to the CI job that reports its count. Untick the item until the table exists.
- Status: open

## Observations (not findings)

- `tests/tools/architecture-start-sandbox/architecture-start-sandbox-tests.cs` and its support file were neither compiled nor run. The edit there is the same visibility swap. The class and its consumer are in one `#:include` compilation, and `tests/Directory.Build.props` silences CA1852 for that runfile. I see no compile risk, so I ran no targeted command.
- `complete-agent-chat-tests.cs` standalone run: 1 of 21 fails (`Appsettings_Do_Not_Contain_An_Api_Key`) because `FindRepoRoot` starts from the runfile cache. That comes from where the test resolves the repo root, not from this change. The aggregator runs it green. It could be its own task if standalone runs matter.
- The `TimeWarp.Terminal` and `TimeWarp.SourceGenerators` pin bumps come from the audit's `package-pin-currency` check. The record shows them, and audit fixes are policy.
