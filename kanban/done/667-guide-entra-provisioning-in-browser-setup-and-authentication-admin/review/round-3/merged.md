# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 4badbaa869aaa3e4ce17e15233bc83037e1f01e3..798083149dc23addca2e2002a536ed1665bfc27b
- Round: 3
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

Violation, resolved in round 2. Every remote failure was reported as missing tenant consent. Consent denials and other authorization failures now reach separate messages, with tests for each. This round's delta does not touch that code.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-deploy/references/entra-provisioning.md:101

Opportunity, resolved in round 2. The deployment reference did not mention the guide. It now has a Browser guide section covering both entry points, saving Restricted tenants first, and plan expiry.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:52

Opportunity, resolved in round 2. The Setup action was hidden until settings loaded and carried Authentication copy. The link now always renders above the checklist, and the save reminder appears only on Authentication. The spacing gap that move left was M8, now fixed.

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

Opportunity, resolved. On Setup the guide button touched the checklist card. The .setup-checklist section now has margin-block-start var(--twe-space-3), the same spacing token used between its rows and below the Authentication guide block. The retaken admin-setup.png shows a clear gap above the three loaded rows.

### M9 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:12

Opportunity, resolved. The SetupPage Design region said an empty list renders one sentence and no button. It now says the Microsoft 365 guide link always appears above the checklist, even before the first fetch, that the checklist stays hidden until settings arrive, and that an empty checklist has no row buttons. That matches the markup. setup-page-render-tests.cs now asserts data-qa=OpenEntraGuide for an empty list and after the last row is dismissed.

## Evidence

- evidence/admin-authentication.png
- evidence/admin-setup.png

## Reviewer summary

Round 3 reviewed the fix commit c60ecd39a (delta 4badbaa86..798083149). Both findings left open by round 2 are fixed, there are no new findings, and the disposition is clean.

- M8: the Setup checklist card now has a top margin. The retaken admin-setup.png shows a clear gap between the Microsoft 365 button and the card.
- M9: the SetupPage Design region now says the guide link always appears above the checklist, even before settings load, and that an empty list has no row buttons. Two render tests now assert the guide button is present, for an empty list and after the last row is dismissed.

M1 to M7 stay fixed; this delta does not touch their code. The product change is one CSS line, Design region text and two added test assertions. The implementer restatement still matches the task, so no misread was recorded.

I ran no build, tests or audit and relied on the recorded Results. They cover this fix: a clean build, the Setup render tests, the Authentication Playwright test and a passing audit. The record says the generated-app runs date from the initial implementation and were not repeated for this fix.

I added the review disposition to Results in work.md and left it unstaged for the host. The remaining live Entra checks belong to task 677, and the first live creation to task 669. The branch was 48 commits behind its base at the last local, unfetched check, so CI on the pull request should confirm the merged result.
