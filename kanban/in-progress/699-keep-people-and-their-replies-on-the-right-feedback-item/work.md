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

## Session

- 2026-12-28 — Read the three challenge reports from task 663 before reproduction.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T21:49:05Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 32bc9aca-4654-4c7e-b76b-efd12009ad32, max-turns 120, artifacts verdict.json — 2026-12-27T21:52:36Z

### Reproduction before production changes

- RR-spa-features-01 — The scripted state tests showed A remained after a filer 500 and after either request threw HttpRequestException. The admin 500 cleared A but had no LoadError. All four browser cases failed the visible error assertion.
- RR-spa-app-08 — Both successful answers replaced Counter with Feedback or Feedback/11111111-1111-1111-1111-111111111111. The palette test with no API answer also failed to reach Feedback.
- RR-spa-features-02 — After the receipt appeared, the next paste failed the attachment count assertion. After “bu” narrowed the table to Filter bug, ToBeFocusedAsync failed.

## Results

Feedback item pages check the address before showing a filing or sending a reply. Both open actions clear the previous item and show an error on HTTP or transport failure. The command palette opens the list directly, so late responses no longer move the user. The report form stays mounted beside its submit spinner, and review searches retain focus during refreshes.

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

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
