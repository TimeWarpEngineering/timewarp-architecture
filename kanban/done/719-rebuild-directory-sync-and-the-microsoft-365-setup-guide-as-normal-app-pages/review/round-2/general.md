# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 92d3d206de1ff7181b5d96b89be2d2f6245d75fd..bc3061cd9e088be13a5f98dd442cfebd8709d25c
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/analyzers/timewarp-architecture-convention-analyzers/server-html-analyzer.cs:34

Violation. TWA0059 missed an HTML content type set through response headers. Fixed: IsHtml now unwraps IConversionOperation operands before reading the constant. server-html-analyzer-tests.cs covers the typed and the indexed header with a StringValues-like type, plus a JSON header that must not be reported.

### M2 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-spa-integration-tests/features/admin/microsoft-administration-render-tests.cs:39

Violation. Guide cases covered by the old HTML tests were dropped. Fixed: render tests cover the discover, confirm, apply and blocked 'Issuing password' states, including the form token, revision and recovery text. A server test checks requiresReconciliation, and another checks that a refused confirm with challenge=true redirects to ?guide=expired.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/directory-sync/directory-endpoints.cs:85

Violation. A committed apply could be reported as failed when the administrator name lookup failed. Fixed: the lookup is one FindManyAsync over distinct ids, outside the sync try block. A failure logs a warning and falls back to 'Unknown administrator'. A test applies with a profile store that throws and expects the applied notice and the history row.

### M4 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor.css:6

Opportunity. Stretched buttons and tight preview spacing. Fixed: an actions class on the inner stack of both pages gives buttons their natural width, the sentences have room above the rules, and the cells of a person row are aligned. Confirmed in directory-sync-page.png, nav-menu.png and admin-entra-provisioning-guide-plan.png.

### M5 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:95

Opportunity. Run history used a local-time offset format. Fixed: it uses the UTC format of the other administrator pages. A render test asserts 2026-12-29T08:20:00Z, and directory-sync-page.png shows it.

### M6 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-contracts/microsoft-administration.cs:8

Opportunity. The guide's next action was a string. Fixed: GuideAction is an enum in the contract, RequiresReconciliation replaces the status comparison in the page, and GuideSteps owns the conversion between a step and its URL value.

### M7 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/application/navigation/navigation-destinations.cs:28

Opportunity. Only the menu hid Directory sync when it was unavailable. Fixed for the reported case: the shared destination filter now applies availability, SignInState.IsRouteAvailable is gone, and the destination test covers both the unavailable and the available state. The fix introduced a timing problem on the site map, tracked as M11.

### M8 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-contracts/microsoft-administration.cs:34

Opportunity. The Failed flag was dead. Fixed: it is deleted from View, DirectoryData and the three mock factories, and the 'History unavailable.' branch is gone.

### M9 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:53

Opportunity. Group order after the locks depended on the data. Fixed: ThenBy(group.Key) gives a stable order, and a render test with reversed rows checks the heading order.

### M10 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:352

Opportunity. The two links on Authentication were misplaced. Fixed: both are under the Microsoft 365 heading with normal spacing, as authentication-page.png and entra-provisioning-link.png show.

### M11 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/application/pages/SiteMapPage.razor:39

Violation. The site map omits Directory sync for an administrator who can use it. Trigger (produced): in an app with directory sync configured and offered, an administrator opens /SiteMap by address or refreshes it. SiteMapPage builds Groups once, as soon as the authentication state is known, and returns early until that task changes. AuthenticationStateListener sets DirectorySyncAvailable later, after its profile, credentials and site settings requests, so the new check in NavigationDestinations.ForAsync still sees false and the cached list is never rebuilt. Impact: the menu shows Directory sync while the site map does not, until the person leaves the page and returns. The NavigationDestinations Design region and the M7 entry in Results both say these surfaces check the current offer. Before this fix pass the site map always listed the page. Found by reading the code, not reproduced in a browser. Fix: apply availability when the site map renders, as NavMenu does with deferAvailability and IsAvailable, or rebuild Groups when DirectorySyncAvailable changes, and update the page's Design comment. Recurrence: a site map test that renders first, then sets DirectorySyncAvailable to true, and expects the Directory sync entry to appear.

### M12 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/MicrosoftSetupPage.razor:73

Opportunity. The approval step is hard to read, although the send-back asked for labelled values instead of walls of text. Trigger (produced): discovery finds a change, so the page shows a plan, as in microsoft-setup-page.png. The plan title 'Upgrade' is an h3 with no type class, so it renders larger than the h2 section titles around it. The plan facts follow as four paragraphs with no space between them, including raw text such as 'Create service principal: True'. They sit under 'Current settings', although they describe the proposed change, and the 'Approve changes and authorize write' button above has no sentence saying what is being approved. Impact: the administrator is asked to approve a directory write before seeing what it does, and the heading order looks wrong. Fix: put the plan in its own Section, such as 'Proposed changes', directly after Next step, show its facts as labelled values like the current settings with Yes or No for the two flags, and add one sentence above the approve button that points to it. Keep every fact, then retake microsoft-setup-page.png. Recurrence: extend the confirm render test to assert the section title and the labels.

## Reviewer notes

Scope was the fix delta since round 1 (7aeeacc8e, plus the kanban landing commit bc3061cd9) and the code it reaches: the TWA0059 analyzer, the directory endpoints, the Microsoft contracts and status projection, both pages and their styles, the navigation filter and its consumers, the new authorization handler, and the changed tests.

M1 to M10 are resolved in the code and, where round 1 asked for it, covered by a test or a retaken screenshot.

New behavior checked: the availability handler is also registered in web-server, because the SPA services are composed there for prerender. That makes each authorization check build a Store, but the Store constructor only keeps references, so I raised no finding. The palette builds its list when it opens and the agent reads destinations when it is asked, so both see the current offer. The site map caches its list before the offer is fetched, which is M11.

Pages judged from the required screenshots: Directory sync now reads like its neighbours, with natural button widths, clear groups with counts, and aligned rows. Authentication places its two links under Microsoft 365. The guide's start and plan steps are clear, with the next step first and labelled settings below, and the menu entry is highlighted at both addresses. The approval state in microsoft-setup-page.png still has a heading and layout problem, which is M12.

The Results record covers the fix pass with a clean build, the six affected test files, browser checks and an audit. Template smoke was recorded only before the fix pass. The implementer's restatement matches the task and the send-back.
