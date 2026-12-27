## Goal (implementer restatement)

Keep what people typed and show the error when a save or load fails
Several pages treat a failed save as a success. The form closes or resets, and the person loses what they typed. Some pages also show an empty list when the list failed to load.
- **Expired session (core-01).** In the browser-side app, `identity-session-authentication-state-provider.cs` treats an expired or unreadable session as signed out, and `ApiHandler` then skips the action without a message. Saving AI settings wipes the pasted API key, and a reply can lose its draft.
- **Failed saves (features-03).** `ProfilePage.razor:147-151`, `RoleEditForm.razor:67-74`, `AgentLinksPage.razor:87-91` and `AddPasskeyPrompt.razor:90-98` reset or close whatever the result. Answering No to clearing the AI settings (`AiPage.razor:501-505`, `ProfilePage.razor:182-185`) also drops unsaved edits.
- **Expired agent access (features-09).** `AgentLinksPage.razor` describes an expired permission as current. Its editor preselects "Keep", which the server refuses because the date is in the past.
- **Failed loads (features-11).** Agent links, my feedback and roles show an empty list when the first load fails. Agent links can then look as if no agent has access.
- Start by reproducing each finding with a failing test. If one does not reproduce, record why and change nothing for it.
- A person's own save always reaches the server, so an expired session gives the normal error. Background loads may still be skipped. "Could not read the session" is not the same as "signed out".
- Close or reset a form only after a success that the save itself recorded. A failure flag alone is not enough: it misses No, and it is rolled back when the request throws.
- Solve this once, with a result that says success, skipped or failed, instead of a separate flag on each page.
- An expired agent permission says Expired and is not described as current. The editor then offers a new period instead of Keep. A stored permission that the person no longer holds stays selected and visible.
- A list that has never loaded shows an error, not "none yet". A list that has loaded keeps its rows when a later load fails, and shows the error.
- Reproduce each finding and record the result.
- Test each form with a refused save and with a thrown request. The input stays and an error shows.
- Test: the session read fails during a save and during a second reply. The key and the draft stay.
- Test: answer No to clearing the AI settings. Unsaved edits stay.
- Test an expired agent permission: the text, the default choice and a successful save.
- Test a failed first load and a failed later load for each of the three lists.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.
- The failed feedback item page belongs to 699. This task covers only the feedback list.
- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)

## Session

Fix pass 3 follows the goal and items above. Address round 2 M2 by retrying deferred restores without losing newer edits, M6 by retaining both public probes and M7 by correcting both key editor Design notes.

Fix pass 2 follows the goal and each requirement restated above. Round 1 requests M1 through M5 cover membership and policy saves, session failures, manual renames, obsolete flags and the full SPA integration project.

Task 700 implementation in the claimed worktree. Read the four corrected challenge findings from task 663.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T21:45:11Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session ada138d6-2a9e-448d-9e13-39a2185ddbf8, max-turns 200, artifacts verdict.json — 2026-12-27T21:49:07Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T22:06:15Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T22:24:10Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T22:33:58Z

## Reproduction

Before product edits, `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/base/save-outcome-tests.cs` failed all 13 original regression cases.

- RR-spa-core-01 — the browser provider returned an anonymous principal on the scripted session problem. Both key editors reset and a second reply lost its text after a successful first reply.
- RR-spa-features-03 — the profile and role rewrote edits, the grant and nickname editors closed, and both declined clears replaced the draft endpoint. The final suite also exercises a thrown request and a refusal for each form. The profile 401 redirect had to go to keep the form mounted.
- RR-spa-features-09 — an expired approved link lacked Expired. The regression now checks the missing Keep choice, a stored permission absent from the caller's claims, and renewal with a future expiry.
- RR-spa-features-11 — all three initial failures rendered empty copy or the roles table. The tests also load rows successfully and fail the next load in the same store.

### Round 1 reproductions

Before the product fixes, the eight new cases in `base/save-outcome-tests.cs` failed. Authentication reset the edited policy, and a second save lost role permissions, principal roles and both sets of agent scopes. A failed manual rename closed the editor. Restore deleted a stored feedback draft and the authentication listener cleared the adopted principal.

### Round 2 reproductions

Before the fixes, the three new after-render cases in `base/save-outcome-tests.cs` lost the stored key on the first pass. The listener test recorded only GetCurrentSession on the unavailable notification. The two stale key editor notes were confirmed by reading the save and refresh handlers.

## Results

Forms keep their drafts until the matching API action succeeds. Commands reach the server even when the browser cannot read the session. Background queries distinguish a failed session read from a signed-out user. An unreadable session preserves the adopted principal and saved drafts while sign-in methods and chat readiness still load. Feedback, profile and membership forms retry restoration on the next render without overwriting newer edits. Authentication settings, role and principal membership, and manual credential renames now use the same per-request result as other forms. Expired agent grants show Expired and default to a one-day renewal while preserving stored permissions. Agent links, feedback and roles show load errors and keep any previously loaded rows.

### How to validate

- Smoke — refuse a save or throw during transport, decline a key clear, retry an expired grant, and fail a list load before and after a successful fetch.
- Expect — errors leave edits available for retry. Declining a clear sends nothing. Renewal sends a future date and keeps stored permissions. List failures show an error with any existing rows.
- `./bin/dev build` passed with 0 warnings and 0 errors after correcting two analyzer diagnostics.
- Ran the following project-backed Jaribu files together with `./bin/dev test <files> --no-build` from `tests/container-apps/web/web-spa-integration-tests/features/` relative to the repo root. They have no standalone JARIBU_MULTI guard. All 56 tests passed.
  - `base/save-outcome-tests.cs` passed 15
  - `base/api-handler-nested-dispatch-tests.cs` passed 1
  - `profiles/profile-page-prefill-tests.cs` passed 5
  - `agent-links/agent-links-page-revoke-tests.cs` passed 6
  - `admin/ai-page-assistant-draft-tests.cs` passed 13
  - `admin/ai/clear-chat-target-confirmation-tests.cs` passed 2
  - `feedback/feedback-list-dirty-tests.cs` passed 3
  - `admin/feedback-admin-state-tests.cs` passed 11
- `./bin/dev run` found the default resource port 22124 occupied. Used `aspire run --isolated --apphost source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj` with Playwright CLI, a local passkey administrator and scripted responses. See the [capture notes](evidence/readme.md).
  - [add-passkey-prompt.png](evidence/add-passkey-prompt.png)
  - [agent-links-page.png](evidence/agent-links-page.png)
  - [ai-page.png](evidence/ai-page.png)
  - [feedback-admin-item-page.png](evidence/feedback-admin-item-page.png)
  - [feedback-item-page.png](evidence/feedback-item-page.png)
  - [feedback-list-page.png](evidence/feedback-list-page.png)
  - [profile-page.png](evidence/profile-page.png)
  - [role-edit-form.png](evidence/role-edit-form.png)
  - [roles-list-page.png](evidence/roles-list-page.png)
- `ganda repo audit --fix` passed 50 checks with zero failures and one written-paths warning about 42 unmatched paths. No files changed.

#### Round 1 fixes

- Smoke — save role or principal membership successfully, edit again and interrupt the second request. Refuse a policy change or manual rename. Fail a session read during restore and during a session notification, then retry.
- Expect — the edited sets, sign-in policy and nickname remain available with an error. The listener keeps the adopted principal. Restore returns no draft until it can verify ownership, then returns the saved text.
- `./bin/dev build` passed with 0 warnings and 0 errors after preserving the session subscription and fixing test names.
- `./bin/dev test <files> --no-build` ran these four project-backed files together under `tests/container-apps/web/web-spa-integration-tests/features/`. None has a standalone JARIBU_MULTI guard.
  - `admin/feedback-admin-state-tests.cs` passed 11
  - `admin/principal-state-tests.cs` passed 9
  - `admin/roles/role-state-contract-actions-tests.cs` passed 8
  - `base/save-outcome-tests.cs` passed 23 on retry with `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/base/save-outcome-tests.cs`. The first run passed 22. The restore test held a pre-dispatch snapshot, so it now checks the current store before and after the unavailable read.
- `./bin/dev test --project web-spa-integration-tests --no-build` passed 816 of 816 with 0 failures and 0 skipped. This includes all the suites named in M5.
- `aspire run --isolated --apphost source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj` with Playwright CLI, including a fresh run with `Postgres__UseDataVolume=false` for administrator access. See the [capture notes](evidence/readme.md).
  - [authentication-page.png](evidence/authentication-page.png)
  - [principal-detail-page.png](evidence/principal-detail-page.png)
  - [role-detail-page.png](evidence/role-detail-page.png)
  - [settings-page.png](evidence/settings-page.png)
  - [passkeys-page.png](evidence/passkeys-page.png)
- `ganda repo audit --fix` passed 49 checks with 0 failures and 2 warnings. The report noted 47 unmatched paths and the active task 699 kitchen. No files changed.

#### Round 2 fixes

- Smoke — reload a stored feedback or profile draft with the session unavailable. Allow the next session read to succeed. Repeat with a new title typed before recovery. Notify the listener of an unavailable session.
- Expect — the first pass keeps the draft in storage. The next pass restores it only on an untouched form. Sign-in methods and chat readiness are requested while the adopted principal and drafts remain intact.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/base/save-outcome-tests.cs --no-build` passed 25 of 25 with 0 skipped. This project-backed file has no standalone JARIBU_MULTI guard.
- `Postgres__UseDataVolume=false aspire run --isolated --apphost source/container-apps/aspire/projects/aspire-app-host/aspire-app-host.csproj` and Playwright CLI with a local passkey administrator and scripted failures. Refreshed the [feedback](evidence/feedback-list-page.png), [profile](evidence/profile-page.png), [role](evidence/role-detail-page.png) and [principal](evidence/principal-detail-page.png) screenshots. The feedback title survived reload and the failed list request. The session outage itself was exercised by the render tests.
- `ganda repo audit --fix` passed 49 checks with 0 failures and 2 warnings. The report noted 42 unmatched paths and the live task 698-001 kitchen. No files changed.

##### Fix pass 4 verification (M8)

- At `516d3a3ed`, including the draft restore changes in `4a869cd40`, `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test --project web-spa-integration-tests --no-build` passed 818 of 818 with 0 failed and 0 skipped. The following files ran as part of the project. None has a standalone `#if !JARIBU_MULTI` guard.
  - `application/form-draft-state-tests.cs` passed.
  - `application/form-prefill-scope-dirty-tests.cs` passed.
  - `admin/roles/role-detail-dirty-tests.cs` passed.
  - `admin/principals/principal-detail-dirty-tests.cs` passed.
  - `feedback/feedback-list-dirty-tests.cs` passed.
  - `profiles/profile-page-prefill-tests.cs` passed.
- `ganda repo audit --fix` passed 49 checks with 0 failures and 2 warnings. It reported 42 unmatched paths and the active task 699 kitchen. No files changed.

### Review

- Round 1, effort 3, roster general, reviewed commit 7f0667505. The restatement matches the task, so no misread is recorded.
- Open: 2 bugs (M1, M2) and 3 suggestions (M3, M4, M5). There is no disposition yet, because a fix pass is needed. The findings are in `review/round-1/`.
- Round 2, effort 2, roster general, reviewed commit 9faf2bdeb. M1, M3, M4 and M5 are fixed. The restatement still matches the task.
- Open: 1 bug (M2, the pages still delete a stored draft after a deferred restore), 1 suggestion (M6) and 1 nit (M7). There is no disposition yet, because a fix pass is needed. The findings are in `review/round-2/`.
- Round 3, effort 2, roster general, reviewed commit d2bd8d305. M1 through M7 are fixed. The restatement still matches the task.
- Open: 1 suggestion (M8, no recorded run of the existing draft, role, principal, feedback and profile suites after fix pass 3 changed the restore code). No code defect was found. There is no disposition yet, because a fix pass is needed. The findings are in `review/round-3/`.
- Round 4, effort 2, roster general, reviewed commit 42ef947c0. M8 is fixed. The delta since round 3 changes only this kitchen, and the recorded 818 of 818 run covers the draft restore code. The restatement still matches the task.
- Disposition: clean after 4 rounds. 0 open, 8 fixed (2 bugs, 5 suggestions, 1 nit), 0 wontfix. The framework is `review/review-framework.md` and the last merged findings are in `review/round-4/`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5

- Fix pass 2 addressed M1 through M5. The five policy and membership handlers and both credential lists use the dispatch result. The listener and restore path defer on unavailable identity. Removed the redundant policy, membership, feedback and AI flags while retaining the refresh handlers’ flags. The full project run is recorded above.
- Round 2: Blocked — open M2, M6, M7

- Fix pass 3 addressed M2, M6 and M7. All four restore callers defer the clean write until ownership is known. The listener still runs both public loads. The two key editor Design notes now distinguish the page save result from the chat readiness refresh flag.
- Round 3: Blocked — open M8

- Fix pass 4 addressed M8 by recording the full project run after the draft restore changes. No product change was needed.
- Round 4: Done
