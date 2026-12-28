## Session

- Implementer: Codex session 01a2bb54-25ce-7761-884a-b74cbb3d4aa5 (2026-12-28), uncapped
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T06:52:42Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 8802728c-7bca-4b0a-89b0-1099d8d2ab4f, max-turns 80, artifacts verdict.json — 2026-12-28T06:54:31Z

## Goal (implementer restatement)

Delete what TimeWarp.SourceGenerators beta.24 now does itself

TimeWarp.SourceGenerators 1.0.0-beta.24 made some code and configuration in the consuming repositories unnecessary. Delete what applies to this repository. This is the rest of timewarp-source-generators task 081, which Steven approved on 2026-12-26.

- **Attribute copies:** the package emits an internal `TypeStemIdentifierAttribute` itself. Delete this repository's own internal copies (`type-stem-identifier-attribute.cs`). Uses of the attribute stay. When a project that uses it does not run the analyzer package, say so in `work.md` before choosing another way.
- **TWA0055 exemptions:** `NavigationManager.NavigateToCore`, `NavigationManager.SetNavigationLockState` and the `System.IO.TextWriter` methods `Write`, `WriteLine`, `WriteAsync`, `WriteLineAsync` and `Flush` are exempt in the package. Remove them from `dotnet_diagnostic.TWA0055.exempt_methods` in `.editorconfig`, with the comments that explain them. Keep every other entry. Delete the key when nothing is left.
- **`excluded_files`:** the option of TW0001 and TW0007 no longer exists. Where a section still sets it, use `severity = none` for that rule in the section when a build shows that it is needed, or delete the section. Update the comment.

Do not change the public `TypeStemIdentifierAttribute` that timewarp-architecture ships. Change nothing else. Build and run the affected tests. No release.

- Repo change spec source-generators-beta24-cleanup sha256 ba679033b2395c76960d8ab04025fcf23b06626c7827f949eef6d5a2d60baa36
- Applicability when minted: needs the change: not (.editorconfig lacks "NavigationManager.NavigateToCore") at 365273bef386 (origin/HEAD)

Done when every condition below holds on the merged default branch:

- source/timewarp-amuru-tools/type-stem-identifier-attribute.cs is missing
- source/timewarp-amuru/type-stem-identifier-attribute.cs is missing
- source/timewarp-dev-tools-state/features/inspector/type-stem-identifier-attribute.cs is missing
- source/timewarp-flexbox/analysis/type-stem-identifier-attribute.cs is missing
- source/timewarp-jaribu-testing-platform/type-stem-identifier-attribute.cs is missing
- source/timewarp-jaribu/type-stem-identifier-attribute.cs is missing
- source/timewarp-mediator/type-stem-identifier-attribute.cs is missing
- source/timewarp-nuru/attributes/type-stem-identifier-attribute.cs is missing
- samples/05-persistence/wasm/sample-05-wasm/features/display-preferences/type-stem-identifier-attribute.cs is missing
- source/timewarp-state/attributes/type-stem-identifier-attribute.cs is missing
- source/timewarp-taratibu-routines/type-stem-identifier-attribute.cs is missing
- source/timewarp-taratibu/type-stem-identifier-attribute.cs is missing
- source/timewarp-terminal/type-stem-identifier-attribute.cs is missing
- .editorconfig lacks "NavigationManager.NavigateToCore"
- .editorconfig lacks "NavigationManager.SetNavigationLockState"
- .editorconfig lacks "System.IO.TextWriter.Write"
- .editorconfig lacks "TW0007.excluded_files"
- .editorconfig lacks "TW0001.excluded_files"

Recheck first: in the claimed worktree, test those conditions again before changing anything. When they all hold already, change no product file and write `No product change: already current under repo change spec source-generators-beta24-cleanup` under ## Results.

Release: none. This wave publishes no package: do not bump <Version> for this change, cut a release, or wait for a feed. The task walk's audit still runs; when it bumps a version that was already released (its released-version fix), commit that bump with this change. That bump is not a publish.

## Review

- Round 1: Done

## Notes

Before editing, I checked all 13 file paths and five configuration conditions. Only the two NavigationManager exemptions remained. The sole tracked attribute definition is public. Directory.Packages.props already pins beta.24.

## Results

TimeWarp.SourceGenerators 1.0.0-beta.24 already exempts NavigationManager.NavigateToCore and NavigationManager.SetNavigationLockState from TWA0055. Removed those two entries and their comment from the template's .editorconfig. All eight other exemptions retain their original order. The public TypeStemIdentifierAttribute is unchanged.

### How to validate

- Smoke by comparing the TWA0055 exemption list with the base and checking the 18 conditions from task.md. Expect only the two NavigationManager entries and their comment to disappear. All conditions passed locally.
- `./bin/dev build` passed with zero errors and zero warnings, including compilation of the navigation overrides.
- Run `./bin/dev test` with all eight paths below in one call. These are project tests without standalone JARIBU_MULTI guards. Expect all 51 tests to pass. All passed with none skipped.
  - `tests/container-apps/web/web-spa-integration-tests/features/profiles/sign-out-state-tests.cs` passed (2 tests).
  - `tests/container-apps/web/web-spa-integration-tests/features/profiles/profile-state-tests.cs` passed (6 tests).
  - `tests/container-apps/web/web-spa-integration-tests/features/identity/sign-in-state-tests.cs` passed (17 tests).
  - `tests/container-apps/web/web-spa-integration-tests/features/application/unsaved-changes-state-tests.cs` passed (6 tests).
  - `tests/container-apps/web/web-spa-integration-tests/features/identity/passkey-ceremony-failure-tests.cs` passed (5 tests).
  - `tests/container-apps/web/web-spa-integration-tests/features/admin/roles/role-form-save-navigation-tests.cs` passed (2 tests).
  - `tests/container-apps/web/web-spa-integration-tests/features/application/form-draft-state-tests.cs` passed (12 tests).
  - `tests/container-apps/web/web-server-integration-tests/features/identity/account-lock-circuit-handler-tests.cs` passed (1 test).
- `./bin/dev template-smoke` passed. SmokeDefault and Contoso.Shop contained the same eight exemptions after namespace substitution.
- `ganda repo audit --fix` passed with 50 checks passing, zero failures and one written-paths warning for 43 unmatched paths.

### Review disposition

- Round 1, effort 1, roster `general`, commit `004721b13`: clean. No findings (bug 0, suggestion 0, nit 0).
- The reviewer read the diff and the recorded results and ran no gates. The restored beta.24 analyzer contains the `NavigateToCore` and `SetNavigationLockState` names; beta.23 does not.
- Artifacts: `review/review-framework.md` and `review/round-1/`.
