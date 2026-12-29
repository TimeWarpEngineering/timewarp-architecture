# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8dca54e66c493a4b5bbb156348726f0873ab4777..92d3d206de1ff7181b5d96b89be2d2f6245d75fd
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/analyzers/timewarp-architecture-convention-analyzers/server-html-analyzer.cs:43

Violation. TWA0059 misses an HTML content type set through response headers. Trigger (produced): server code writes `Response.Headers.ContentType = "text/html"` or `Response.Headers["Content-Type"] = "text/html"`. Both targets are StringValues, so the assigned value is a user-defined conversion with no ConstantValue and IsHtml returns false. The indexer branch therefore never fires for the header dictionary it was written for. Confirmed with one targeted command: a scratch `dotnet run check.cs` outside the worktree ran the built ServerHtmlAnalyzer on a four-line sample. It reported Response.ContentType and Results.Content and missed both header forms. Impact: a third HTML page can be built from a fragment without a doctype or html tag, although the card asks for a build error whenever an HTML content type is passed to a response. Fix: unwrap IConversionOperation operands before reading ConstantValue. Recurrence: add both header forms to server-html-analyzer-tests.cs, using a StringValues-like type with an implicit string conversion.

### M2 — Severity: bug — Status: open

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs:404

Violation. Cases the old HTML tests covered were dropped, although the checklist says to lose none. Trigger: the assertion that a blocked 'Issuing password' plan shows the EntraProvisioning:ReconciledOperation instruction now checks only the status string. The instruction, the plan facts and the choice of button moved to MicrosoftSetupPage.razor, and no test renders that page with a plan. The only rendered check is the 'Provisioning client missing' text in Playwright. The new `challenge=true` form path (entra-provisioning-endpoints.cs:161), which redirects to the app page when discover or confirm is refused, has no test either. Impact: the orphan-credential recovery text, the approve form with its revision, or the redirect can break with every test green. Fix: add web-spa render tests for MicrosoftSetupPage covering the discover, confirm, apply and blocked 'Issuing password' states, and a server test that a refused POST with challenge=true redirects to ?guide=expired. Recurrence: those tests.

### M3 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-endpoints.cs:73

Violation. A committed apply can be reported as failed. Trigger (produced): the profile store fails or times out while the history loop looks up administrator names, after DirectorySync.ExecuteAsync has already committed the run. The loop sits in the same try block, so the catch returns 500 'Directory sync failed'. Impact: the administrator is told the run failed although accounts were created or locked. The loop also makes one sequential FindAsync per history entry, up to 50 per request, even when one administrator ran them all. Fix: look up each distinct ActorPrincipalId once, and fall back to 'Unknown administrator' with a logged warning when a lookup fails, so name lookup can never fail the operation. Recurrence: a test with a profile store that throws after apply and expects the applied notice.

### M4 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor.css:6

Opportunity. The layout fix from the send-back is only partly effective. Trigger: `.twe-stack > .twe-stack { align-items: flex-start; }` never matches, because Section and Card put wrapper elements between the two stacks. In directory-sync-page.png and nav-menu.png 'Read people' stretches across the whole card while 'Apply' has its natural width. In admin-entra-provisioning-guide-plan.png 'Preview changes' and 'Cancel' are two full-width bars, and MicrosoftSetupPage.razor.css has no rule for it. The preview is still tight: the sentences above the first group and above the first person sit directly on the rule below them, and the ticked name sits lower than the email and details in the same row. Impact: the pages do not look like Principals and Authentication, which the send-back asked for. Fix: put a class on the inner stack and align its items to the start on both pages, add space between those sentences and the rules, and align the cells of a person row. Then retake the affected screenshots. Recurrence: compare the retaken screenshots with Principals.

### M5 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:99

Opportunity. Run history does not show dates the way the other administrator pages do, which the send-back asked for. Trigger: the page uses ToLocalTime with an offset (2026-12-29T15:20:00+07:00). FeedbackAdminListPage, FeedbackAdminItemPage, PrincipalDetailPage and AiPage all use UtcDateTime with `yyyy-MM-dd'T'HH:mm:ss'Z'`. Impact: times on this page do not line up with the other admin records, and under InteractiveServer ToLocalTime uses the server's time zone, so the same run can show a different time after the switch to WebAssembly. Fix: use the UTC format of those pages. Both formats pass TWA0036. Recurrence: a rendered-page assertion on one history row.

### M6 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-contracts/microsoft-administration.cs:30

Opportunity. The guide's next action is still a string, although the send-back asked for typed steps. Trigger: GuideData.Action carries "discover", "confirm", "plan" or "apply", and MicrosoftSetupPage.razor compares these literals in several places. It also compares Status with "Issuing password". The authorization-failed step is mapped by hand in both the page and microsoft-state.cs. Impact: a renamed or misspelled value falls through to an empty instruction with no compile error. Fix: use a closed GuideAction enum in the contract, a boolean or enum for the orphan-credential state, and one place that converts GuideStep to and from its URL value. Recurrence: the enum types with an exhaustive switch in the page.

### M7 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/components/NavMenu.razor:184

Opportunity. Only the menu hides Directory sync when it is unavailable. Trigger: an administrator with settings.write in an app without Microsoft 365 opens Ctrl-K, the site map, or the agent's navigate tool. Those read NavigationDestinations.ForAsync, which filters PageRegistry.All by policy only, so all of them now offer Directory sync. The page then shows 'Directory sync unavailable'. Impact: the listing surfaces disagree, although the NavigationDestinations Design region promises one filter for all of them, and the special case moved from NavMenu into a hard-coded route test in SignInState.IsRouteAvailable. Fix: apply the availability check in the shared destination filter so the menu, palette, site map and agent read one list. Recurrence: a test that all four surfaces omit the page when DirectorySyncAvailable is false.

### M8 — Severity: nit — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:88

Opportunity. The Failed flag is dead. Trigger: the deleted DirectoryPage was the only code that set DirectorySync.View.Failed to true, and failures now return SharedProblemDetails. Impact: the 'History unavailable.' branch can never render, and the flag is carried through View, DirectoryData and three mock factories for nothing. Fix: delete View.Failed, DirectoryData.Failed and that branch. Recurrence: none needed after the deletion.

### M9 — Severity: nit — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:54

Opportunity. The order of groups after the locks depends on the data. Trigger: `OrderBy(group => group.Key != DirectoryChange.Lock)` leaves the other groups in first-seen order, which follows the order Microsoft Graph returned people. Unlock can land below 260 skipped people, and the order can change between two previews. The old page sorted by the enum. Impact: the list is harder to scan and to compare between runs. Fix: add `.ThenBy(group => group.Key)`, which gives New, Changed, Unlock, Skipped after Lock. Recurrence: a render test with mixed rows that checks the heading order.

### M10 — Severity: nit — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:323

Opportunity. The two new links on Authentication are misplaced. Trigger: authentication-page.png and entra-provisioning-link.png show 'Set up or upgrade Microsoft 365 sign-in' and 'Directory sync' between the breadcrumb and the 'Microsoft 365' heading, with the heading pressed against the second link. Impact: both links belong to Microsoft 365 but read as page-level navigation without context. Fix: move them inside the Microsoft 365 section, under its heading, with the section's normal spacing, and retake the Authentication screenshots. Recurrence: none beyond the screenshots.

## Reviewer notes

Reviewed the diff from origin/master to 92d3d206d: contracts, handlers, the web-server directory and provisioning endpoints, both pages and their states, menu and navigation matching, the analyzer, tests, the skill update and the recorded results.

Access and protections hold. The three directory operations declare settings.write with the browser session scheme alone, a test asserts that for each, and the endpoint re-checks the session and permission. Preview and apply validate the antiforgery token. I looked at the cold-load server circuit, where the self-call's Set-Cookie does not reach the browser. From reading the code, I expect it to work, because the self-call forwards the browser's cookies and Blazor normally sets the antiforgery cookie on the page load. I did not run that case. The guide keeps its one-use handle, permission check, policy version and antiforgery check on the server. The protocol without `guide` still reaches the JSON endpoint through the path rewrite.

The analyzer has a confirmed gap (M1), some guide coverage was lost (M2), and a name lookup can turn a committed apply into a reported failure (M3).

I opened all eight required screenshots and also compared Principals, the light, dark and narrow directory previews and the narrow guide. Titles match the content, the shell is present, and the active menu item is highlighted at both guide addresses. The remaining page issues are M4, M5 and M10. The recorded build, test, version, template smoke, skill lint and audit results cover the change, and I did not re-run them.
