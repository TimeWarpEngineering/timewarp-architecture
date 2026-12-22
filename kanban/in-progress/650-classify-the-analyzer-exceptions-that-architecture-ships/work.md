## Session

- Filed by Codex on 2026-12-22.
- Implementation: 01a29dbf-8af4-7012-a25d-447bb89b4538 (2026-12-22)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a29dbf-8af4-7012-a25d-447bb89b4538, max-turns 500, Done — 2026-12-22T13:23:57Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 66bda545-5bf0-45fe-aae9-3a5ff60d4dd6, max-turns 200, artifacts verdict.json — 2026-12-22T13:27:15Z

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5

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

Every shipped analyzer suppression now has one record: the diagnostic, the scope, the owner, the class, and either a standing policy or a recheck on an existing task. `dev build` fails when a suppression has no record or a record no longer matches a suppression. Nothing in the NoWarn sets, the editorconfig severities, or the suppression baseline was added or narrowed. 158 rules cover the scanned tree: 81 deliberate-policy, 72 cleanup-debt, and 5 toolchain-workaround. None are unknown. Cleanup and workaround rules point at tasks 651 through 657 (43 on 657, 17 on 653, 7 on 654, 5 on 652, 3 on 655, 1 on 651, 1 on 656). The repeated runfile rationale lives once in `msbuild/analyzer-exception-inventory.txt`.

Tag `v2.0.0-beta.44` (peeled `f6fc36a3f9f5157ae7db2c5eb6b45315c0d99669`) has the same suppression tokens as this tree: NoWarn, WarningsNotAsErrors, pragma disable, and `severity = none` ids did not change. `.tools/timewarp/ganda/audit/suppression-baseline.json` is byte-identical to that tag (29573 bytes). The other two baseline paths are absent on both. The TimeWarp.Architecture 2.0.0-beta.44 package is not in the local NuGet cache, and this walk did not run `dotnet new`. Generation copies these files and strips `templateRepository` regions; the new records sit with the directives, outside those regions, so a generated app keeps the same suppressions and the same records. Package trees generation drops (`source/foundation`, `source/analyzers`, `source/libraries/timewarp-identity`, `timewarp-402`, `timewarp-modules`, and the matching `tests/` trees, plus `tools/agent-identity-cli`) stay out of the inventory. The check reports 762 obligations, 158 rules, and 75 baseline entries outside the scan.

Rules by scope: root 28, tests 24, container-apps 23, editorconfig 14, dev-cli 12, runfile 10, test project 7, migrations 6, container apps 4, web spa 4, grpc server 3, test ports 2, spa program 2, and one each for every project, assembly marker, template smoke, api program, yarp program, trusted proxy, co-located tests, filter bar, ef stores, publish target, web server auth, spa global usings, catalog session, navigation destination, test server fields, api server, aspire service defaults, web server, and package content. By file: `msbuild/analyzer-exception-inventory.txt` 37, `Directory.Build.props` 28, `.editorconfig` 24, `source/container-apps/Directory.Build.props` 23, `tests/Directory.Build.props` 21, `tools/dev-cli/Directory.Build.props` 12, `web-spa.csproj` 4, `grpc-server.csproj` 3, `Directory.Build.targets` 2, and one each on `api-server.csproj`, `aspire-service-defaults.csproj`, `web-server.csproj`, and `tools/Directory.Build.props`.

`dev check-analyzer-exceptions` is a shipped command (listed in template-smoke app commands, not template-only). `dev build` runs the same review before MSBuild. `./bin/dev template-smoke` was not run locally; CI runs it because the command list and the template files changed.

### How to validate

Smoke: `./bin/dev check-analyzer-exceptions`, or `./bin/dev build`, which runs that review first.
Expect: `Analyzer exception inventory passed (762 obligations, 158 rules, 75 baseline entries outside the scan).` A new suppression id with no record fails the build and names the path and id.

- `./bin/dev build` — PASS 0 Error(s), 0 Warning(s) in 88.7s. The review line above was the first scan. Full log: `artifacts/dev-logs/build.log`.
- `./bin/dev test tests/tools/dev-cli-tests/analyzer-exception-inventory-tests.cs` — PASS, class `AnalyzerExceptionInventory_.Evaluate_Given_` in 6.2s (rerun after the audit fixture edit; first run of the same class also passed). This file is not a standalone runfile (no `JARIBU_MULTI` guard). `dev test` builds `dev-cli-tests` and filters to that class. CI runs the same project.
- `ganda repo audit --fix` — pass: 47 passed, 0 failed, 0 warnings. The first audit failed on a `SuppressMessage` fixture whose raw-string line looked like a real attribute; the fixture is now one ordinary string, and the rerun is clean. No baseline edit.

### Review disposition

Round 1 (effort 3, axis general, commit 34f4b35a3): not disposed. M1 to M4 (bug) and M5 (suggestion) are open and need a fix pass. Findings: `review/round-1/`.

## Checklist additions

None.

## Refactor proposal

None for this task. Narrowing the recorded exceptions is already tasks 651 through 657.

## Spec corrections

None.
