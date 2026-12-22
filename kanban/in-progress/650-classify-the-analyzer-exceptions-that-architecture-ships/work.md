## Session

- Filed by Codex on 2026-12-22.
- Implementation: 01a29dbf-8af4-7012-a25d-447bb89b4538 (2026-12-22)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a29dbf-8af4-7012-a25d-447bb89b4538, max-turns 500, Done — 2026-12-22T13:23:57Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 66bda545-5bf0-45fe-aae9-3a5ff60d4dd6, max-turns 200, artifacts verdict.json — 2026-12-22T13:27:15Z
- Implement oracle: implement-fix-2 by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a29def-5a8a-7d40-a098-7efc41fad1f0, max-turns 500, Done — 2026-12-22T14:39:59Z

## Review

- Round 1: ChangesRequested — M1, M2, M3, M4, and M5 fixed on the implement-fix pass.
- Round 2: Done
## Notes

The work is specified in task.md and comes from dogfooding the published Architecture template with the Ganda factory baseline.

## Goal (implementer restatement)

Classify the analyzer exceptions that Architecture ships.
The beta.44 dogfood exposed deliberate Architecture policies, SDK workarounds, and ordinary cleanup mixed together. Establish a maintainable inventory for exceptions that ship in templates or generated applications.
Compare the released beta.44 package, its tagged audit baseline, and real generated output with the current template, counting rules by effective path and scope.
At the existing policy or directive owner, record the diagnostic, scope, owner, and justification. Classify it as deliberate policy, toolchain workaround, cleanup debt, or unknown pending investigation.
Give each temporary or unknown rule an actionable tracking task and evidence for when to recheck or remove it. Keep a single rationale for repeated runfile exceptions without duplicating it in each file.
Verify the inventory against actual audit findings and generated output. Add a check or reproducible review method to catch unclassified carryover.
Use beta.44 as the observed release and keep the ongoing record tied to current source. Preserve the XML documentation decision in task 562-001. Avoid broad exemption changes in this task.

## Results

A generated app no longer fails the analyzer inventory because it has its own kanban task, because a flag dropped a suppression site, or because a glob containing `/*` hid a later suppression. The task-folder check and the stale check for a glob owner run only in the template repository. A generated app checks the task id shape, marks only an exact owner stale, and counts a baseline pair only when that file was scanned. Comment blanking follows the file type, and a C# string is not a comment. The runfile IDE0211 record points at task 657; the two `tools/dev-cli/Directory.Build.props` IDE0005 and IDE0211 records stay on 655. 158 rules remain: 81 deliberate-policy, 72 cleanup-debt, and 5 toolchain-workaround (651=1, 652=5, 653=17, 654=7, 655=2, 656=1, 657=44). No NoWarn set, editorconfig severity, or suppression-baseline entry was added or narrowed. Released 2.0.0-beta.44 matches this tree on all 160 scanned directive paths, and `.tools/timewarp/ganda/audit/suppression-baseline.json` is byte-identical to tag `v2.0.0-beta.44` (peeled `f6fc36a3f9f5157ae7db2c5eb6b45315c0d99669`, 29573 bytes, sha `33f82ad89561`). The nupkg is byte-identical to that tag for `Directory.Build.props`, `.editorconfig`, and `tools/dev-cli/Directory.Build.props`, and it ships no baseline file. The dev-tools import at `33977d0` is an older generation whose root props omit the `<NoWarn>` element the package contains; suppressions were not changed to match it. This repo still reports 762 obligations, 158 rules, and 75 baseline entries outside the scan. `./bin/dev template-smoke --matrix` passed all eight variants after adding `kanban/to-do/001-first-app-task` before each generated `dev build`.

### How to validate

Smoke: `./bin/dev build` in this repo, and `./bin/dev template-smoke --matrix` for generated apps.
Expect: this repo prints "Analyzer exception inventory passed (762 obligations, 158 rules, 75 baseline entries outside the scan)." Each matrix variant prints "Added kanban/to-do/001-first-app-task before the generated dev build." and then "Generated dev CLI lists the app commands and `dev build` passed." A generated app whose only task is 001 does not fail on template task ids 651–657. A new suppression with no record still fails and names the path and id.

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 140.1s. Inventory line as above. Full log: `artifacts/dev-logs/build.log`.
- `./bin/dev test tests/tools/dev-cli-tests/analyzer-exception-inventory-tests.cs` — PASS 1 passed, 0 failed in 21.0s; class `AnalyzerExceptionInventory_.Evaluate_Given_` in 10.5s. This file is not a standalone runfile (no `JARIBU_MULTI` guard). `dev test` builds `dev-cli-tests` and filters to that class. CI runs the same project.
- `./bin/dev template-smoke --matrix` — SUCCEEDED. SmokeDefault, SmokeNoPostgres, SmokeNoApi, SmokeNoWeb, SmokeNoGrpc, SmokeNoYarp, SmokeNoApiNoGrpc, and SmokeWebOnly each printed OK, and each added the numbered task before the generated `dev build`. Log: `/tmp/task-650-smoke.log`.
- `ganda repo audit --fix` — pass: 47 passed, 0 failed, 0 warnings. The first run failed because a raw-string fixture line looked like `#pragma warning disable CA9999`; that fixture is now one ordinary string, and the rerun is clean. No baseline edit.

### Review disposition

Round 1 (commit 34f4b35a3): disposed on this pass. M1 limits the task-folder check to the template repository. M2 limits glob-owner stale checks to that repository and ignores baseline files that were not scanned. M3 blanks comments by file type and skips C# strings. M4 records the beta.44 comparison and the matrix smoke. M5 points the runfile IDE0211 record at task 657.

Round 2 (commit ea9247c94, effort 2, roster general): disposition clean. Final counts: bug 4 fixed, suggestion 1 fixed, 0 open, 0 wontfix. No new findings. Records are in `review/review-framework.md`, `review/round-1/merged.md`, and `review/round-2/merged.md`.

## Checklist additions

None.

## Refactor proposal

None for this task. Narrowing the recorded exceptions is already tasks 651 through 657.

## Spec corrections

None.
