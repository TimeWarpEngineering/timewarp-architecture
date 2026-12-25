# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: af1daf44d9c59e8f1d6fd4819fe3e1cbfb0b6df8..4badbaa869aaa3e4ce17e15233bc83037e1f01e3
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 2 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/entra-provisioning.cs:187

Violation, resolved. The guide could not finish the documented lost-password recovery. ReconcileAsync now uses one NeedsReconciliation check for the preview action, the confirmation gate and the last check before addPassword. The plan returns to a normal action once ReconciledOperation matches and the orphan credential is gone. Plan.CanApply replaces the repeated string checks in the endpoint and the guide, and the page names EntraProvisioning:ReconciledOperation. The create case of the guide test loses the password response, asserts approval stays blocked before the setting and while the orphan remains, then recovers through to Restart required.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: kanban/in-progress/667-guide-entra-provisioning-in-browser-setup-and-authentication-admin/evidence/readme.md:1

Violation, resolved. The earlier screenshots did not show the change. admin-setup.png now shows the guide button above three loaded checklist rows. admin-authentication.png shows the button and reminder above the loaded policy form with Save enabled. Both come from the Playwright test, which waits for content.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/entra-provisioning-endpoints.cs:107

Violation, resolved. Every remote failure was reported as missing tenant consent. OnRemoteFailure now sends access_denied, consent_required, AADSTS65001 and the missing delegated grant to denied, and everything else to authorization-failed, which names the provisioning credential and callbacks. No raw error is shown. OnAuthorizationCodeReceived keeps the guide context for failures that carry no properties. Tests cover a denial, a missing scope and a failed code exchange, each with its own message.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-deploy/references/entra-provisioning.md:101

Opportunity, resolved. The deployment reference did not mention the guide. It now has a Browser guide section covering both entry points, saving Restricted tenants first, and plan expiry when saved settings change. The form protocol is kept as the scripted alternative, the Enabled row is corrected, and the endpoint Design region describes guide mode and the policy version check.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:52

Opportunity, resolved. The Setup action was hidden until settings loaded and carried Authentication copy. EntraProvisioningLink now renders above the settings condition and outside the checklist section. The save reminder lives only in AuthenticationPage.razor, with spacing before the App registration tenant line. The gap missing on Setup after this move is recorded as M8.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-server-integration-tests/features/identity/entra-provisioning-tests.cs:353

Opportunity, resolved. The guide's safety logic was untested. The guide cases now change the saved policy after preview and assert that confirm and apply both return the expired message, with zero Graph writes at that point. They also check the Any mode guidance, the denied and authorization-failed redirects, and refusal of the old revision after cancel. The expected create write count rose from 3 to 4 because the scenario now includes a lost password attempt, so it is not a weakened assertion.

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/entra-provisioning-guide.cs:16

Opportunity, resolved. The configuration source was shown as a .NET class name. Providers now map to Environment variables, Command line, Managed provisioning, the JSON file name, Default or Application configuration. admin-entra-provisioning.png shows the plain label, and the guide test asserts one.

### M8 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:52

Opportunity. On Setup the guide button touches the checklist card. Trigger (produced): open Admin Setup with settings loaded, as in evidence/admin-setup.png. The button's bottom border sits directly on the card's top border with no gap. The M5 fix moved the button out of the card, which had supplied the spacing, and added a margin only on Authentication. Impact: the main new action on the page looks fused to the panel below it, in every generated app. Fix: give the link block the same spacing on Setup, for example a wrapper with margin-block-end var(--twe-space-3) or larger in SetupPage.razor.css. Putting that margin in one EntraProvisioningLink.razor.css would serve both pages. Retake admin-setup.png. Recurrence: the retaken screenshot; no tooling is warranted.

### M9 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:13

Opportunity, Design region drift. The SetupPage Design region says an empty list still renders the page with one sentence, "Nothing is waiting.", and no button. Trigger (produced): the checklist is empty, or settings have not loaded. The Microsoft 365 guide button now always renders, and the region does not mention it. Impact: a Design region is the intent source reviewers and agents rely on, so a later edit could remove or hide the button to match it. Fix: say that the guide link always renders above the checklist, including before the first fetch, and that an empty list has no row buttons. Recurrence: optionally assert data-qa=OpenEntraGuide in Say_Nothing_Is_Waiting_When_The_List_Is_Empty in setup-page-render-tests.cs.

## Evidence

- evidence/admin-authentication.png
- evidence/admin-setup.png
- evidence/admin-entra-provisioning.png

## Reviewer summary

Round 2 reviewed the fix commit 602c5d9c2 (delta af1daf44d..4badbaa86). All seven round 1 findings are fixed. Two small new nits are open, both on the Setup page.

What was confirmed by reading the code, the tests and the screenshots:
- M1: lost-password recovery now finishes in the guide. Preview and apply use the same reconciliation check, and a test drives it through to Restart required.
- M2: the retaken screenshots show loaded pages.
- M3: consent denials and other authorization failures now reach separate messages.
- M4: the tw-deploy reference describes the guide.
- M5: the guide action always shows on Setup, and the save reminder appears only on Authentication.
- M6: policy change, Any mode, denied, failed exchange, cancel and recovery now have guide tests.
- M7: the configuration source uses plain labels.

New findings:
- M8 (nit): on Setup the guide button touches the checklist card with no gap, as admin-setup.png shows. Moving the button out of the card in the M5 fix caused this.
- M9 (nit): the SetupPage Design region still says an empty checklist renders one sentence and no button, but the guide button now always renders.

The implementer restatement matches the task, so no misread was recorded. I ran no build, tests or audit and relied on the recorded Results. A read-only merge-tree against the local origin/master reported no conflicts. I changed no files.

One thing to watch: work.md does not say whether the generated-app smoke and its 8/8 and 1/1 test runs were repeated after the fix commit, because those lines are unchanged from round 1. The default template smoke in PR CI covers the generated app.

## Reviewer detail

fix pass needed for open findings M8, M9
