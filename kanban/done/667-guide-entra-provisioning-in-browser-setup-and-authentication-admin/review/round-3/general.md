# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 4badbaa869aaa3e4ce17e15233bc83037e1f01e3..798083149dc23addca2e2002a536ed1665bfc27b
- Round: 3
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

Violation, resolved in round 2. Every remote failure was reported as missing tenant consent. Consent denials and other authorization failures now reach separate messages, with tests for each. This round's delta does not touch that code.

### M4 — Severity: suggestion — Status: fixed

- Location: skills/tw-deploy/references/entra-provisioning.md:101

Opportunity, resolved in round 2. The deployment reference did not mention the guide. It now has a Browser guide section covering both entry points, saving Restricted tenants first, and plan expiry.

### M5 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:52

Opportunity, resolved in round 2. The Setup action was hidden until settings loaded and carried Authentication copy. The link now always renders above the checklist, and the save reminder appears only on Authentication. The spacing gap that move left was M8, now fixed.

### M6 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs:353

Opportunity, resolved in round 2. The guide's safety logic was untested. Tests now cover a policy change after preview, Any mode, denied and failed authorization, cancel and recovery. This round's delta does not touch those tests.

### M7 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-server/entra-provisioning-guide.cs:16

Opportunity, resolved in round 2. The configuration source was shown as a .NET class name. Providers now map to plain labels.

### M8 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor.css:5

Opportunity, resolved. On Setup the guide button touched the checklist card. The .setup-checklist section now has margin-block-start var(--twe-space-3), the same spacing token used between its rows and below the Authentication guide block. The retaken admin-setup.png shows a clear gap above the three loaded rows.

### M9 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:12

Opportunity, resolved. The SetupPage Design region said an empty list renders one sentence and no button. It now says the Microsoft 365 guide link always appears above the checklist, even before the first fetch, that the checklist stays hidden until settings arrive, and that an empty checklist has no row buttons. That matches the markup. setup-page-render-tests.cs now asserts data-qa=OpenEntraGuide for an empty list and after the last row is dismissed.

## Reviewer notes

Reviewed the delta since round 2, 4badbaa86..798083149: SetupPage.razor, SetupPage.razor.css, setup-page-render-tests.cs, the retaken Setup screenshot, the evidence readme and work.md. Also read EntraProvisioningLink.razor and the Authentication page CSS to compare spacing.

Correctness: the product change is one margin declaration on a native section element, so CSS isolation applies it, and it uses an existing spacing token. No behavior changed. The Design region text matches the markup: the link is outside the settings condition and the checklist is inside it.

Tests: two assertions were added and none removed or loosened. They cover the empty list and the state after the last row is dismissed. The state before the first fetch has no assertion of its own, but the link renders unconditionally, so this is not a finding.

Product pages: on Setup, the title, the guide action and the checklist now read as separate parts, and the button label says what it opens. On Authentication, the title fits the content, the guide action and its save reminder sit above the policy form, and Save is enabled.

Record: Results covers this fix with a clean build, both affected test files and a passing audit, and says the generated-app runs were not repeated. That is reasonable for a spacing and comment change. The implementer restatement matches the task.

Conclusion: M8 and M9 are fixed, M1 to M7 stay fixed, and there are no new findings.
