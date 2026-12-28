## Session

- Implementation: Codex 01a2ba1e-5153-7281-b4ac-cef03f7eba01 (2026-12-28), uncapped
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T02:15:21Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T02:22:12Z
- Conflict: verify found origin/master (670769fd9) conflicting in Directory.Packages.props; implement merges that commit and resolves (try 1 of 2) — 2026-12-28T02:15:25Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 1c85896b-b57d-4df5-83ea-e0b56d72ea1d, max-turns 80, artifacts verdict.json — 2026-12-28T02:24:01Z

## Goal (implementer restatement)

The web app references `timewarp-heroicons` and uses no icon from it. The icons on the pages come from Fluent UI or are drawn in the page. Remove the package, so that new apps made from this template do not get it either.

- Search again for a component from `TimeWarp.HeroIcons`, also in files that the template generates.
- Delete the reference in `web-spa.csproj` and the version in `Directory.Packages.props`.
- Build, run the tests and the template smoke test.
- Open the app and check that the icons in the menu, the header and the dialogs still show.
- Change nothing else about the icons.
- `crunchit` and `timewarp-dev-tools-app` have the same unused reference, copied from this template. They get this change through their normal upstream sync, not in this task.

## Results

Removed the unused `timewarp-heroicons` dependency from the web SPA and the central package versions so new apps no longer restore it. Existing Fluent UI icons and inline artwork are unchanged. All other package versions match origin/master at 670769fd9.

### How to validate

- Smoke — Run `./bin/dev template-smoke`, search the generated app for `heroicon` and `hero-icon`, then open the app at `/`, expand External, open Ask Akili, and press Ctrl-K after closing the drawer.
- Expect — The generated app builds without Heroicons. Home, External, theme, account, new conversation, expand and close icons remain visible, and the command palette shows its arrow hints.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev check-version` passed (2.0.0-beta.47 ahead of 2.0.0-beta.46).
- `./bin/dev run` found port 22124 occupied. Ran the same AppHost with `aspire run --isolated` and checked the controls above as an anonymous user in Playwright Chromium on localhost, allowing the local development certificate. All were visible.
- `./bin/dev template-smoke` passed on retry after the first process exited 143. SmokeDefault and its dev CLI built. The temporary app had Git metadata warnings because it had no HEAD.
  - `create-role-tests.cs` passed 6/6.
  - `get-weather-forecasts-tests.cs` passed 5/5.
  - `hello-tests.cs` passed 4/4.
- Case-insensitive `hero-?icon` searches found only the two removed lines outside kanban before the change and no component references in the repo or generated projects. SmokeDefault, Contoso.Shop and NorthwindTraders were checked. The generated NuGet.config local feed and Razor source paths contain the task slug. No restored library in the SPA or generated apps matched Heroicons.
- `dotnet run --file tools/dev-cli/dev.cs -- self-install` passed after adapting the CLI to Nuru and Amuru.
- `./bin/dev test` with the file paths below passed the initial three icon selections. After the audit updates, 38 selections passed and one failed when the conformance host could not load Microsoft.Build.Framework. The fix removes obsolete compile-only pins and identifies the five deliberately unlisted projects. The project-based tests run through the CLI class filter. The standalone tests run through their Jaribu entry points.
  - `source/container-apps/web/platform/authorization/delegated-rights-guard-tests.cs` passed.
  - `source/container-apps/web/features/agent-chat/user-chat-target-tests.cs` passed.
  - `source/container-apps/web/features/feedback/feedback-attachment-submit-tests.cs` passed.
  - `source/container-apps/web/features/feedback/feedback-triage-tests.cs` passed.
  - `source/container-apps/web/platform/authorization/permission-evaluator-tests.cs` passed.
  - `tests/tools/architecture-start-sandbox/architecture-start-sandbox-tests.cs` passed. Includes template smoke, generated CLI installation and common tests.
- The combined project-file rerun passed all 40 selections, including solution conformance.
  - `tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-telemetry-tests.cs` passed.
  - `tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-upstream-failure-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/ask-agent-session-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/ask-agent-session-tool-name-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/ask-approval-focus-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/ask-turn-error-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/form-draft-state-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/unsaved-changes-state-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/profiles/profile-sign-out-dirty-tests.cs` passed.
  - `tests/tools/architecture-start-tests/architecture-start-use-cases-tests.cs` passed.
  - `tests/tools/dev-cli-tests/git-new-repo-tests.cs` passed.
  - `tests/tools/dev-cli-tests/template-smoke-dev-cli-tests.cs` passed.
  - `tests/tools/dev-cli-tests/template-smoke-solution-file-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/features/application/navigation-destinations-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/components/section-header-render-tests.cs` passed.
  - `tests/container-apps/web/web-spa-integration-tests/components/drawer-render-tests.cs` passed.
  - `tests/tools/dev-cli-tests/workflow-path-classes-tests.cs` passed.
  - `tests/tools/dev-cli-tests/release-packages-tests.cs` passed.
  - `tests/tools/dev-cli-tests/test-file-selection-tests.cs` passed.
  - `tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs` passed.
  - `tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs` passed.
  - `tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-row-tests.cs` passed.
  - `tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-owned-activity-tests.cs` passed.
  - `tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-entity-tests.cs` passed.
- These shared files have no standalone Jaribu guard. Their owning tests above exercised them.
  - `source/container-apps/web/features/agent-chat/user-chat-target-harness-tests.cs` compiled as a helper.
  - `source/container-apps/web/features/feedback/feedback-attachment-world-tests.cs` compiled as a helper.
  - `source/container-apps/web/features/feedback/feedback-postgres-stores-tests.cs` compiled as a helper.
  - `source/container-apps/web/features/feedback/feedback-triage-world-tests.cs` compiled as a helper.
  - `source/container-apps/web/platform/authorization/permission-evaluator-fakes-tests.cs` compiled as a helper.
  - `source/container-apps/web/platform/authorization/caller-permission-check-fakes-tests.cs` compiled as a helper.
  - `tests/tools/architecture-start-sandbox/architecture-start-sandbox-support-tests.cs` compiled as a helper.
  - `tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-generator-test-fixture.cs` compiled as a helper.
- `ganda repo audit --fix` initially failed verify-build after the dependency refresh. After the compatibility fixes, 49 checks passed, 0 failed and 2 notices remained (43 unmatched written paths and the separate active task 708).
- `git diff --check` passed. Task 711 landed in PR #914 during validation. Comparing the touched product files with origin/master at 670769fd9 shows only the two Heroicons deletions.

#### Verify conflict fix

Merged origin/master at 670769fd9 into the task branch. Task 711 already supplied the package refresh and compatibility changes. The only conflict was the obsolete Heroicons version. Before the audit, the product diff against the merge parent contained only the two Heroicons deletions.

- `git diff --cached --check origin/master` passed.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/tools/dev-cli-tests/platform-pin-rules-tests.cs tests/tools/dev-cli-tests/template-package-paths-tests.cs` passed both project filters. Neither file is a standalone Jaribu runfile.
  - `tests/tools/dev-cli-tests/platform-pin-rules-tests.cs` passed.
  - `tests/tools/dev-cli-tests/template-package-paths-tests.cs` passed.
- `ganda repo audit --fix` passed 50 checks with 0 failures and one written-paths warning (43 unmatched paths). It advanced the shared version from 2.0.0-beta.48 to 2.0.0-beta.49.
- `./bin/dev check-version` passed for 2.0.0-beta.49 and reported two unreleased increments since NuGet 2.0.0-beta.46.

### Review disposition

- Round 1, effort 1, roster `general`, reviewed b619bb9f4.
- Findings: 0 bug, 0 suggestion, 0 nit. Disposition: clean.
- The goal restatement matches the task. No misread.
- The review ran no gates. Template smoke and the page check were recorded before the merge of 670769fd9 and not repeated after it. The build, two dev CLI test files and the audit were repeated.
- Files: `review/review-framework.md` and `review/round-1/`.

## Review

- Round 1: Done
