# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8dca54e66c493a4b5bbb156348726f0873ab4777..92d3d206de1ff7181b5d96b89be2d2f6245d75fd
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 0 | 0 |
| suggestion | 4 | 0 | 0 |
| nit | 3 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/analyzers/timewarp-architecture-convention-analyzers/server-html-analyzer.cs:43

Violation. TWA0059 misses an HTML content type set through response headers. Trigger (produced): server code writes `Response.Headers.ContentType = "text/html"` or `Response.Headers["Content-Type"] = "text/html"`. Both targets are StringValues, so the assigned value is a user-defined conversion with no ConstantValue and IsHtml returns false. The indexer branch therefore never fires for the header dictionary it was written for. Confirmed with one targeted command: a scratch `dotnet run check.cs` outside the worktree ran the built ServerHtmlAnalyzer on a four-line sample. It reported Response.ContentType and Results.Content and missed both header forms. Impact: a third HTML page can be built from a fragment without a doctype or html tag, although the card asks for a build error whenever an HTML content type is passed to a response. Fix: unwrap IConversionOperation operands before reading ConstantValue. Recurrence: add both header forms to server-html-analyzer-tests.cs, using a StringValues-like type with an implicit string conversion.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs:404

Violation. Cases the old HTML tests covered were dropped, although the checklist says to lose none. Trigger: the assertion that a blocked 'Issuing password' plan shows the EntraProvisioning:ReconciledOperation instruction now checks only the status string. The instruction, the plan facts and the choice of button moved to MicrosoftSetupPage.razor, and no test renders that page with a plan. The only rendered check is the 'Provisioning client missing' text in Playwright. The new `challenge=true` form path (entra-provisioning-endpoints.cs:161), which redirects to the app page when discover or confirm is refused, has no test either. Impact: the orphan-credential recovery text, the approve form with its revision, or the redirect can break with every test green. Fix: add web-spa render tests for MicrosoftSetupPage covering the discover, confirm, apply and blocked 'Issuing password' states, and a server test that a refused POST with challenge=true redirects to ?guide=expired. Recurrence: those tests.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-endpoints.cs:73

Violation. A committed apply can be reported as failed. Trigger (produced): the profile store fails or times out while the history loop looks up administrator names, after DirectorySync.ExecuteAsync has already committed the run. The loop sits in the same try block, so the catch returns 500 'Directory sync failed'. Impact: the administrator is told the run failed although accounts were created or locked. The loop also makes one sequential FindAsync per history entry, up to 50 per request, even when one administrator ran them all. Fix: look up each distinct ActorPrincipalId once, and fall back to 'Unknown administrator' with a logged warning when a lookup fails, so name lookup can never fail the operation. Recurrence: a test with a profile store that throws after apply and expects the applied notice.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor.css:6

Opportunity. The layout fix from the send-back is only partly effective. Trigger: `.twe-stack > .twe-stack { align-items: flex-start; }` never matches, because Section and Card put wrapper elements between the two stacks. In directory-sync-page.png and nav-menu.png 'Read people' stretches across the whole card while 'Apply' has its natural width. In admin-entra-provisioning-guide-plan.png 'Preview changes' and 'Cancel' are two full-width bars, and MicrosoftSetupPage.razor.css has no rule for it. The preview is still tight: the sentences above the first group and above the first person sit directly on the rule below them, and the ticked name sits lower than the email and details in the same row. Impact: the pages do not look like Principals and Authentication, which the send-back asked for. Fix: put a class on the inner stack and align its items to the start on both pages, add space between those sentences and the rules, and align the cells of a person row. Then retake the affected screenshots. Recurrence: compare the retaken screenshots with Principals.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:99

Opportunity. Run history does not show dates the way the other administrator pages do, which the send-back asked for. Trigger: the page uses ToLocalTime with an offset (2026-12-29T15:20:00+07:00). FeedbackAdminListPage, FeedbackAdminItemPage, PrincipalDetailPage and AiPage all use UtcDateTime with `yyyy-MM-dd'T'HH:mm:ss'Z'`. Impact: times on this page do not line up with the other admin records, and under InteractiveServer ToLocalTime uses the server's time zone, so the same run can show a different time after the switch to WebAssembly. Fix: use the UTC format of those pages. Both formats pass TWA0036. Recurrence: a rendered-page assertion on one history row.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-contracts/microsoft-administration.cs:30

Opportunity. The guide's next action is still a string, although the send-back asked for typed steps. Trigger: GuideData.Action carries "discover", "confirm", "plan" or "apply", and MicrosoftSetupPage.razor compares these literals in several places. It also compares Status with "Issuing password". The authorization-failed step is mapped by hand in both the page and microsoft-state.cs. Impact: a renamed or misspelled value falls through to an empty instruction with no compile error. Fix: use a closed GuideAction enum in the contract, a boolean or enum for the orphan-credential state, and one place that converts GuideStep to and from its URL value. Recurrence: the enum types with an exhaustive switch in the page.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/components/NavMenu.razor:184

Opportunity. Only the menu hides Directory sync when it is unavailable. Trigger: an administrator with settings.write in an app without Microsoft 365 opens Ctrl-K, the site map, or the agent's navigate tool. Those read NavigationDestinations.ForAsync, which filters PageRegistry.All by policy only, so all of them now offer Directory sync. The page then shows 'Directory sync unavailable'. Impact: the listing surfaces disagree, although the NavigationDestinations Design region promises one filter for all of them, and the special case moved from NavMenu into a hard-coded route test in SignInState.IsRouteAvailable. Fix: apply the availability check in the shared destination filter so the menu, palette, site map and agent read one list. Recurrence: a test that all four surfaces omit the page when DirectorySyncAvailable is false.

### M8 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:88

Opportunity. The Failed flag is dead. Trigger: the deleted DirectoryPage was the only code that set DirectorySync.View.Failed to true, and failures now return SharedProblemDetails. Impact: the 'History unavailable.' branch can never render, and the flag is carried through View, DirectoryData and three mock factories for nothing. Fix: delete View.Failed, DirectoryData.Failed and that branch. Recurrence: none needed after the deletion.

### M9 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:54

Opportunity. The order of groups after the locks depends on the data. Trigger: `OrderBy(group => group.Key != DirectoryChange.Lock)` leaves the other groups in first-seen order, which follows the order Microsoft Graph returned people. Unlock can land below 260 skipped people, and the order can change between two previews. The old page sorted by the enum. Impact: the list is harder to scan and to compare between runs. Fix: add `.ThenBy(group => group.Key)`, which gives New, Changed, Unlock, Skipped after Lock. Recurrence: a render test with mixed rows that checks the heading order.

### M10 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:323

Opportunity. The two new links on Authentication are misplaced. Trigger: authentication-page.png and entra-provisioning-link.png show 'Set up or upgrade Microsoft 365 sign-in' and 'Directory sync' between the breadcrumb and the 'Microsoft 365' heading, with the heading pressed against the second link. Impact: both links belong to Microsoft 365 but read as page-level navigation without context. Fix: move them inside the Microsoft 365 section, under its heading, with the section's normal spacing, and retake the Authentication screenshots. Recurrence: none beyond the screenshots.

## Evidence

- nav-menu.png
- directory-sync-page.png
- authentication-page.png
- entra-provisioning-link.png
- microsoft-setup-page.png
- admin-entra-provisioning-guide-plan.png
- admin-microsoft-365.png
- admin-entra-provisioning-guide-start.png
- admin-principals.png
- directory-preview.png
- directory-preview-dark.png
- directory-preview-narrow.png
- admin-entra-provisioning-narrow.png

## Reviewer summary

Round 1 reviewed commit 92d3d206d against the task, the 2026-12-29 send-back and the implementer's restatement. The restatement matches the task, so there is no misread to record.

The main work is right. Both pages use the app shell, breadcrumb, theme and generated menu. Directory sync has three typed contracts limited to a browser session with settings.write, and the server checks the session and permission again on every call. Preview and apply also validate an antiforgery token. The two pages have separate state, and the server keeps only the Microsoft round trip for the guide.

There are 10 open findings: 3 bugs, 4 suggestions and 3 nits. The bugs are:
- M1: the new build rule TWA0059 misses an HTML content type set through response headers.
- M2: some guide cases the old HTML tests covered are no longer tested, and the new form redirect has no test.
- M3: if looking up an administrator's name fails after an apply has committed, the page reports that the sync failed.

The suggestions and nits cover stretched buttons and tight spacing, UTC dates, string-typed guide actions, Directory sync being offered in Ctrl-K when it is unavailable, dead code, group order and link placement.

I ran no build, test suite, audit or hooks. The recorded results cover those gates. I ran one targeted check for M1: a scratch program outside the worktree that ran the already built analyzer on a four-line sample. It left a small folder at /tmp/tmp.PTpjSfi03f, because a hook refused the delete. I added a review disposition section to work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6, M7, M8, M9, M10
