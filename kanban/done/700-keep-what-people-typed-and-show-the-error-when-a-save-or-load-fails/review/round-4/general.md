# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: d2bd8d3051ec80ea0f44930345dc6866f5911101..42ef947c02d341fa4e1cb9e7f89bd7d601282385
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:423

Violation, resolved in round 2. The Authentication, role detail and principal detail pages reset the working copy from a store flag that is rolled back when a request throws. The handlers now continue only on ApiOutcome.Succeeded. No product code changed since round 3.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/feedback/pages/FeedbackListPage.razor:109

Violation, resolved in round 3. A stored form draft was deleted when the session could not be read. RestoreAsync now returns (Deferred, Draft). All four callers hold back the clean note while the restore is deferred, retry on the next render, and apply a late draft only to an untouched form.

### M3 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/identity/components/CredentialList.razor:128

Opportunity, resolved in round 2. A manually opened rename editor closed before the save result was known. It now closes only on ApiOutcome.Succeeded.

### M4 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/feedback/feedback-state.cs:31

Opportunity, resolved in round 2. The save flags without a reader were deleted with their writes. The SaveFailed flags that remain are read by the agent-surface refresh handlers.

### M5 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/700-keep-what-people-typed-and-show-the-error-when-a-save-or-load-fails/work.md:86

Opportunity, resolved in round 2. The affected suites had no recorded run. The record shows the full web-spa-integration-tests project passing 816 of 816 for fix pass 2. The later run under M8 replaces it for the current code.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/identity/AuthenticationStateListener.razor:55

Opportunity, resolved in round 3. The early return for an unavailable session also skipped two loads that do not depend on the principal. Only ApplyPrincipalAsync is skipped now, and FetchOfferedSignInMethods and LoadChatConfiguration run on every path.

### M7 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/ai/chat-target-state/chat-target-state.set-chat-target.cs:7

Opportunity, resolved in round 3. Both key editor Design notes now say that the page clears the key only on ApiOutcome.Succeeded and that SaveFailed gates the chat readiness refresh.

### M8 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/700-keep-what-people-typed-and-show-the-error-when-a-save-or-load-fails/work.md:113

Opportunity, resolved. The recorded results did not cover the draft restore change in 4a869cd40. work.md now records, at 516d3a3ed, a build with 0 warnings and 0 errors and ./bin/dev test --project web-spa-integration-tests --no-build passing 818 of 818 with 0 skipped. The six files the finding named are listed as part of that run. They exist and have no JARIBU_MULTI guard. The count is two above the earlier 816, which matches the two cases fix pass 3 added. No source, test or tool file changed after 4a869cd40, so the run covers the reviewed code.

## Reviewer notes

Reviewed the delta d2bd8d305..42ef947c0. It changes only the task's kanban files, and no source, test or tool file has changed since 4a869cd40. Checked the new M8 record: the build result, the 818 of 818 project run, the six named test files, and the match between the count and the two cases added in fix pass 3. The host's log for the fix pass holds only the implementer's summary, so the count rests on that record and was not seen in raw test output. Re-read the 4a869cd40 changes to the restore result, its four callers and the authentication listener, and found no new defect. The restatement still matches the original task, so there is no misread. Opened all 14 screenshots. Titles, placement and copy fit each page. The 12 failed-save or restored-draft pages keep the edits with the error at the top, the roles list shows a load error instead of an empty table, and the agent links page shows Expired, the kept permission and the one-day renewal. No build, test or audit was run. No finding is open.
