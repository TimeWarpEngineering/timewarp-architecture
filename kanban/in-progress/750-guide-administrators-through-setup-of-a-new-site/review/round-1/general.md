# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: d3ecc4f09a0b4d9e8348ecdde344aac9ed3c7d0f..42fcc9962e44aaeec35e33199abd65f3f8fb7af7
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:86

Violation. RefreshAsync filters steps with a hard-coded `step.PagePath != "/Admin/Mail" || CanUseMail` check, and otherwise only asks whether the route exists in PageRegistry. The Design region of navigation-destinations.cs states "One policy filter for every surface that lists pages", and every PageRegistryEntry already carries its Policy. Trigger (produced): the task lets a feature contribute a step, and the handoff tells downstream apps to keep custom setup entries. A step pointing at /admin/jobs (AdminJobsRead), /Admin/Roles (AdminRolesRead) or a local page with its own policy is shown to any settings.write holder, even one who cannot open it. Impact: the walkthrough sends that administrator to a 403, and each new step with a different policy needs another path check in the page. Fix: inject IAuthorizationService, get the permitted pages from NavigationDestinations.ForAsync(user, authorizationService), keep steps whose PagePath matches a permitted Url, and delete CanUseMail and the "/Admin/Mail" literal. Recurrence: extend Show_Only_Registered_And_Permitted_Steps with a step whose page has a policy other than settings.write or AdminAccess.

### M2 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:129

Opportunity. The step h2 and the "Required actions" h3 have no type class, so they render at the default heading sizes. In setup-page.png "Administrator access" is visibly larger than the page title "Setup", and "Required actions" is about the same size as the title. Trigger (produced): every visit to /Admin/Setup. Impact: the page hierarchy is inverted, and the cards do not match Settings, where card titles use twe-type-section-title. Fix: add class twe-type-section-title to the step h2 (keep the h2 for the focus reference), and give the second card Title="Required actions" in place of the raw h3, which also gives the card its Ask tag label. Recurrence: assert the class in setup-page-render-tests.

### M3 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor.css:42

Opportunity. The native <progress> is styled only with width, so it uses the browser's accent color. setup-page.png and setup-finished.png show a bright blue bar next to the purple brand. Trigger (produced): every generated app with its own BrandOptions. Impact: the bar never follows the brand, while the task asks that the generated app keep its own branding and the role-token convention exists so a rebrand reaches every component. Fix: add `accent-color: var(--twe-primary);` to `.setup progress`, and check dark mode. Recurrence: BrandRoleTokens_Should_ looks for hue tokens and cannot see an unstyled native control, so a render or browser check is the practical guard.

### M4 — Severity: suggestion — Status: open

- Location: tests/container-apps/web/web-spa-integration-tests/features/admin/setup-page-render-tests.cs:52

Opportunity. The new automated tests cover the step list, step filtering and the decision label. Nothing covers the behavior this task adds: Next, Back and Skip, restoring the bookmark, Finish blocked while a decision is open, Finish refused when settings changed during review, reopening the affected step on drift, and the failed-read Retry view. work.md records these only as a one-time manual browser run. Trigger (produced): any later edit to MoveAsync, FinishAsync, Revision or the SetupProgress handler. Impact: a regression in the rule that a required failure is never marked complete would pass CI here and ship in every generated app. Fix: in the existing SetupSpa host, add a principal-id claim and a fake ILocalStorageService, then test skip and resume, Finish with an open row, a version change between review and Finish, a finished bookmark with a new open row landing on that step, and a failed settings read. The file's Design region should describe the new cases.

### M5 — Severity: suggestion — Status: open

- Location: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:5

Opportunity. The Design regions still describe only the old checklist. This file's region does not mention Steps, how a feature adds a step (id, status, guidance, page path, Optional, applicability), or DecisionLabel, and it still says the assistant row is handled by "This is intended" although that button now reads "Turn off Ask for everyone". The region in authentication-setup-checklist-item-contracts.cs says the page shows "This is intended" and does not cover SetupStep or DecisionLabel, which also lack the [Description] text that the older members of that type carry. Trigger (produced): the next person adding a setup step, including tasks 751 and 752. Impact: the recorded intent disagrees with the code, and the extension point the task asked for is undocumented where it lives. Fix: update both regions and add [Description] to DecisionLabel, SetupStep and GetSiteSettings.Response.SetupSteps.

### M6 — Severity: nit — Status: open

- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.mark-authentication-setup-intended.cs:66

Opportunity. The success message depends on whether Ask is currently off, not on which row was acted on. Trigger (produced): turn off Ask first, then press "This is intended" on the passkey row. The message reads "Choice recorded. Ask is off.", as if the passkey choice had turned Ask off. Impact: the task asks each control to name its actual consequence, and this names an unrelated one. Fix: add "Ask is off." only when this action changed AssistantEnabled from true to false, by comparing the snapshot value before ReviseSiteSettings with the response. Recurrence: a handler test that marks another row while Ask is already off.

### M7 — Severity: nit — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor.css:38

Opportunity. `.setup` is centered with margin-inline: auto, while the page title and breadcrumb stay at the left edge. At 1440 pixels (setup-page.png) "Setup" starts near x=268 and the site name, progress and cards start near x=424, so the content looks detached from its title. settings-page.png shows cards aligned with the title. Trigger (produced): any desktop-width visit. Impact: inconsistent placement between admin pages. Fix: keep the 52rem max-width and remove margin-inline: auto so the column starts under the title.

### M8 — Severity: nit — Status: open

- Location: kanban/in-progress/750-guide-administrators-through-setup-of-a-new-site/evidence/setup-drift.png

Opportunity. Two screenshots do not show the reviewed page in its settled state. setup-drift.png reads "1 required actions remaining", but SetupPage.razor now renders "1 required action remaining", so the image predates the final markup. settings-page.png was taken while loading: the Passkeys and Microsoft 365 cards and the footer show spinners, and the account name is missing. Trigger (produced): anyone using the evidence to judge the delivered page. Impact: the record does not match the code under review. Fix: after fixing M2, M3 and M7, retake the Setup screenshots, and retake Settings once the credentials have loaded.

## Reviewer notes

Scope: origin/master...42fcc9962 for source and tests, plus the code it reaches (checklist catalog, mark handler, settings state, ApiDispatch, PageRegistry and NavigationDestinations, Card, Mail page, existing Playwright tests), the kitchen record and the evidence screenshots.

Correctness: Steps are computed on the server from the same AuthenticationPolicy and wiring as the checklist, and the directory step appears only when Microsoft 365 is offered and directory sync is configured. Finish re-reads settings, compares the reviewed revision and requires an empty checklist. A finished review reopens when the version, a step status or an open row changes. A failed read hides the page behind Retry. The bookmark is keyed by principal, is cleared from state with the protected snapshot, and never writes a site setting. ReviseSiteSettings now carries SetupSteps and the Microsoft fields forward. The Playwright tests that drive Setup use data-qa selectors that still exist, so reading them showed no break from the new button label. The one behavioral defect is the page-level permission filter (M1).

Product pages: on setup-page.png the title matches the content, the site name, progress and remaining count are clear, Next is the obvious primary action, and "Turn off Ask for everyone" names its effect. The heading sizes (M2), progress color (M3) and centered column (M7) need work. On settings-page.png the Site administration card is first and its copy is clear, but the page was captured while loading (M8).

Record: the Goal restatement matches the task, so no misread was recorded. Results and How to validate cover build, targeted tests, template smoke, version check, audit and a manual browser run. The gap is automated coverage of the new navigation behavior (M4). Design regions lag the code (M5), and one outcome message can mislead (M6). No gate and no targeted command was run for this review.
