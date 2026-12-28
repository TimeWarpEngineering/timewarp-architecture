## Session

2026-12-28, implementer-codex, uncapped. Read both task 663 challenges.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T00:17:07Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 3152a757-be09-4bf3-a49e-e45d3742ada5, max-turns 120, artifacts verdict.json — 2026-12-28T00:19:49Z

- Fix pass 2, 2026-12-28, implementer-codex, uncapped. Address M1 and M2 against the goal below.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T00:29:11Z

## Goal (implementer restatement)

Run the two tests that never run and give test hosts the app's own settings
- Reproduce each finding and record the result.
- Return `Task` from both tests and show that they appear in the run.
- Test: start the web server without an override and expect the values from its `appsettings.Development.json`.
- Run every suite that uses the shared host, and record any test that only passed because of the wrong settings.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.
- Start by reproducing each finding with a failing test. If one does not reproduce, record why and change nothing for it.
- Both tests run and pass.
- A test method that would be skipped for its return type is reported. The check belongs in Jaribu. If it needs a Jaribu change, describe it in the results for a separate task there, and do not build a second check here.
- A test host uses the hosted server's own settings. A test that needs an override gives it its own file name, and it loads before environment variables.
- Keep the metered capability's `PostConfigure` in the tests until a test shows that it is not needed.

## Reproduction

- RR-tests-01. Before the signature changes, `./bin/dev test --project web-server-integration-tests --filter-method Registration_Should_Match` failed with MTP exit 8 and zero tests. Neither plain void method produced a warning.
- RR-tests-03. Before the host change, `./bin/dev test --project timewarp-testing-tests --filter-method Should_Use_Web_Development` failed because Web had two appsettings.json sources. The output copy matched source/container-apps/yarp/appsettings.json by SHA-256 (42330ca752f54555197d55d6767199b948911c4dfc9f87d9b87df3c4741deccc). Both Development flags were true even then. The source count detects the extra file regardless of which server wins the copy.
- The shared host consumers with authored overrides are Web Server integration and SPA Playwright. SPA integration uses a separate host and its settings file stays in place.

## Results

Jaribu now runs both OpenAPI registration checks. The shared test host reads each server's own configuration and accepts an optional `appsettings.<assembly>.test.json` from the test output before environment variables. Web integration and Playwright use the Web-specific file. Regression tests cover Web's Development flags, the single base settings source and override precedence. The metered fixture retains its explicit PostConfigure.

### How to validate

- Smoke with `./bin/dev build`. Passed with 0 warnings and 0 errors after correcting IDE2003 in the bearer test.
- Run `./bin/dev test source/container-apps/web/features/metered-capability/invoke-metered-capability/invoke-metered-capability-tests.cs tests/common/timewarp-testing-tests/host-graph-factory-tests.cs tests/container-apps/web/web-server-integration-tests/features/identity/agent-token-options-binding-tests.cs tests/container-apps/web/web-server-integration-tests/features/identity/passkey-host-selection-tests.cs tests/container-apps/web/web-server-integration-tests/features/identity/web-authn-options-binding-tests.cs tests/container-apps/web/web-server-integration-tests/link-preview-meta-tests.cs tests/container-apps/web/web-server-integration-tests/open-api-bearer-security-tests.cs tests/container-apps/web/web-server-integration-tests/open-api-operation-security-tests.cs`. All eight selections passed. The two runfiles use JARIBU_MULTI guards. The other six are project tests run by class filter.
  - `source/container-apps/web/features/metered-capability/invoke-metered-capability/invoke-metered-capability-tests.cs` passed (7 tests).
  - `tests/common/timewarp-testing-tests/host-graph-factory-tests.cs` passed (4 tests).
  - `tests/container-apps/web/web-server-integration-tests/features/identity/agent-token-options-binding-tests.cs` passed (1 tests).
  - `tests/container-apps/web/web-server-integration-tests/features/identity/passkey-host-selection-tests.cs` passed (6 tests).
  - `tests/container-apps/web/web-server-integration-tests/features/identity/web-authn-options-binding-tests.cs` passed (3 tests).
  - `tests/container-apps/web/web-server-integration-tests/link-preview-meta-tests.cs` passed (4 tests).
  - `tests/container-apps/web/web-server-integration-tests/open-api-bearer-security-tests.cs` passed (16 tests).
  - `tests/container-apps/web/web-server-integration-tests/open-api-operation-security-tests.cs` passed (7 tests).
- Smoke with `./bin/dev test --no-build --project web-server-integration-tests --filter-method Registration_Should_Match --verbose`. Expect and observed 2 passed, 0 failed, 0 skipped. The only matches are `Registration_Should_MatchTheSeedAndTheAgentTokenScheme` and `Registration_Should_Match_The_Identity_Session_Scheme`.
- Expect Web with no test file to read TipOptions:Enabled and MeteredCapabilityOptions:Enabled as true with one base settings file. With the Web override, expect Integration Test RP and a later environment provider.
- `./bin/dev test --no-build --project timewarp-testing-tests,api-jaribu-tests,web-jaribu-tests,web-server-integration-tests,web-spa-playwright-tests,yarp-integration-tests` ran every shared-host suite. API Jaribu 14/14, timewarp-testing 19/19, YARP 19/19, Web Jaribu 698/698, Web Server integration 780/780. Playwright initially passed 68/71. No test was found to rely on another server's base settings.
- `./bin/dev test --no-build --project web-spa-playwright-tests --filter-method Pages_Should_ShowTheGrant_And_TheLinkedAgent` passed in isolation after Chromium reported ERR_NETWORK_CHANGED.
- `./bin/dev test --no-build --project web-spa-playwright-tests --filter-method ReplyAndNoteBoxes_Should_FillTheirField_And_Resize` passed in isolation after a timeout waiting for .twe-appbar.
- The third Playwright failure was the existing screenshot path guard (also seen in 565-004). Four dev CLI tests used simulated Git paths that the guard identified as filesystem paths. The initial workaround derived the prefix from the push exclusion. M1 below supersedes that workaround.
- The final `./bin/dev build` passed with 0 errors and 0 warnings after moving the fixture import to global-usings.cs.
- `./bin/dev test --no-build tests/tools/dev-cli-tests/{green-key,release-packages,template-package-paths,workflow-path-classes}-tests.cs tests/container-apps/web/web-spa-playwright-tests/screenshot-path-guard-tests.cs` passed all 16 class selections. All five files are project tests without a standalone guard.
  - green-key-tests.cs passed (4 classes).
  - release-packages-tests.cs passed (3 classes).
  - template-package-paths-tests.cs passed (1 class).
  - workflow-path-classes-tests.cs passed (7 classes).
  - screenshot-path-guard-tests.cs passed (1 class). All 71 Playwright cases passed across the initial run and targeted retries.
- `ganda repo audit --fix` passed 49 checks, 0 failed, 2 warnings reported (another active walk on 699 and written-paths with 43 unmatched paths).

#### Round 1 fix pass

- `./bin/dev build` passed with 0 errors and 0 warnings.
- Smoke with `./bin/dev test --no-build tests/tools/dev-cli-tests/{green-key,release-packages,template-package-paths,workflow-path-classes}-tests.cs tests/container-apps/web/web-spa-playwright-tests/screenshot-path-guard-tests.cs tests/container-apps/web/web-server-integration-tests/features/program-104-sunny-paths-tests.cs source/container-apps/web/features/metered-capability/invoke-metered-capability/invoke-metered-capability-tests.cs`. Expect the guard to accept the literal Git inputs and both paid-surface fixtures to pass with their existing PostConfigure settings. All 18 selections passed. Only the last file has a standalone JARIBU_MULTI guard. The CLI ran the other six by project class filter.
  - green-key-tests.cs passed (4 classes).
  - release-packages-tests.cs passed (3 classes).
  - template-package-paths-tests.cs passed (1 class).
  - workflow-path-classes-tests.cs passed (7 classes).
  - screenshot-path-guard-tests.cs passed (1 class).
  - program-104-sunny-paths-tests.cs passed (1 class).
  - invoke-metered-capability-tests.cs passed (1 runfile).
- `ganda repo audit --fix` passed 49 checks with 0 failures and 2 warnings (active task 699 and 43 unmatched written paths).

### Review

- Round 1, effort 2, roster general, reviewed `bdd85b76b`. Open: M1 (bug, dev CLI test literals split so the screenshot path guard no longer matches them) and M2 (suggestion, stale Design comment in `program-104-sunny-paths-tests.cs`). The fix pass below addresses both findings. Files are under `review/round-1/`.

- M1. Restored the four classifier files to their merge-base contents and removed WorkflowPathFixture and its global import. The guard documents and excludes just those four exact relative paths because the strings are Git inputs. All other dev CLI files remain in the scan.
- M2. Corrected the Program 104 Design region to explain why the fixture pins its paid surfaces independently of Development defaults. PostConfigure is unchanged.
- Round 2, effort 2, roster general, reviewed the fix delta at `689c0260c`. M1 (bug) and M2 (suggestion) are fixed, with no new findings. Final counts: 0 open, 2 fixed, 0 wontfix. Disposition: clean. Files are under `review/round-2/`.

### Jaribu follow-up

In a separate Jaribu task, extend IsNearMissTest in registered test classes to report a public static plain void test method alongside async void. Warn by default and fail with strictSignatures, including through the MTP adapter. Cover both modes with a registered class containing a valid Task test and a plain void test, including selection by method name. Exclude registration and lifecycle hooks and distinguish intentional helpers. No duplicate discovery check was added here.

## Review

- Round 1: Blocked — open M1, M2
- Round 2: Done
