## Goal (implementer restatement)

Verify and fix two possible leaks of private chats and API keys
The review left three privacy findings unverified, because the reviewer corrected each claim and nobody checked the correction. Reproduce each one against current code, then fix what is confirmed.
1. **RR-authz-02:** when a user has saved their own chat key and it cannot be read, Ask may send their chat to the site's provider without telling them.
2. **RR-spa-core-03:** a screenshot taken while a pasted API key is shown may contain the key in readable form.
3. **RR-spa-features-14:** when someone signs in as another person on the developer Passkeys page, the first person's data stays in memory and may be shown to the second.

Write a failing test for each finding first. If a finding does not reproduce, record why and make no change for it.

If RR-authz-02 is confirmed:
- The site key is used only when the user has no saved key.
- A saved key that cannot be read resolves to no target. The turn is refused and tells the user to replace the key on Profile.
- A storage failure is reported as the existing 503 `StorageFailed` problem, and the chat is not sent. `GetStatusAsync` reports it the same way, not as `NeedsReplacement`.
- The Off and Required modes and the host key keep their current behavior.

If RR-spa-core-03 is confirmed:
- The API key field in `ChatTargetEditor.razor` is always masked in a capture, whether the key is shown or hidden. `data-no-capture` on that `FluentTextInput` is the expected fix.
- Check the other fields that can show a secret in plain text, and mask them too.

If RR-spa-features-14 is confirmed:
- When the signed-in person changes without a reload, clear every state that holds a person's or an administrator's data, in the place that already reacts to that change.
- Choose a form in which a new state cannot be forgotten, or add a check that fails when one is.


- Resolver test: Allow mode, no host key, a readable site key, and a user row that is not a chat target. Expect no target and no call to the site provider.
- Resolver test: the user read fails with a storage error and the site read succeeds. Expect `StorageFailed` and no use of the site key.
- Browser test: paste a key, show it, capture the page, and assert that the field is masked in the PNG.
- State test: sign in as a second person with `StayOnPage`. None of the first person's data remains.
- Fix each confirmed finding, and record the verdict for all three in the results.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

Use synthetic keys only. Never write a real key to a test, a log or a screenshot.

## Session

- 2026-12-27. Verify each finding with synthetic data before changing production code.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T15:41:13Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session e9ead723-a679-4d3b-8bca-2ca3a8099cda, max-turns 120, artifacts verdict.json — 2026-12-27T15:44:53Z

- Fix pass 2. M1 restore session, outcome, shell navigation and WebMCP after reset. M2 retain the new registration nickname prompt. M3 exercise both handlers for replacement and storage failures.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T16:13:52Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T16:34:05Z
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T16:36:38Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T17:13:14Z

## Reproduction

- Read the three task 663 round-one challenges. Ran the new checks before changing production code with `./bin/dev test source/container-apps/web/features/agent-chat/user-chat-target-tests.cs tests/container-apps/web/web-spa-playwright-tests/chat-target-editor-playwright-tests.cs tests/container-apps/web/web-spa-integration-tests/features/identity/sign-in-state-tests.cs`.
- RR-authz-02 confirmed. Both a malformed personal row and a timeout unprotecting only the personal row selected Site instead of None. Required already refused the malformed row. The tests stop at resolution and never contact a provider.
- RR-spa-core-03 confirmed. Chromium decoded the app capture with the eye on and the field interior failed the solid mask check. The prior hidden-field check also failed the whole-field assertion. Searched the other inputs and reveal controls. No other field exposed a full credential. Key suffixes and account identifiers are display metadata.
- RR-spa-features-14 confirmed. The real session provider notified the mounted listener, the reference picker adopted the second principal without navigation, and feedback still held the first person's marker. The final test uses a real admin search action as the marker and checks the cache instances, including feedback when postgres is enabled. A same-principal notification must preserve the search.

## Results

Confirmed and fixed RR-authz-02, RR-spa-core-03 and RR-spa-features-14. Ask now uses the site target in Allow only when the user has no saved target. An unreadable target prompts replacement on Profile, and a failed storage read returns the existing 503 problem. The shared editor masks the API key in captures with either eye setting. Changing away from a signed-in principal resets the SPA store, releases the Ask agent and drops the transcript before fetching the next session's data. New store states participate automatically. StayOnPage passkey ceremonies complete action tracking and wait for the cookie read so the listener resets the store before the handler publishes success and saves the new credential for the nickname prompt. The listener restores session status, the browser's navigation choice and the page summary. Settings and Passkeys now prefill the nickname with the provider name or the Passkey fallback.

### How to validate

- Smoke with a synthetic personal key and a readable site target under Allow. Test a missing row, an invalid payload and a timeout during the user read. Expect site fallback only for the missing row, a Profile replacement hint for invalid data, and StorageFailed for a timeout. Check the existing host, Off and Required cases.
- Smoke with the eye on and off in [Admin AI](evidence/chat-target-editor.png) and [Profile](evidence/profile.png). Expect a solid gray field in the [app capture](evidence/admin-ai.png) and readable surrounding labels. The browser test decodes actual PNG pixels.
- Smoke by refreshing the same session, then signing in as a second account on [Passkeys](evidence/authentication-state-listener.png). Expect no navigation, a retained search on refresh, and fresh personal and administrative state and conversation on account change.
- Ran `DcpPublisher__RandomizePorts=true Postgres__UseDataVolume=false AI__ApiKey='' ./bin/dev run` and Playwright CLI with a virtual passkey, an isolated database and a synthetic input. Captured both editors and the developer sign-in surface. The fix pass also exercised an account switch in Chromium.
- `./bin/dev build` passed with 0 errors and 0 warnings after correcting TWA0023 names.
- One combined `./bin/dev test source/container-apps/web/features/agent-chat/user-chat-target-tests.cs source/container-apps/web/features/agent-chat/list-user-chat-target-models/list-user-chat-target-models-tests.cs tests/container-apps/web/web-spa-integration-tests/features/identity/sign-in-state-tests.cs tests/container-apps/web/web-spa-integration-tests/features/identity/stay-on-page-tests.cs tests/container-apps/web/web-spa-playwright-tests/chat-target-editor-playwright-tests.cs` passed all 37 tests across four suites. A duplicate invocation started while recording the command and was stopped during project preparation.
- `user-chat-target-tests.cs` passed 17 tests, including the two Allow refusals with zero site reads.
- `user-chat-target-harness-tests.cs` is a helper included by the preceding runfile and passed with it.
- `list-user-chat-target-models-tests.cs` passed 2 tests.
- `sign-in-state-tests.cs` passed in the 17-test integration class, a project test without a standalone guard.
- `stay-on-page-tests.cs` passed as part of that same project class, without a standalone guard.
- `chat-target-editor-playwright-tests.cs` passed 1 test in the browser project, without a standalone guard.
- `ganda repo audit --fix` passed with 50 checks, 0 failures and one advisory from written-paths for 42 unmatched paths. No automatic edits.

#### Fix pass 2 validation

- M1 and M2 smoke. Sign in on Passkeys and then register another passkey while signed in. Expect a fresh store, an authenticated session, a visible success outcome and the new credential selected for renaming. The renderer test delays the session response, then exercises the page's follow-up actions.
- M3 smoke. With Allow and a readable site key, try a malformed personal row and a personal storage timeout through both handlers. Expect the Profile replacement hint for members and admins without an Admin hint, or the same 503 StorageFailed problem from both handlers. The test fails if CompleteAsync is called.
- `./bin/dev build` passed with zero warnings and errors after fixing CA1849, BL0013, CA1508, IDE0008 and TWA0023.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/identity/{sign-in-state-tests,stay-on-page-tests}.cs tests/container-apps/web/web-server-integration-tests/features/agent-chat/ai-chat-upstream-policy-tests.cs source/container-apps/web/features/agent-chat/{complete-agent-chat/complete-agent-chat-tests,get-agent-chat-configuration/get-agent-chat-configuration-tests}.cs` passed all four suites.
- `sign-in-state-tests.cs` passed in the 17-test SPA project class (no standalone guard).
- `stay-on-page-tests.cs` passed in that class (no standalone guard).
- `ai-chat-upstream-policy-tests.cs` passed all 6 tests in the server project class (no standalone guard).
- `ai-chat-upstream-fixture.cs` is a helper compiled into the server project and exercised by that class.
- `complete-agent-chat-tests.cs` passed 22 tests.
- `get-agent-chat-configuration-tests.cs` passed 12 tests.

- Browser smoke with `DcpPublisher__RandomizePorts=true Postgres__UseDataVolume=false AI__ApiKey='' ./bin/dev run` and Playwright CLI. The first switch exposed a NoElements notification because resetting during a tracked ceremony removed the active action. Moved StayOnPage completion to PostPipelineNotification, after tracking ends. Rebuilt and reran all four suites. Chromium then confirmed the principal changed without a document reload, with [authenticated status and success](evidence/authentication-state-listener.png) and no tracking warning.
- Registered again while signed in. The isolated administrator granted the new account Developer via the local role API before delivering the registration response so it retained access to /Passkeys. The [new credential nickname editor](evidence/passkeys-page.png) opened with Save and Cancel on the same document.

- `ganda repo audit --fix` passed 50 checks with zero failures and one written-paths advisory for 42 unmatched paths. No automatic edits.

### Fix pass 3 validation

- M4 fixed both Razor string bindings. M5 corrected the client and sign-in Design regions to explain why CeremonyCompletedHandler notifies after tracking ends for StayOnPage.
- `./bin/dev build` passed with 0 warnings and 0 errors after correcting TWA0023 in the new test.
- Ran both project test files together with `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/application/settings-page-passkey-buttons-render-tests.cs tests/container-apps/web/web-spa-integration-tests/features/identity/stay-on-page-tests.cs`. Neither has a standalone guard.
- `settings-page-passkey-buttons-render-tests.cs` passed 4 tests. Rendering both pages with a pending credential showed Test Provider in the nickname input.
- `stay-on-page-tests.cs` passed in the 17-test SignInActions class.
- Smoke with `DcpPublisher__RandomizePorts=true Postgres__UseDataVolume=false AI__ApiKey='' ./bin/dev run` and Playwright CLI. Add a virtual passkey on [Settings](evidence/settings-page.png) and register a new account on [Passkeys](evidence/passkeys-page.png), granting Developer before delivering the registration response. Expect the provider name when supplied. Chromium supplied no label, and both inputs showed the expected Passkey fallback. Registration stayed on the same document.
- `ganda repo audit --fix` passed 50 checks with 0 failures and one written-paths advisory for 43 unmatched paths.

- Evidence correction. SettingsPage and PasskeysPage have no inline @page directive. Renamed their Chromium screenshots to match the component filenames and checked every evidence link against the manifest. The product and test files are unchanged from 193d483e0.
- After the screenshot renames, `ganda repo audit --fix` passed with 49 checks and zero failures. It reported 42 unmatched paths and a separate live walk for task 681.

### Fix pass 4 validation

[CI integration run 52138979733](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/runs/52138979733/job/161228623121) failed 18 SPA tests. Every dispatched action constructed CeremonyCompletedHandler, including in hosts without an AuthenticationStateProvider. Resolve the required provider only for a successful StayOnPage ceremony.

- Smoke by dispatching actions without a session provider and completing a passkey ceremony with one. Expect normal state updates without spurious errors and a session reset before success on an account switch.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/{admin/ai/clear-chat-target-confirmation,admin/roles/role-state-contract-actions,analytics/track-event-behavior,counter/counter-js-dispatch,profiles/profile-state,identity/sign-in-state,identity/stay-on-page}-tests.cs` passed 41 tests across six classes, including all 18 failures. These are project tests without standalone guards.
- `clear-chat-target-confirmation-tests.cs` passed 2 tests.
- `role-state-contract-actions-tests.cs` passed 8 tests.
- `track-event-behavior-tests.cs` passed 3 tests.
- `counter-js-dispatch-tests.cs` passed 5 tests.
- `profile-state-tests.cs` passed 6 tests.
- `sign-in-state-tests.cs` passed in the 17-test SignInActions class.
- `stay-on-page-tests.cs` passed in the same SignInActions run.
- `ganda repo audit --fix` passed 50 checks with zero failures and one written-paths warning for 42 unmatched paths.

### Review

- Round 1 (effort 2, axis general, Claude Opus 5.6) on 7d8c2ebb2: 2 bugs and 1 suggestion open. Fix pass needed for M1, M2, M3. No disposition yet. Findings are in `review/round-1/`.
- The goal restatement matches the task. No misread.
- Round 2 (effort 2, axis general, Claude Opus 5.6) on 8505603c0: M1, M2 and M3 fixed. New: M4 bug open (the nickname editor is prefilled with the literal text `CredentialsState.PendingNicknameDefault`, visible in evidence/passkeys.png), M5 nit open (stale Design text about who notifies the session provider), M6 nit wontfix (FluentUI keeps a stale nav group height). Fix pass needed for M4, M5. No disposition yet. Findings are in `review/round-2/`.
- Round 3 (effort 2, axis general, Claude Opus 5.6) on 2e27d7a4c: M4 and M5 fixed, no new findings. The round 2 screenshot `passkeys.png` is now `evidence/passkeys-page.png`.
- Round 4 (effort 1, axis general, Claude Opus 5.6) on a491c0efb: reviewed fix pass 4, which resolves the session provider only when a StayOnPage ceremony succeeds. No new findings. The 18 tests that failed in CI run 52138979733 are all in the five files rerun for them. CI has not run on this commit yet.
- Disposition: accepted-exceptions after 4 rounds. 0 open. Bugs: 3 fixed (M1, M2, M4). Suggestions: 1 fixed (M3). Nits: 1 fixed (M5), 1 wontfix (M6). M6 is wontfix because the stale nav group height comes from the FluentUI expand animation and is outside the three privacy findings. Decided by the reviewer. Findings are in `review/round-4/`, scope in `review/review-framework.md`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Round 2: Blocked — open M4, M5
- Round 3: Done
- Round 4: Done
