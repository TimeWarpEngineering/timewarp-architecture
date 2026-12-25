# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 3fcbab98f89a03838d104ff2ed956b4fe1352433..0824ece47e5623ac493dc3f7fa0707dc9c0e64e2
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/entra-provisioning.cs:187

Violation, resolved in round 2. The guide could not finish the documented lost-password recovery. Preview, confirmation and the last check before addPassword now share one NeedsReconciliation check, and the guide test recovers through to Restart required. This round's delta does not touch that code.

### M2 — Severity: bug — Status: fixed

- Location: kanban/in-progress/667-guide-entra-provisioning-in-browser-setup-and-authentication-admin/evidence/readme.md:1

Violation, resolved in round 2. The first screenshots did not show the change. Both admin screenshots, reopened this round, show loaded pages with the guide button visible.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-server/entra-provisioning-endpoints.cs:107

Violation, resolved in round 2. Every remote failure was reported as missing tenant consent. Consent denials and other authorization failures now reach separate messages, with tests for each. This round changes only the visibility of the route constant in that file.

### M4 — Severity: suggestion — Status: fixed

- Location: skills/tw-deploy/references/entra-provisioning.md:101

Opportunity, resolved in round 2. The deployment reference did not mention the guide. It now has a Browser guide section covering both entry points, saving Restricted tenants first, and plan expiry.

### M5 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:52

Opportunity, resolved in round 2. The Setup action was hidden until settings loaded and carried Authentication copy. The link now always renders above the checklist, and the save reminder appears only on Authentication.

### M6 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs:353

Opportunity, resolved in round 2. The guide's safety logic was untested. Tests now cover a policy change after preview, Any mode, denied and failed authorization, cancel and recovery. This round's delta does not touch those tests.

### M7 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-server/entra-provisioning-guide.cs:16

Opportunity, resolved in round 2. The configuration source was shown as a .NET class name. Providers now map to plain labels.

### M8 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor.css:5

Opportunity, resolved in round 3. On Setup the guide button touched the checklist card. The checklist section now has a top margin from the shared spacing token, and admin-setup.png shows the gap.

### M9 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:12

Opportunity, resolved in round 3. The SetupPage Design region said an empty list renders no button. It now says the Microsoft 365 guide link always appears above the checklist, which matches the markup, and render tests assert the link for an empty list and after the last row is dismissed.

## Reviewer notes

Reviewed the delta since round 3, b04badbaf..0824ece47: entra-provisioning-endpoints.cs, web-server-open-api-excluded-routes.cs and work.md. Also read the endpoint mapping, its call in program.cs, the served-route coverage test, the shared discovery coverage code and its tests, and the failure log of CI run 51734102089.

Correctness: the CI log names exactly two unlisted entries, GET and POST /admin/entra-provisioning. The endpoint maps exactly those two methods and is mapped unconditionally, so both rows describe routes that are always served. It is excluded from the API description, so listing it as an excluded route is the right remedy. Both rows use the constant the map call uses, as the file's Design region requires. The constant went from private to internal and nothing else in the endpoint changed.

Tests: no assertion was changed, removed or narrowed. The coverage test checks each method separately, so it guards both rows.

Product pages: on Setup, the title, the guide button and the checklist card read as separate parts, with a visible gap. On Authentication, the title fits the content, and the guide button and its save reminder sit above the policy form. This delta changes neither page.

Record: Results covers this fix with a clean build, the previously failing test file and a passing audit. The full integration suite was not rerun locally, so CI has to confirm it. The implementer restatement matches the task.

Conclusion: the CI failure is addressed at its cause, M1 to M9 stay fixed, and there are no new findings.
