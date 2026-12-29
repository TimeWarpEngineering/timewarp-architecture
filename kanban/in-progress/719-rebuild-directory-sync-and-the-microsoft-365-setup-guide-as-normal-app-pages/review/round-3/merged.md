# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: bc3061cd9e088be13a5f98dd442cfebd8709d25c..ae2f85bc471035379f77a1fee56a7b8152ac4c6a
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 4 | 0 |
| suggestion | 0 | 5 | 0 |
| nit | 0 | 3 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/analyzers/timewarp-architecture-convention-analyzers/server-html-analyzer.cs:34

Violation. TWA0059 missed an HTML content type set through response headers. Fixed in round 2: IsHtml unwraps conversion operands before reading the constant, and analyzer tests cover the typed and the indexed header. Not touched by this fix pass.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-spa-integration-tests/features/admin/microsoft-administration-render-tests.cs:39

Violation. Guide cases covered by the old HTML tests were dropped. Fixed in round 2: render tests cover the discover, confirm, apply and blocked states, and server tests cover reconciliation and the refused challenge redirect. This fix pass kept those cases and replaced one text assertion with label and value checks for both write flags.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/directory-sync/directory-endpoints.cs:85

Violation. A committed apply could be reported as failed when the administrator name lookup failed. Fixed in round 2: the lookup is one batched read outside the sync try block, with a logged warning and an 'Unknown administrator' fallback, covered by a test. Not touched by this fix pass.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor.css:6

Opportunity. Stretched buttons and tight preview spacing. Fixed in round 2: buttons keep their natural width and preview rows are aligned with room above the rules. Still correct in directory-sync-page.png, nav-menu.png and microsoft-setup-page.png.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:95

Opportunity. Run history used a local-time offset format. Fixed in round 2: it uses the UTC format of the other administrator pages, asserted by a render test and shown in directory-sync-page.png.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-contracts/microsoft-administration.cs:8

Opportunity. The guide's next action was a string. Fixed in round 2: GuideAction is an enum in the contract, RequiresReconciliation replaces the status comparison in the page, and GuideSteps owns the step and URL mapping.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/application/navigation/navigation-destinations.cs:28

Opportunity. Only the menu hid Directory sync when it was unavailable. Fixed: the shared destination filter applies availability for every surface. The site map timing problem this introduced was M11, which is now fixed too.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-contracts/microsoft-administration.cs:34

Opportunity. The Failed flag was dead. Fixed in round 2: the flag and its message were deleted.

### M9 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:53

Opportunity. Group order after the locks depended on the data. Fixed in round 2: a second sort by group key gives a stable order, and a render test with reversed rows checks it.

### M10 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:352

Opportunity. The two links on Authentication were misplaced. Fixed in round 2: both are under the Microsoft 365 heading, as authentication-page.png and entra-provisioning-link.png show.

### M11 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/application/pages/SiteMapPage.razor:52

Violation. The site map omitted Directory sync for an administrator who could use it, because it read availability once, before the offered methods arrived. Fixed: SiteMapGroups.ForAsync takes deferAvailability, the page caches only the policy results, filters each group with NavigationDestinations.IsAvailable on every render, and skips a group left empty. This is the same pattern NavMenu uses, and both Design comments were updated. The new test Show_Directory_Sync_When_Offered_After_First_Render renders first, sets DirectorySyncAvailable, re-renders and expects the entry. The recorded browser smoke with a delayed response and site-map-page.png agree.

### M12 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/MicrosoftSetupPage.razor:68

Opportunity. The approval step was hard to read, with an oversized heading and run-together plan text under Current settings. Fixed: a 'Proposed changes' section follows Next step, every plan fact is a labelled value, the two write flags show Yes or No, and a sentence above the approve button says to review the changes below. The stray h3 is gone and the text about the saved list now points to Current settings. The confirm render test asserts the section title, the labels and both flag values, and microsoft-setup-page.png was retaken.

## Evidence

- nav-menu.png
- directory-sync-page.png
- authentication-page.png
- entra-provisioning-link.png
- microsoft-setup-page.png
- site-map-page.png
- admin-entra-provisioning-guide-plan.png
- admin-microsoft-365.png
- admin-entra-provisioning-guide-start.png

## Reviewer summary

Round 3 reviewed the second fix pass (e7b83bdb6, branch tip ae2f85bc4) against the two findings left open in round 2. Both are fixed, I found nothing new, and all 12 findings are now closed. The disposition is clean.

M11 (site map): the page now keeps the permission results and checks whether Directory sync is offered each time it renders, the same way the menu does. An administrator who opens or refreshes /SiteMap directly will see the entry once the sign-in methods arrive. A new test renders the page first, then turns the offer on and expects the entry. The implementer also recorded a browser check with that request delayed three seconds.

M12 (approval step): the plan now has its own "Proposed changes" section directly after "Next step". Its facts are labelled values, with Yes or No for the two write flags, and a sentence above the approve button points to it. No fact was lost, and the retaken screenshot shows a normal heading order.

I opened all nine required screenshots. Titles, placement and copy fit each page.

I ran no build, tests, audit, hooks or targeted command. The recorded results for this fix pass list a clean build, the two affected test files passing (the setup page tests on a rerun after their assertions were corrected) and an audit with no failures. One remaining risk: the template smoke run was recorded only for the initial implementation, before the master merge and both fix passes, so CI is the check for it.

The restatement still matches the task and the send-back, so there is no misread to record. I added the round 3 disposition to work.md and left it unstaged.
