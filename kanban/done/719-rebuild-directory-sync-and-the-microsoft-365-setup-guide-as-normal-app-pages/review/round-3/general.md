# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: bc3061cd9e088be13a5f98dd442cfebd8709d25c..ae2f85bc471035379f77a1fee56a7b8152ac4c6a
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/analyzers/timewarp-architecture-convention-analyzers/server-html-analyzer.cs:34

Violation. TWA0059 missed an HTML content type set through response headers. Fixed in round 2: IsHtml unwraps conversion operands before reading the constant, and analyzer tests cover the typed and the indexed header. Not touched by this fix pass.

### M2 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-spa-integration-tests/features/admin/microsoft-administration-render-tests.cs:39

Violation. Guide cases covered by the old HTML tests were dropped. Fixed in round 2: render tests cover the discover, confirm, apply and blocked states, and server tests cover reconciliation and the refused challenge redirect. This fix pass kept those cases and replaced one text assertion with label and value checks for both write flags.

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

Opportunity. Only the menu hid Directory sync when it was unavailable. Fixed: the shared destination filter applies availability for every surface. The site map timing problem this introduced was M11, which is now fixed too.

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

Violation. The site map omitted Directory sync for an administrator who could use it, because it read availability once, before the offered methods arrived. Fixed: SiteMapGroups.ForAsync takes deferAvailability, the page caches only the policy results, filters each group with NavigationDestinations.IsAvailable on every render, and skips a group left empty. This is the same pattern NavMenu uses, and both Design comments were updated. The new test Show_Directory_Sync_When_Offered_After_First_Render renders first, sets DirectorySyncAvailable, re-renders and expects the entry. The recorded browser smoke with a delayed response and site-map-page.png agree.

### M12 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/MicrosoftSetupPage.razor:68

Opportunity. The approval step was hard to read, with an oversized heading and run-together plan text under Current settings. Fixed: a 'Proposed changes' section follows Next step, every plan fact is a labelled value, the two write flags show Yes or No, and a sentence above the approve button says to review the changes below. The stray h3 is gone and the text about the saved list now points to Current settings. The confirm render test asserts the section title, the labels and both flag values, and microsoft-setup-page.png was retaken.

## Reviewer notes

Reviewed the fix delta bc3061cd9..ae2f85bc4: MicrosoftSetupPage.razor, SiteMapPage.razor, site-map-groups.cs, navigation-destinations.cs, the two changed test files, the evidence and work.md.

Correctness: the site map now follows the NavMenu pattern. Policy results are cached per authentication state and availability is read from SignInState during render. The default for SiteMapGroups.ForAsync is unchanged, so its other caller, the navigation test fixture, keeps the filtered result. Empty groups are skipped, which matches the SiteMapGroups Design rule.

Setup page: I compared the removed plan markup with the new section and every fact is still there. I also traced the plans that cannot be applied (unsupported audience, unknown audience, lost password). They show their guidance as the Action value, omit the target and write rows, and offer no approve button, so the section stays truthful in those states.

Tests: the one replaced assertion is stricter than before because it checks label and value pairs and uses a different value for each flag. No check was weakened or silenced.

Screenshots: titles match content, the next step comes first, the menu highlights the right entry at both setup addresses, and the Authentication links sit under Microsoft 365.

Record: Results and How to validate cover this delta. Template smoke is recorded only for the initial implementation, so CI covers it for the later commits. The Goal restatement matches the task and the send-back.

Conclusion: M11 and M12 are fixed, M1 to M10 remain fixed, and there are no new findings.
