# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 8dca54e66c493a4b5bbb156348726f0873ab4777..8a04c2b597f8d0c4154d35ec22e9543453f75d1f
- Round: 4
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

Violation. Guide cases covered by the old HTML tests were dropped. Fixed in round 2: render tests cover the discover, confirm, apply and blocked states, and server tests cover reconciliation and the refused challenge redirect. Not touched by this fix pass.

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

Opportunity. Only the menu hid Directory sync when it was unavailable. Fixed in round 2: the shared destination filter applies availability for every surface. This pass updated the command palette tests to expect that filter when Directory sync is not configured. The configured and unconfigured cases are both covered in navigation-destinations-tests.cs.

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

Violation. The site map omitted Directory sync for an administrator who could use it, because it read availability once, before the offered methods arrived. Fixed in round 3: the page caches only the policy results and applies availability on every render, with a test that turns the offer on after the first render. site-map-page.png shows the entry. Not touched by this fix pass.

### M12 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/MicrosoftSetupPage.razor:68

Opportunity. The approval step was hard to read, with an oversized heading and run-together plan text under Current settings. Fixed in round 3: a 'Proposed changes' section with labelled values follows Next step, the two write flags show Yes or No, and a sentence above the approve button points to it. Confirmed again in microsoft-setup-page.png.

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

Round 4 reviewed the CI fix pass (0b2c94adf, branch tip 8a04c2b59) that followed the red integration run. I found nothing new. All 12 earlier findings stay fixed and the disposition is clean.

The only non-kanban change is in command-palette-tests.cs. CI run 52572382621 had exactly three failed cases, all in that file, and the fix addresses those three. The new expectations are correct:
- Directory sync is left out of the palette when it is not configured, which is what the card requires.
- The new "Microsoft 365 sign-in" page now ranks first for administrators who type "microsoft" or "Microsoft 365", because the palette ranks a name that starts with the query highest.
- The old expectation, that account linking ranks first, is kept for people who cannot manage settings, and for administrators who type "link microsoft".

work.md records the reason for the changes, so this is not a silently weakened test.

I opened all nine required screenshots. Titles, placement and copy fit each page.

I ran no build, tests, audit, hooks or targeted command. The recorded results list a clean build, all 51 command palette tests passing and an audit with no failures. In the failed CI run, ci (fast) and template-smoke passed, which settles the template smoke gap noted in round 3.

Remaining risk: PR 927 shows no checks for the fix yet, so integration CI still has to go green before merge. The branch is behind master by kanban-only commits and merges without conflicts.

The restatement still matches the task and the send-back, so there is no misread to record. I added the round 4 disposition to work.md and left it unstaged.
