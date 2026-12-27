# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: d2bd8d3051ec80ea0f44930345dc6866f5911101..42ef947c02d341fa4e1cb9e7f89bd7d601282385
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 5 | 0 |
| nit | 0 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:423

Violation, resolved in round 2. The Authentication, role detail and principal detail pages reset the working copy from a store flag that is rolled back when a request throws. The handlers now continue only on ApiOutcome.Succeeded. No product code changed since round 3.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:109

Violation, resolved in round 3. A stored form draft was deleted when the session could not be read. RestoreAsync now returns (Deferred, Draft). All four callers hold back the clean note while the restore is deferred, retry on the next render, and apply a late draft only to an untouched form.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/components/CredentialList.razor:128

Opportunity, resolved in round 2. A manually opened rename editor closed before the save result was known. It now closes only on ApiOutcome.Succeeded.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.cs:31

Opportunity, resolved in round 2. The save flags without a reader were deleted with their writes. The SaveFailed flags that remain are read by the agent-surface refresh handlers.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/700-keep-what-people-typed-and-show-the-error-when-a-save-or-load-fails/work.md:86

Opportunity, resolved in round 2. The affected suites had no recorded run. The record shows the full web-spa-integration-tests project passing 816 of 816 for fix pass 2. The later run under M8 replaces it for the current code.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/AuthenticationStateListener.razor:55

Opportunity, resolved in round 3. The early return for an unavailable session also skipped two loads that do not depend on the principal. Only ApplyPrincipalAsync is skipped now, and FetchOfferedSignInMethods and LoadChatConfiguration run on every path.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/ai/chat-target-state/chat-target-state.set-chat-target.cs:7

Opportunity, resolved in round 3. Both key editor Design notes now say that the page clears the key only on ApiOutcome.Succeeded and that SaveFailed gates the chat readiness refresh.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/700-keep-what-people-typed-and-show-the-error-when-a-save-or-load-fails/work.md:113

Opportunity, resolved. The recorded results did not cover the draft restore change in 4a869cd40. work.md now records, at 516d3a3ed, a build with 0 warnings and 0 errors and ./bin/dev test --project web-spa-integration-tests --no-build passing 818 of 818 with 0 skipped. The six files the finding named are listed as part of that run. They exist and have no JARIBU_MULTI guard. The count is two above the earlier 816, which matches the two cases fix pass 3 added. No source, test or tool file changed after 4a869cd40, so the run covers the reviewed code.

## Evidence

- ai-page.png
- feedback-admin-item-page.png
- principal-detail-page.png
- role-edit-form.png
- role-detail-page.png
- roles-list-page.png
- authentication-page.png
- agent-links-page.png
- profile-page.png
- settings-page.png
- feedback-item-page.png
- feedback-list-page.png
- add-passkey-prompt.png
- passkeys-page.png

## Reviewer summary

I reviewed round 4 of task 700 at 42ef947c0. All eight findings are fixed, none are open, and the disposition is clean.

**M8, the last open finding, is fixed.** `work.md` now records a build with 0 warnings and 0 errors. It also records a full web-spa-integration-tests run after the draft restore change: 818 of 818 passed, 0 skipped. That is two more than the earlier 816, which matches the two test cases fix pass 3 added. The six test files M8 named exist and none has a guard that would keep it out of the project run.

**No product code changed this round.** Since round 3 only the task's kanban files have changed. No source, test or tool file has changed since 4a869cd40, so the recorded run covers the code being merged. I re-read the draft restore and sign-in listener changes in that commit and found no new defect.

**Screenshots:** I opened all 14. Titles match their content and the copy fits. The 12 failed-save or restored-draft pages keep what the person typed or selected, the roles list shows a load error instead of an empty table, and the agent links page shows the expired grant with a one-day renewal.

I ran no build, tests or audit. The 818 count is the implementer's record; the host's log holds only their summary of it, not the raw test output.

**Known limit, not raised as a finding:** if the session stays unreadable until the person starts typing, the new text replaces the older saved draft.

The branch was 10 commits behind master when I checked, so CI on the pull request is the check for the merged result.

The restatement still matches the task, so there is no misread to record. I added the round 4 result and the disposition to `work.md`.
