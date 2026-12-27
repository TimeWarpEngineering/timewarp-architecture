## Session

- Task 693 implementation in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-27T20:09:21Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 398a2c5e-ac2e-459d-9df4-ed79dacfff88, max-turns 120, artifacts verdict.json — 2026-12-27T20:12:21Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T20:25:06Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T20:37:30Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T20:50:45Z
- Implement oracle: implement-fix-5 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-27T21:06:54Z

## Goal (implementer restatement)

After two accounts merge, old records keep naming the retired account. An administrator who reads such a record sees an id that nobody uses any more, and nothing says who it is now. The admin pages should show the surviving account next to the recorded one. The records themselves do not change.
- Use the lookup from task 678 that follows a merged account to the surviving one, also through several merges. Do not write a second one. Ask once per page, not once per row.
- **Admin, AI:** when the account that set the key was merged, show the surviving account and keep the recorded id visible.
- **Admin, Feedback:** when the author of an entry was merged, say so on that entry, with the surviving account and the recorded id. Other entries look as they do today.
- **Admin, Principals:** the list and the detail page show that an account was merged, and link to the surviving account.
- Show a name only to a caller with `admin.profiles.read`, as `FeedbackOwnerNames` does. Others see ids. The person who filed the feedback still gets no author ids.
- Resolve on the server. The browser does not follow the chain.
- An account that was not merged causes no change on any page.
- Add the resolved account to the three responses, and show it on the pages.
- Test each response with an account that was merged twice, and with one that was not merged.
- Test that a caller without `admin.profiles.read` gets ids and no names.
- Test that the filer's own view of the feedback is unchanged.
- Check the pages in the running app, in light and dark, at a narrow width.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, `dev template-smoke` passes, and `ganda repo audit` passes.
Slices may not reference each other (TWA0009), so the lookup is reached through platform code.

## Review

- Round 1: Blocked — open M1, M2, M3, M4
- Round 2: Blocked — open M5
- Round 3: Blocked — open M6
- Round 4: Blocked — open M7
- Round 5: Done
## Notes

- Round 4 M7 requires keeping both editors hidden until their respective drafts are populated, including Back during a save and reopening a cached account.

- Round 3 M6 requires hiding the previous account’s status and both editors while a pending save delays navigation to the survivor.

- Round 2 M5 covers navigation to the survivor during a pending role or agent scope save. Both saves must leave the requested account open.

- Reused task 678's IPrincipalStore.ResolveSuccessorsAsync through a platform projection. The projection discards self mappings and combines destination ids with the page's existing profile batch. The caller permission check runs before profile access.
- Admin feedback reads and mutations share the same projection. The filer path receives no lookup and omits the null survivor property from JSON.
- The first narrow browser check showed that the grid clipped the second line. The grid now permits multiline cells when a retired account is present. The existing long bootstrap configuration key in the introductory text still clips at this width.
- The browser fixture used a virtual passkey and synthetic records in disposable Postgres, including an unreadable stored key. The AI handler test covers a readable key. No external provider was contacted.

- Round 1 fixes M1–M4 reset role and scope drafts before loading another principal and ignore stale restore results. The regression pauses the load and flushes drafts before checking the survivor’s saved role and empty scope history.
- The agent-token test now calls the admin thread handler. Removed the unused single-owner method and test helper. Feedback timestamps stay with the label, and only multiline grid cells gain vertical padding.

## Results

Admin AI and feedback now show the recorded principal id alongside the final surviving account after a merge. The principal list and detail pages link directly to that account. The server resolves each batch through the existing merge lookup and returns display names only with `admin.profiles.read`. Historical records and the filer's feedback view stay unchanged. Following a survivor link keeps unsaved roles and agent scopes separate for each account. A pending role or agent scope save no longer reopens the previous account after navigation. The previous account’s status and editors disappear as soon as the route changes, even when a save delays the next load.

### How to validate

- Smoke with `DcpPublisher__RandomizePorts=true Postgres__UseDataVolume=false AI__ApiKey='' ./bin/dev run`. Register the first passkey as Administrator. Use a two-step merge with the original id on the site key and one feedback reply, plus an unmerged reply. Open the four pages at 390 × 844 in both themes.
- Expect the recorded id and final account on the key and merged reply. The other reply has no author annotation. Follow both principal links and expect the final account. Without profile access expect ids only. The filer gets neither author nor survivor ids.
- Playwright CLI passed in Chromium. Both retired rows and the original principal detail linked directly to the final account. See the [evidence index](evidence/readme.md).
- AI [light](evidence/ai-page.png) and [dark](evidence/ai-page-dark.png).
- Feedback [light](evidence/feedback-admin-item-page.png) and [dark](evidence/feedback-admin-item-page-dark.png).
- Principals [light](evidence/principals-page.png) and [dark](evidence/principals-page-dark.png).
- Principal detail [light](evidence/principal-detail-page.png) and [dark](evidence/principal-detail-page-dark.png).
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test source/container-apps/web/features/admin/principals/get-principal/get-principal-tests.cs source/container-apps/web/features/admin/principals/list-principals/list-principals-tests.cs source/container-apps/web/features/agent-chat/site-chat-target-tests.cs source/container-apps/web/features/feedback/feedback-owner-name-tests.cs` passed in one invocation.
  - `get-principal-tests.cs` passed 11 tests.
  - `list-principals-tests.cs` passed 14 tests.
  - `site-chat-target-tests.cs` passed 9 tests.
  - `feedback-owner-name-tests.cs` passed 18 tests.
  - `feedback-triage-world-tests.cs` is a shared fixture without a standalone JARIBU_MULTI guard. It ran through the feedback file above.
- `./bin/dev template-smoke` passed for the default generated app, including its build and test suites. The temporary repository emitted Git metadata warnings because it has no first commit.
- `ganda repo audit --fix` passed 50 checks with 0 failures. The written-paths advisory reported 42 unmatched paths. No files were rewritten.


#### Round 1 fixes

- `./bin/dev build` passed with 0 warnings and 0 errors after correcting TWA0023 test identifiers.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/principals/principal-detail-dirty-tests.cs source/container-apps/web/features/feedback/feedback-owner-name-tests.cs` passed in one invocation.
  - `principal-detail-dirty-tests.cs` passed all 3 tests through its integration project, including a delayed switch to a principal with a stored role draft.
  - `feedback-owner-name-tests.cs` passed all 18 tests, including the agent-token and human-session checks through admin get.
  - `feedback-triage-world-tests.cs` has no standalone guard and ran as an included fixture.
- Playwright CLI captured all four pages again at 390 × 844 in light and dark using the smoke setup above. Both rows and the detail link targeted the final id. The feedback timestamp stayed beside its label and the multiline grid showed padding on all three rows.
- `ganda repo audit --fix` passed 50 checks, 0 failures. The existing written-paths warning lists 42 unmatched paths.

#### Round 2 fix for M5

- Smoke by saving a role change on the retired account and following “Merged into” before the request returns. Repeat for agent scopes.
- Expect the survivor’s detail and controls to remain on the survivor’s route after both requests finish. A save on the same route still reloads its account.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/principals/principal-detail-dirty-tests.cs` passed all 5 tests through the integration project. This file has no standalone guard. Both delayed saves left the survivor in CurrentPrincipalDetailDto.
- Playwright CLI captured the detail page again at 390 × 844 in [light](evidence/principal-detail-page.png) and [dark](evidence/principal-detail-page-dark.png). Both retired rows and the detail link opened Grace Chen’s live account. This fresh disposable database assigned a different survivor id from the earlier screenshots.
- `ganda repo audit --fix` passed 50 checks with 0 failures. The existing written-paths warning lists 42 unmatched paths.

#### Round 3 fix for M6

- Smoke by delaying a role save and following “Merged into” as an administrator. Repeat with an agent scope save.
- Expect the old status, checkboxes and both Save buttons to disappear while the survivor waits to load. After the save completes, expect the survivor’s details.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/principals/principal-detail-dirty-tests.cs` passed all 5 tests through the integration project. This file has no standalone guard. Both delayed saves exercised the pending render with manage permission and the previous detail still in state.
- Playwright CLI verified both retired list links and the detail link opened the final account. Refreshed the detail screenshots at 390 × 844 in [light](evidence/principal-detail-page.png) and [dark](evidence/principal-detail-page-dark.png) with a new disposable database.
- `ganda repo audit --fix` passed 50 checks with 0 failures. The existing written-paths warning lists 42 unmatched paths.

#### Round 4 fix for M7

- Smoke by saving roles, following “Merged into” and going Back before the save returns. Repeat with agent scopes. Also reopen the same principal from the list while delaying its reload.
- Expect no checkboxes or Save buttons while the drafts are empty during loading. Each editor appears when its own baseline is ready. Read-only details still require a matching principal id.
- `./bin/dev build` passed with 0 warnings and 0 errors after correcting two TWA0023 test identifiers.
- `./bin/dev test tests/container-apps/web/web-spa-integration-tests/features/admin/principals/principal-detail-dirty-tests.cs` passed all 8 tests through the integration project. The file has no standalone guard. Both Back cases and a second page instance with cached details exercised the pending render.
- Playwright CLI verified both retired rows and the detail link targeted the final principal in a fresh disposable database. Both Save controls appeared after loading. Refreshed the 390 × 844 detail captures in [light](evidence/principal-detail-page.png) and [dark](evidence/principal-detail-page-dark.png).
- `ganda repo audit --fix` passed 49 checks with 0 failures and 2 advisories covering live task 698 and 42 unmatched paths.

### Review disposition

- Clean after 5 rounds with one general reviewer at effort 2. All 7 findings are fixed: 4 bugs (M1, M5, M6, M7), 1 suggestion (M2) and 2 nits (M3, M4). None were waived.
- The review record is in `review/review-framework.md` and `review/round-1/` through `review/round-5/`.
