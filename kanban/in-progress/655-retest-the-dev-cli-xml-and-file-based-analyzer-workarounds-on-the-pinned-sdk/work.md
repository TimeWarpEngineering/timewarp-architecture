## Session

- Filed by Codex on 2026-12-22.
- Implementation: 01a29f30-e49f-7c12-b42d-ea4ae6ab1caa (2026-12-23)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a29f30-e49f-7c12-b42d-ea4ae6ab1caa, max-turns 500, Done — 2026-12-22T20:00:24Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 0ace1af7-c554-4a6b-9888-3ef578f82ad1, max-turns 80, artifacts verdict.json — 2026-12-22T20:02:36Z
- Implement-fix-2: corrected the IDE0211 comment and the Results cause (2026-12-23)
- Implement oracle: implement-fix-2 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a29f59-4c8d-7830-b98b-ce439e58ee7a, max-turns 500, Done — 2026-12-22T20:13:47Z

## Goal (implementer restatement)

- Retest the dev CLI XML and file-based analyzer workarounds on the pinned SDK.
- Task 364 disabled dev CLI XML documentation after .NET 11 RC2 AOT self-install failed copying dev.xml.
- The CLI also carries an IDE0211 exception for the top-level file-based entry point.
- Propagation: likely.
- Reproduce or rule out the original dev.xml copy failure on the pinned SDK, one setting at a time, through the generated CLI's normal self-install path.
- Check whether IDE0211 still flags the supported top-level file entry point.
- Keep the file-based CLI invocation and AOT install working.
- Remove obsolete CLI-only rules or record the smallest applicable scope and exact recheck evidence.
- Verify self-install and default template smoke.
- Keep app-wide IDE0005 and CS1591 policy unchanged.
- Current successful CLI self-install still uses the historical workaround.

## Review

- Round 1: Blocked — open M1
- Implement-fix-2: M1 fixed. The dev CLI props comment and the Results cause now say IDE0211 is off because no config enables it at analysis level 11, and they name the recheck when the analysis level reaches 12. The CodeStyle package analyzer still runs.
- Round 2: Done
## Notes

The work is specified in task.md and comes from dogfooding the published Architecture template with the Ganda factory baseline.

## Results

On SDK 11.0.101 the dev CLI no longer turns XML documentation off and no longer silences IDE0005 or IDE0211. Task 364's Native AOT failure was a copy of `bin/release/dev.xml`. With the root settings left as they are, `PublishDocumentationFiles` is false and a non-packable project does not copy the documentation file, so the file is written under `obj` only and self-install completes. IDE0005 stays quiet with that file present. IDE0211 does not fail the top-level file entry because no config enables it at analysis level 11. `.editorconfig` does not name it, and the CodeStyle package adds `analysislevelstyle_all.globalconfig` (IDE0211 as a warning) only when `AnalysisLevelStyle` or `AnalysisModeStyle` is set, or when the effective analysis level is 12.0 or higher. The package sets `EnforceCodeStyleInBuild` false only to keep the SDK from loading a duplicate copy of the same analyzer; the package analyzer still runs, which is why IDE0005 is checked. Recheck when the analysis level reaches 12: that global config turns IDE0211 on and the top-level `dev.cs` fails the build. `dev.cs` stays a top-level runfile. The other CLI analyzer exceptions stay on task 657. App-wide IDE0005 and CS1591 policy is unchanged. The suppression baseline drops IDE0005 and IDE0211 for `tools/dev-cli/Directory.Build.props` so the inventory does not keep treating the removed rules as obligations.

### How to validate

Smoke: On SDK 11.0.101, run `dotnet run --file tools/dev-cli/dev.cs -- self-install`, then `./bin/dev build`, then `./bin/dev template-smoke`. From the generated SmokeDefault app, run `dotnet run --file tools/dev-cli/dev.cs -- self-install`.

Expect: Self-install prints `Successfully installed` and does not report MSB3030. `dev.xml` exists only under the runfile `obj/release`, not under `bin/release` and not beside `bin/dev`. `./bin/dev build` is 0 warnings and 0 errors. Default template smoke succeeds, and the generated app's `tools/dev-cli/Directory.Build.props` has no `GenerateDocumentationFile` override and no IDE0005 or IDE0211 in `NoWarn`. The generated app's self-install writes `bin/dev` and does not copy `dev.xml` into the publish output.

Retest on SDK 11.0.101 (`global.json` pin 11.0.101, `dotnet --version` 11.0.101), one setting at a time:

- Documentation inherited (`GenerateDocumentationFile` true), IDE0005 and IDE0211 still in NoWarn. `dotnet run --file tools/dev-cli/dev.cs -- self-install` exited 0. `dev.xml` was only at the runfile `obj/release` (219436 bytes). `bin/release/dev.xml` was absent. No MSB3030.
- IDE0005 removed from NoWarn. `dotnet build tools/dev-cli/dev.cs -c Release` exited 0 with no IDE0005. Log: `/tmp/task-655-ide0005-build.log`.
- IDE0211 removed from NoWarn. The same Release build exited 0. Log: `/tmp/task-655-ide0211-build.log`. Evaluated `EnforceCodeStyleInBuild` was false. That false value stops the SDK copy only. The loaded analyzer is the 5.12.0 package, and IDE0211 stayed quiet because nothing enables it at analysis level 11. `dotnet build tools/dev-cli/dev.cs -c Release -p:EnforceCodeStyleInBuild=true -v:n --no-incremental` exited 0. The csc command loaded `Microsoft.CodeAnalysis.CSharp.CodeStyle.dll`, did not pass `analysislevelstyle_all.globalconfig`, and did not list IDE0005 or IDE0211 in `/nowarn`. Log: `/tmp/task-655-ide0211-verbose.log`.
- Final template-repo self-install exited 0 (`/tmp/task-655-self-install-final.log`). `bin/dev` is the native binary. Runfile `csc.rsp` and `obj/release/native/dev.ilc.rsp` nowarn lists omit IDE0005 and IDE0211. `dev.xml` stayed under `obj/release`.
- `./bin/dev template-smoke` (default SmokeDefault, no `--matrix`) printed `Template smoke SUCCEEDED`. Log: `/tmp/task-655-template-smoke.log`. Generated `dev build` passed. From `artifacts/template-smoke/work/SmokeDefault`, `dotnet run --file tools/dev-cli/dev.cs -- self-install` exited 0 and installed `bin/dev` (17138552 bytes). Log: `/tmp/task-655-generated-self-install-2.log`. No `dev.xml` beside that binary or under the generated runfile `bin/release`. The documentation file remained at `obj/release/dev.xml`.

Gates:

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 132.3s. Log: `/tmp/task-655-dev-build-2.log`. The first run of this gate failed in 0.4s with `unclassified tools/dev-cli/Directory.Build.props IDE0005` and `IDE0211` while the suppression baseline still listed those ids. The baseline entries were removed with the rules, and this is the rerun.
- `./bin/dev test --no-build tests/tools/dev-cli-tests/analyzer-exception-inventory-tests.cs` — PASS. Class `AnalyzerExceptionInventory_.Evaluate_Given_`: 22 passed, 0 failed, 6.7s. Log: `/tmp/task-655-inventory-test.log`. This file is a project test, not a standalone runfile (no `#if !JARIBU_MULTI` guard). CI runs it.
- `ganda repo audit --fix` — pass: 46 passed, 0 failed, 0 warnings. Log: `/tmp/task-655-audit.log`. `--fix` left no further edits.

Fix pass (review round 1 M1, comment only; this is the tree being committed):

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 218.7s. Log: `/tmp/task-655-dev-build-fix2.log`.
- `./bin/dev test --no-build tests/tools/dev-cli-tests/analyzer-exception-inventory-tests.cs` — PASS. Class `AnalyzerExceptionInventory_.Evaluate_Given_`: 22 passed, 0 failed, 10.1s. Log: `/tmp/task-655-inventory-test-fix2.log`. This file is a project test, not a standalone runfile (no `#if !JARIBU_MULTI` guard). CI runs it.
- `ganda repo audit --fix` — pass: 46 passed, 0 failed, 0 warnings. Log: `/tmp/task-655-audit-fix2.log`. `--fix` left no further edits.

### Review disposition

- Disposition: clean. Two rounds, effort 1, roster `general` (reviewer-claude, claude-opus-5-6).
- Final counts: 0 open, 1 fixed (M1, suggestion), 0 wontfix.
- Files: `review/review-framework.md`, `review/round-1/`, `review/round-2/`.

## Checklist additions

None.

## Refactor proposal

None.

## Spec corrections

- Original Notes line: `Current successful CLI self-install still uses the historical workaround.`
- Change: that sentence described the tree before this walk. Self-install on SDK 11.0.101 succeeds without `GenerateDocumentationFile=false` and without IDE0005 or IDE0211 in the dev CLI `NoWarn`. The goal is unchanged. App-wide IDE0005 and CS1591 policy stays as the Notes line already requires.
