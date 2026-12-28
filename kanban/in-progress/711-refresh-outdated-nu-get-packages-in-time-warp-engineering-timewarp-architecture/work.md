## Session

- Implementation for task 711, wave 20261227T201055Z-924303.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T01:23:22Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 69558bda-1cee-47a8-8dd8-ef07d2c6e7db, max-turns 120, artifacts verdict.json — 2026-12-28T01:26:39Z

## Goal (implementer restatement)

- Refresh outdated NuGet packages in TimeWarpEngineering/timewarp-architecture.
- Filter: TimeWarp.*
- Outdated:
- TimeWarp.Nuru 4.0.0-beta.30 -> 4.0.0-beta.31 (library: tools/agent-identity-cli/Directory.Build.props has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Nuru.DevCli 4.0.0-beta.30 -> 4.0.0-beta.31 (dev-only: tools/dev-cli/Directory.Build.props)
- TimeWarp.Amuru 3.0.0-beta.18 -> 3.0.0-beta.19 (library: tools/agent-identity-cli/Directory.Build.props has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Amuru.Tools 3.0.0-beta.18 -> 3.0.0-beta.19 (dev-only: tools/dev-cli/Directory.Build.props)
- TimeWarp.Terminal 2.0.0-beta.10 -> 2.0.0-beta.11 (library: tools/agent-identity-cli/Directory.Build.props has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Build.Tasks 2.0.1-beta.4 -> 2.0.1-beta.5 (dev-only: PrivateAssets=all on Directory.Build.props)
- TimeWarp.Multiavatar 1.0.0-beta.20 -> 1.0.0-beta.21 (library: source/container-apps/web/projects/web-application/web-application.csproj has no PrivateAssets=all)
- TimeWarp.Contracts 2.0.0-beta.40 -> 2.0.0-beta.41 (library: source/foundation/foundation-contracts/foundation-contracts.csproj has no PrivateAssets=all; a dev-only reference does not relax this pin)
- TimeWarp.Ramani.UseCases 1.0.0-beta.36 -> 1.0.0-beta.38 (dev-only: tests/tools/architecture-start-tests/architecture-start-tests.csproj)
- TimeWarp.Ramani.Classes 1.0.0-beta.36 -> 1.0.0-beta.38 (dev-only: PrivateAssets=all on source/libraries/timewarp-identity/timewarp-identity.csproj)
- TimeWarp.Ramani.DevTools 1.0.0-beta.36 -> 1.0.0-beta.38 (library: source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj has no PrivateAssets=all)
- TimeWarp.Ramani.Classes.Generators.Sources 1.0.0-beta.36 -> 1.0.0-beta.38 (dev-only: PrivateAssets=all on source/analyzers/timewarp-architecture-analyzers/timewarp-architecture-analyzers.csproj)
- TimeWarp.Muundo.Conformance 1.0.0-beta.12 -> 1.0.0-beta.14 (dev-only: tests/architecture/architecture-conformance-tests/architecture-conformance-tests.csproj)
- TimeWarp.Muundo.DevTools 1.0.0-beta.12 -> 1.0.0-beta.14 (library: source/container-apps/web/projects/dev-tools-host/dev-tools-host.csproj has no PrivateAssets=all)
- TimeWarp.Jaribu 1.0.0-beta.25 -> 1.0.0-beta.27 (dev-only: tests/common/timewarp-testing-tests/in-proc-test-ports-tests.cs)
- TimeWarp.Jaribu.TestingPlatform 1.0.0-beta.25 -> 1.0.0-beta.27 (dev-only: tests/analyzers/timewarp-architecture-analyzers-tests/timewarp-architecture-analyzers-tests.csproj)
- TimeWarp.SourceGenerators 1.0.0-beta.23 -> 1.0.0-beta.24 (dev-only: PrivateAssets=all on Directory.Build.props)
- Bump the dev-only pins in this same task, so one release carries them.
- After the bump, build. Commit the bump, then for each new diagnostic id run `ganda repo fix <ID> --dry-run`. When it applies a code fix the bumped analyzer package ships, run `ganda repo fix <ID>` and commit that diff. Hand-fix only the ids it reports with no code fix and the sites it leaves. Do not name an id whose fix deletes text (TWA0053 deletes every comment it reports); hand-fix those.
- Edit Directory.Packages.props in this repo only.
- Version: set <Version> in source/Directory.Build.props from 2.0.0-beta.47 to 2.0.0-beta.48 in this pull request. The prerelease suffix is -beta.N, never +beta.N. The wave releases it after merge.

## Review

- Round 1: Blocked — open M1, M2, M3

## Notes

- Committed the 17 pins and source version first in 586878ad6. The initial build reported CS1061. `ganda repo fix CS1061 --dry-run` offered zero changes. The dev CLI install exposed CS1503 and `ganda repo fix CS1503 --dry-run --path tools/dev-cli` also offered zero changes.
- Ramani now exposes typed condition and association kinds. Read multiplicity Text to preserve the generator's exact accepted spellings and diagnostics. PackageModelBuilder.Build now runs DefinitionValidator and throws on failure. The conformance test retains its explicit validator check.
- `ganda repo fix TW0007 --dry-run --path tests/container-apps/web/web-spa-integration-tests --path tests/container-apps/web/web-server-integration-tests` reported no provider. SourceGenerators beta.24 no longer reads excluded_files. Removed the obsolete entries. Standalone runfiles also analyze included helpers, so each helper uses type aliases, qualified generics and static imports for extension methods.
- An intermediate global-import layout produced GlobalUsingsAnalyzer, IDE0005 and IDE2000. The scoped GlobalUsingsAnalyzer and IDE2000 dry run failed loading Microsoft.CodeAnalysis.CodeStyle.Fixes. Discarded that layout and used Roslyn to resolve type references. Corrected four inferred var declarations before the final build. No suppression added.

- The later Nuru changes exposed CS7036 and CS0103. The dev CLI dry run for both offered zero edits. The CS0246 dry run across all four affected test projects also offered zero edits. IDE0005 identified one import used only by the deleted attribute.
- Compared installed Jaribu beta.27 and beta.29 assemblies. The latter omits ProvesAttribute and the proof instrumentation. No project or CI job here enables proof mode. Removed the annotations while retaining every test and assertion. A future proof-mode migration would need to restore the mappings from the parent diff.

## Spec corrections

The package-pin-currency audit found six newer releases in the same families. Keep the refresh goal and use the versions required by the audit.

- Original `TimeWarp.Nuru 4.0.0-beta.30 -> 4.0.0-beta.31`. Updated target to `4.0.0-beta.33`.
- Original `TimeWarp.Nuru.DevCli 4.0.0-beta.30 -> 4.0.0-beta.31`. Updated target to `4.0.0-beta.33`.
- Original `TimeWarp.Amuru 3.0.0-beta.18 -> 3.0.0-beta.19`. Updated target to `3.0.0-beta.20`.
- Original `TimeWarp.Amuru.Tools 3.0.0-beta.18 -> 3.0.0-beta.19`. Updated target to `3.0.0-beta.20`.
- Original `TimeWarp.Jaribu 1.0.0-beta.25 -> 1.0.0-beta.27`. Updated target to `1.0.0-beta.29`.
- Original `TimeWarp.Jaribu.TestingPlatform 1.0.0-beta.25 -> 1.0.0-beta.27`. Updated target to `1.0.0-beta.29`.

## Results

Updated all 17 TimeWarp package pins and set the shared release version to 2.0.0-beta.48. Adapted the domain generator and conformance test to Ramani's typed model, switched dev tooling and the sandbox to Amuru's file targets and numeric run IDs, and made shared web test helpers compile under the new global imports rule. The currency audit required newer Amuru, Nuru and Jaribu pairs. Updated CI run lookup, config discovery and attestation messages for Nuru. Removed 57 obsolete Jaribu Proves annotations without changing test bodies.

### How to validate

- Smoke with `./bin/dev check-version`. Passed for all 12 packages. The feed reported beta.46 as the latest published version and flagged the skipped increment. The wave specifies beta.48.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` passed after the Amuru migration.
- `./bin/dev build` passed with 0 warnings and 0 errors, including all three aggregators and the dev CLI.
- `./bin/dev test source/container-apps/web/platform/authorization/permission-evaluator-tests.cs source/container-apps/web/features/agent-chat/user-chat-target-tests.cs source/container-apps/web/features/feedback/feedback-attachment-tests.cs source/container-apps/web/features/feedback/feedback-triage-tests.cs` passed in one invocation after correcting shared helper imports. Expect all four runfiles to pass.
  - `source/container-apps/web/platform/authorization/permission-evaluator-tests.cs` passed.
  - `source/container-apps/web/features/agent-chat/user-chat-target-tests.cs` passed.
  - `source/container-apps/web/features/feedback/feedback-attachment-tests.cs` passed.
  - `source/container-apps/web/features/feedback/feedback-triage-tests.cs` passed.
- `source/container-apps/web/features/agent-chat/user-chat-target-harness-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `source/container-apps/web/features/feedback/feedback-attachment-world-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `source/container-apps/web/features/feedback/feedback-postgres-stores-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `source/container-apps/web/features/feedback/feedback-triage-world-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `source/container-apps/web/platform/authorization/caller-permission-check-fakes-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `source/container-apps/web/platform/authorization/permission-evaluator-fakes-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `tests/tools/architecture-start-sandbox/architecture-start-sandbox-support-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `tests/tools/dev-cli-tests/template-smoke-solution-file-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `tests/tools/dev-cli-tests/template-smoke-dev-cli-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `tests/tools/architecture-start-tests/architecture-start-use-cases-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `tests/tools/dev-cli-tests/git-new-repo-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `tests/container-apps/web/web-spa-integration-tests/features/profiles/profile-sign-out-dirty-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `tests/container-apps/web/web-spa-integration-tests/features/application/unsaved-changes-state-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `tests/container-apps/web/web-spa-integration-tests/features/application/ask-approval-focus-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `tests/container-apps/web/web-spa-integration-tests/features/application/ask-agent-session-tool-name-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `tests/container-apps/web/web-spa-integration-tests/features/application/ask-agent-session-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `tests/container-apps/web/web-spa-integration-tests/features/application/ask-turn-error-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `tests/container-apps/web/web-spa-integration-tests/features/application/form-draft-state-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-upstream-failure-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-telemetry-tests.cs` has no standalone Jaribu guard. CI runs the owning suite.
- `./bin/dev template-smoke` passed. Expect SmokeDefault to build, the generated CLI to run, and 698 web, 14 API and 18 common tests to pass.
- `ganda repo audit --fix` passed after correcting six stale pins. 50 checks passed, 0 failed. The written-paths check warned about 43 unmatched paths.
