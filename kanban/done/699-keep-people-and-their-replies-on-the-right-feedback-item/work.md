## Goal (implementer restatement)

Keep people and their replies on the right feedback item
- Start by reproducing each finding with a failing test. If one does not reproduce, record why and change nothing for it.
- Never show or reply to an item whose id is not the one in the address. When opening fails, for any reason, show an error and no item.
- State handlers rebuild from before the action when a request throws, so clearing inside the same action is undone. Clear before it, or turn the exception into a normal failure.
- Delete both navigations. The command palette goes to `/Feedback` itself.
- Keep the report form in place while it sends, with the spinner beside it. Remove the loading swap from the filter section only. Do not change `Section` for every page.
- Reproduce each finding and record the result.
- Tests for the filer and admin pages: open A, then fail to open B with a 500 and with a thrown request. No item is shown and nothing can be sent to A.
- Test: leave before each answer arrives. The address stays where the person went.
- Browser test: send one report, then paste a picture into the next.
- Browser test: type in the review search, pause, and keep typing in the same focused box.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.
- Feedback is only in apps with Postgres. Keep the tests out of the variants that do not contain it.

## Session
- 2026-12-28 — Round 3 M9. Guard feedback tests and their fixture code while retaining other save tests in generated apps without Postgres.
- 2026-12-28 — Integrated origin/master 5d40c8116 into task 699. Kept the addressed-item guards and per-dispatch reply outcomes, query authentication and opt-in exception handling. Used invocation-scoped agent capture and rendered the save tests with matching route and API data.
- 2026-12-28 — Round 2 fixes for M7 and M8. Check the Postgres-off palette build and report failed reads without changing the addressed thread.
- 2026-12-28 — Fix pass for M1–M6. Protect the current filing and in-flight edits, refresh the active list, correct both Design regions, run the SPA integration project and keep the submit button stationary.

- 2026-12-28 — Read the three challenge reports from task 663 before reproduction.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T21:49:05Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 32bc9aca-4654-4c7e-b76b-efd12009ad32, max-turns 120, artifacts verdict.json — 2026-12-27T21:52:36Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T22:36:18Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T00:07:08Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T00:22:42Z
- Conflict: verify found origin/master (5d40c8116) conflicting in source/container-apps/web/projects/web-spa/features/admin/feedback/pages/FeedbackAdminItemPage.razor, source/container-apps/web/projects/web-spa/features/base/api-handler.cs, source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackItemPage.razor; implement merges that commit and resolves (try 1 of 2) — 2026-12-28T00:07:13Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T00:56:40Z

### Reproduction before production changes

- RR-spa-features-01 — The scripted state tests showed A remained after a filer 500 and after either request threw HttpRequestException. The admin 500 cleared A but had no LoadError. All four browser cases failed the visible error assertion.
- RR-spa-app-08 — Both successful answers replaced Counter with Feedback or Feedback/11111111-1111-1111-1111-111111111111. The palette test with no API answer also failed to reach Feedback.
- RR-spa-features-02 — After the receipt appeared, the next paste failed the attachment count assertion. After “bu” narrowed the table to Filter bug, ToBeFocusedAsync failed.

### Round 1 fixes

- M1 — Before the fix, the scripted successful read replaced the addressed id, and the failed read set LoadError. The handler now checks the live permalink before updating the page. The reply box stays mounted when a thread is already visible.
- M2 — Holding the receipt and editing the next draft reproduced a null title. Success now resets only unchanged fields and removes previews only for ids on the receipt.
- M3 — A second palette command on the list made zero requests. The runner now executes the command on that page and navigates from elsewhere.
- M4 — Updated the role navigation and command runner Design regions, plus the draft reset documentation.
- M5 — The validation plan includes the entire SPA integration project.
- M6 — The spinner precedes the submit button in the right-aligned row.

## Results

Feedback item pages check the address before showing a filing or sending a reply. Both pages clear the previous item and show an error when the requested filing fails to load. Agent reads of other filings leave the visible thread and reply box intact. Failed reads notify the person and return a generic error to the agent. The palette opens the list directly or refreshes it in place. Late responses no longer navigate. The form keeps edits made during submission, the spinner sits to the left of the button, and review searches retain focus during refreshes. Generated apps without Postgres keep the shared save tests and omit feedback-specific cases and fixtures.

### How to validate

- Smoke with an isolated Aspire instance and Postgres. The default ports were occupied, so I used `Postgres__UseDataVolume=false AI__ApiKey='' aspire run --isolated` and Playwright CLI with the first virtual passkey.
- File a report, then paste an image without navigating away. Expect a [receipt](evidence/feedback-list-page.png) and [an attachment in the next draft](evidence/feedback-list-page-paste.png).
- Open the [filing](evidence/feedback-item-page.png) and [admin view](evidence/feedback-admin-item-page.png), then open a missing id in each. Expect [filer](evidence/feedback-item-page-error.png) and [admin](evidence/feedback-admin-item-page-error.png) errors with no old item or reply controls.
- Type “Sea”, pause for filtering, then type “rch” without clicking. Expect [Search in the focused box](evidence/feedback-admin-list-page.png).
- `./bin/dev build` passed with 0 warnings and 0 errors after qualifying the Jaribu input attributes to resolve TW0007.
- Ran the three project test files together with `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/feedback-admin-state-tests.cs tests/container-apps/web/web-spa-playwright-tests/feedback-attachment-playwright-tests.cs tests/container-apps/web/web-spa-playwright-tests/feedback-attachment-admin-playwright-tests.cs`. These are csproj suites without standalone JARIBU_MULTI guards.
  - `feedback-admin-state-tests.cs` passed 17/17 including both late responses, failures for each role and the palette route.
  - `feedback-attachment-playwright-tests.cs` passed 8/8 including the next paste and four failed opens.
  - `feedback-attachment-admin-playwright-tests.cs` passed 4/4 on retry with `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/feedback-attachment-admin-playwright-tests.cs`. Search passed on both runs. Chromium reported ERR_NETWORK_CHANGED during sign-in for the sort test in the combined run.
- `ganda repo audit --fix` passed 50 checks with 0 failures. The written-paths warning lists 43 unmatched paths outside this task.

#### Round 1 fix validation

- `./bin/dev build` passed with 0 errors and 0 warnings.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/{admin/feedback-admin-state,feedback/feedback-list-dirty,application/command-palette,application/command-palette-navigation,application/catalog-agent-relay,application/catalog-agent-feedback-page-context}-tests.cs tests/container-apps/web/web-spa-playwright-tests/feedback-attachment-{,admin-}playwright-tests.cs` ran the following project files in sequence. None has a standalone JARIBU_MULTI guard. The CLI groups files by test class.
  - `feedback-admin-state-tests.cs` passed 19/19.
  - `feedback-list-dirty-tests.cs` passed 4/4.
  - `command-palette-tests.cs` passed in the shared 49/49 palette class.
  - `command-palette-navigation-tests.cs` passed in the same class.
  - `catalog-agent-relay-tests.cs` ran in the shared agent class. The isolated class passed 46/64, with InvalidProgramException in generated mediator dispatch under coverage as in task 694. All passed in the project run below.
  - `catalog-agent-feedback-page-context-tests.cs` hit that exception in NoteComposer during the isolated run and passed in the project run.
  - `feedback-attachment-playwright-tests.cs` passed 8/8.
  - `feedback-attachment-admin-playwright-tests.cs` passed 4/4 with `./bin/dev test --no-build tests/container-apps/web/web-spa-playwright-tests/feedback-attachment-admin-playwright-tests.cs` after Chromium ERR_NETWORK_CHANGED prevented module loading in the sort test on the first run.
- `./bin/dev test --no-build --project web-spa-integration-tests` passed 802/802 with coverage, 0 failed and 0 skipped.

- Live Playwright CLI smoke exposed a focused Details edit that had not reached the model before blur. Both text fields now bind on input. After that change the build again passed with zero warnings and errors and the full SPA project again passed 802/802.
- `./bin/dev test --no-build tests/container-apps/web/web-spa-integration-tests/features/feedback/feedback-list-dirty-tests.cs tests/container-apps/web/web-spa-playwright-tests/feedback-attachment-playwright-tests.cs` exercised the focused edit fix.
  - `feedback-list-dirty-tests.cs` passed 4/4.
  - `feedback-attachment-playwright-tests.cs` passed 9/9 with `./bin/dev test tests/container-apps/web/web-spa-playwright-tests/feedback-attachment-playwright-tests.cs` after switching the new test to the existing helper that waits for Submit to stay enabled. The first direct click timed out waiting for a receipt.
- Smoke by holding the POST and editing both text fields while [sending](evidence/feedback-list-page-sending.png). Expect [the same draft above the receipt](evidence/feedback-list-page.png). Playwright checked both values and the unchanged horizontal button position. Run [List my feedback](evidence/command-palette.png) on the list and expect a successful GET without navigating. Open the receipt and expect the [reply box](evidence/feedback-item-page-reply.png) under that filing.

- `ganda repo audit --fix` passed 49 checks with 0 failures. The two notices covered the live task 700 claim and 46 unmatched written paths.

#### Round 2 fixes

- M7 — The palette discards the path when feedback is absent. The first matrix run also exposed IDE2003 after template generation stripped directives and missing JSON attributes in Postgres-off principal and chat contracts. Added the blank line and made the shared serialization import unconditional.
- M8 — Smoke by opening B while viewing A and returning a 500 for B. Expect one shell error, a generic error in the agent result, and no change to A, its status, thread or LoadError. The agent envelope still marks dispatch complete, with the failure in the result as for a refused screenshot.
- `./bin/dev build` passed with 0 warnings and 0 errors after correcting the test variable name flagged by TWA0023.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/feedback-admin-state-tests.cs` passed 19/19, including the failing read and both palette paths. This project test has no standalone JARIBU_MULTI guard.
- `./bin/dev template-smoke --matrix` passed all eight variants, including SmokeNoPostgres, after the generation fixes.
- `ganda repo audit --fix` passed 50 checks with 0 failures. The written-paths warning reported 43 unmatched paths.

#### Verify conflict resolution

- Smoke by filing a report in isolated Aspire and opening its [filer](evidence/feedback-item-page.png) and [admin](evidence/feedback-admin-item-page.png) links. Expect the same filing and reply controls on both pages. Playwright CLI confirmed both on the same receipt.
- `./bin/dev build` passed with 0 errors and 0 warnings after adapting the agent test to CaptureAsync and awaiting Send.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/{admin/feedback-admin-state,base/api-handler-nested-dispatch,base/save-outcome}-tests.cs tests/container-apps/web/web-spa-playwright-tests/feedback-attachment-playwright-tests.cs` ran these project suites without standalone JARIBU_MULTI guards.
  - `feedback-admin-state-tests.cs` passed 19/19.
  - `api-handler-nested-dispatch-tests.cs` passed 1/1.
  - `save-outcome-tests.cs` passed 25/25 with `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/base/save-outcome-tests.cs` after fixing two tests that invoked reply on an unaddressed page and never reached the API.
  - `feedback-attachment-playwright-tests.cs` passed 9/9.
- `ganda repo audit --fix` passed 49 checks with 0 failures. Notices covered the live task 703 claim and 43 unmatched written paths.

#### Round 3 fix validation (M9)

- Smoke by generating SmokeNoPostgres after the merge. Expect the SPA test project to compile with 19 shared save tests and no feedback types. The first smoke exposed IDE2000 in both test files when generation removed feedback blocks. Moved the blank lines inside the guards.
- Both files are project tests without standalone `#if !JARIBU_MULTI` guards. The dev CLI selected both classes in one run.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/ask-rejection-tests.cs tests/container-apps/web/web-spa-integration-tests/features/base/save-outcome-tests.cs` passed both suites.
  - `ask-rejection-tests.cs` passed 8/8.
  - `save-outcome-tests.cs` passed 25/25, including all six feedback tests.
- `./bin/dev template-smoke --variant SmokeNoPostgres` passed after the spacing fix. Verified 19 save tests and 7 ask-rejection tests remain in the generated files. The generated solution and dev build passed, as did the standalone tests and Jaribu suites (601 web, 14 API, 18 common).
- `ganda repo audit --fix` passed 50 checks with 0 failures. The written-paths warning reported 43 unmatched paths.

### Review disposition

- Clean after four rounds with one general reviewer (effort 3 in round 3, effort 2 in round 4).
- Final counts are 4 bugs, 3 suggestions and 2 nits, all fixed. None is open or wontfix.
- Findings are in `review/round-1/` through `review/round-4/`, and the budget is in `review/review-framework.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
- Round 2: Blocked — open M7, M8
- Round 3: Blocked — open M9
- Round 4: Done
