# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 8dca54e66c493a4b5bbb156348726f0873ab4777..8a04c2b597f8d0c4154d35ec22e9543453f75d1f
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/analyzers/timewarp-architecture-convention-analyzers/server-html-analyzer.cs:34

Violation. TWA0059 missed an HTML content type set through response headers. Fixed in round 2: IsHtml unwraps conversion operands before reading the constant, and analyzer tests cover the typed and the indexed header. Not touched by this fix pass.

### M2 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-spa-integration-tests/features/admin/microsoft-administration-render-tests.cs:39

Violation. Guide cases covered by the old HTML tests were dropped. Fixed in round 2: render tests cover the discover, confirm, apply and blocked states, and server tests cover reconciliation and the refused challenge redirect. Not touched by this fix pass.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-endpoints.cs:85

Violation. A committed apply could be reported as failed when the administrator name lookup failed. Fixed in round 2: the lookup is one batched read outside the sync try block, with a logged warning and an 'Unknown administrator' fallback, covered by a test. Not touched by this fix pass.

### M4 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor.css:6

Opportunity. Stretched buttons and tight preview spacing. Fixed in round 2: buttons keep their natural width and preview rows are aligned with room above the rules. Still correct in directory-sync-page.png, nav-menu.png and microsoft-setup-page.png.

### M5 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:95

Opportunity. Run history used a local-time offset format. Fixed in round 2: it uses the UTC format of the other administrator pages, asserted by a render test and shown in directory-sync-page.png.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-contracts/microsoft-administration.cs:8

Opportunity. The guide's next action was a string. Fixed in round 2: GuideAction is an enum in the contract, RequiresReconciliation replaces the status comparison in the page, and GuideSteps owns the step and URL mapping.

### M7 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/application/navigation/navigation-destinations.cs:28

Opportunity. Only the menu hid Directory sync when it was unavailable. Fixed in round 2: the shared destination filter applies availability for every surface. This pass updated the command palette tests to expect that filter when Directory sync is not configured. The configured and unconfigured cases are both covered in navigation-destinations-tests.cs.

### M8 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-contracts/microsoft-administration.cs:34

Opportunity. The Failed flag was dead. Fixed in round 2: the flag and its message were deleted.

### M9 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:53

Opportunity. Group order after the locks depended on the data. Fixed in round 2: a second sort by group key gives a stable order, and a render test with reversed rows checks it.

### M10 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:352

Opportunity. The two links on Authentication were misplaced. Fixed in round 2: both are under the Microsoft 365 heading, as authentication-page.png and entra-provisioning-link.png show.

### M11 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/application/pages/SiteMapPage.razor:52

Violation. The site map omitted Directory sync for an administrator who could use it, because it read availability once, before the offered methods arrived. Fixed in round 3: the page caches only the policy results and applies availability on every render, with a test that turns the offer on after the first render. site-map-page.png shows the entry. Not touched by this fix pass.

### M12 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/MicrosoftSetupPage.razor:68

Opportunity. The approval step was hard to read, with an oversized heading and run-together plan text under Current settings. Fixed in round 3: a 'Proposed changes' section with labelled values follows Next step, the two write flags show Yes or No, and a sentence above the approve button points to it. Confirmed again in microsoft-setup-page.png.

## Reviewer notes

Reviewed the fix delta ae2f85bc4..8a04c2b59. The only non-kanban change is command-palette-tests.cs; the rest is work.md and the round 3 review files.

Was a check weakened? No. I read the failed CI log: exactly three cases failed (List_Permitted_Pages_And_Parameterless_Human_Commands, and the 'microsoft' and 'Microsoft 365' inputs of Rank_Link_Microsoft_365_First_For_Its_Authored_Label). I traced each new expectation to the code. The palette fixture registers no directory availability handler, so NavigationDestinations.ForAsync drops Directory sync, which is the required behavior when it is not configured. CommandPaletteRanker gives a name prefix its top tier, so the page named 'Microsoft 365 sign-in' outranks 'Credentials: Link Microsoft 365' for administrators. The old ranking expectation is kept for principals without settings.write and for the query 'link microsoft', and a new case asserts that the linking command is still among the matches. The reason is recorded in work.md.

Coverage: the palette fixture cannot show Directory sync when it is configured, but navigation-destinations-tests.cs compares menu, palette and agent for a configured administrator, so that case is covered.

Screenshots: titles match the content, the next step comes first, the menu highlights the right entry at both setup addresses, and the Authentication links sit under Microsoft 365. No UI file changed in this pass, so the images are still current.

Record: Results and How to validate cover this delta. The Goal restatement matches the task and the send-back. The branch merges with origin/master without conflicts, and the commits it lacks change only kanban files.

Conclusion: M1 to M12 remain fixed and there are no new findings. CI has not yet reported on this fix.
