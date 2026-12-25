# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 3fcbab98f89a03838d104ff2ed956b4fe1352433..0824ece47e5623ac493dc3f7fa0707dc9c0e64e2
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 3 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/entra-provisioning.cs:187

Violation, resolved in round 2. The guide could not finish the documented lost-password recovery. Preview, confirmation and the last check before addPassword now share one NeedsReconciliation check, and the guide test recovers through to Restart required. This round's delta does not touch that code.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/667-guide-entra-provisioning-in-browser-setup-and-authentication-admin/evidence/readme.md:1

Violation, resolved in round 2. The first screenshots did not show the change. Both admin screenshots, reopened this round, show loaded pages with the guide button visible.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/entra-provisioning-endpoints.cs:107

Violation, resolved in round 2. Every remote failure was reported as missing tenant consent. Consent denials and other authorization failures now reach separate messages, with tests for each. This round changes only the visibility of the route constant in that file.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-deploy/references/entra-provisioning.md:101

Opportunity, resolved in round 2. The deployment reference did not mention the guide. It now has a Browser guide section covering both entry points, saving Restricted tenants first, and plan expiry.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:52

Opportunity, resolved in round 2. The Setup action was hidden until settings loaded and carried Authentication copy. The link now always renders above the checklist, and the save reminder appears only on Authentication.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs:353

Opportunity, resolved in round 2. The guide's safety logic was untested. Tests now cover a policy change after preview, Any mode, denied and failed authorization, cancel and recovery. This round's delta does not touch those tests.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/entra-provisioning-guide.cs:16

Opportunity, resolved in round 2. The configuration source was shown as a .NET class name. Providers now map to plain labels.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor.css:5

Opportunity, resolved in round 3. On Setup the guide button touched the checklist card. The checklist section now has a top margin from the shared spacing token, and admin-setup.png shows the gap.

### M9 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:12

Opportunity, resolved in round 3. The SetupPage Design region said an empty list renders no button. It now says the Microsoft 365 guide link always appears above the checklist, which matches the markup, and render tests assert the link for an empty list and after the last row is dismissed.

## Evidence

- evidence/admin-authentication.png
- evidence/admin-setup.png

## Reviewer summary

Round 4 reviewed the fix for the red CI run (commit 95b3cd54b, delta b04badbaf..0824ece47). The fix is correct, there are no new findings, and the disposition is clean.

CI run 51734102089 failed one web-server integration test. The server served GET and POST /admin/entra-provisioning, but neither was listed as an API operation or as an excluded route. I confirmed that in the CI log. The fix adds one exclusion row for each method and builds both from the same route constant the endpoint is mapped with, so a rename moves them together. The test itself was not changed or loosened.

M1 to M9 stay fixed; this delta does not touch the code behind them. The implementer restatement still matches the task, so no misread was recorded.

I ran no build, tests or audit. The recorded Results cover this fix: a clean build, a pass of the test file that failed in CI, and a passing audit. The full integration suite was not rerun locally. No CI checks were reported for the branch when I looked, so a green run on the pull request is still needed. The branch is also 50 commits behind its base at the last local, unfetched check.

I updated the review disposition in work.md and left it unstaged for the host. The remaining live Entra checks belong to task 677, and the first live creation to task 669.
