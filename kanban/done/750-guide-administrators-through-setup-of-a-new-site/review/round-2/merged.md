# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 42fcc9962e44aaeec35e33199abd65f3f8fb7af7..942f8b99ec05bc5043f89cec8564f441f4ec20b1
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 3 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:70

Violation. Steps were filtered with a hard-coded /Admin/Mail permission check, so a contributed step with another policy could send an administrator to a 403. Fixed: RefreshAsync keeps only steps whose PagePath is in NavigationDestinations.ForAsync for the current user, and CanUseMail and the path literal are gone. deferAvailability is appropriate because the server already decides whether Directory sync applies, and the page's Design region says so. Show_Only_Registered_And_Permitted_Steps now covers denied Mail and Roles, an allowed Directory sync step and an unregistered page.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:129

Opportunity. The step heading rendered larger than the page title. Fixed: the step h2 uses twe-type-section-title and the second card uses Title="Required actions". setup-page.png shows both below the page title in size, and a render test asserts the class.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor.css:46

Opportunity. The progress bar used the browser's blue. Fixed: accent-color is var(--twe-primary). The screenshots show the brand purple, and work.md records a dark mode check.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tests/container-apps/web/web-spa-integration-tests/features/admin/setup-page-render-tests.cs:90

Opportunity. Navigation, Finish and drift had no automated tests. Fixed: new tests cover skip and resume across scopes, Back and Next clearing a skip, Finish refused with an open requirement, a version change during review, reopening the affected step after Finish, and Retry after a failed read. The Design region describes them.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:6

Opportunity. The Design regions described only the old checklist. Fixed: both regions explain how to add a SetupStep, when Optional allows Skip, and what DecisionLabel names. DecisionLabel, SetupStep and SetupSteps have [Description] text.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.mark-authentication-setup-intended.cs:58

Opportunity. The success message said Ask is off after unrelated choices. Fixed: the handler compares AssistantEnabled before the snapshot is revised with the response, and adds "Ask is off." only when this choice turned it off. A test marks the passkey row with Ask already off and expects "Choice recorded."

### M7 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor.css:36

Opportunity. The Setup column was centered away from its title. Fixed: margin-inline: auto is removed, and setup-page.png shows the site name, progress and cards starting at the title's left edge.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: kanban/in-progress/750-guide-administrators-through-setup-of-a-new-site/evidence/setup-drift.png

Opportunity. Two screenshots did not show the settled page. Fixed: all five were retaken. setup-drift.png reads "1 required action remaining", and settings-page.png shows the loaded passkey, Microsoft 365 card and account name with no spinners.

## Evidence

- setup-page.png
- settings-page.png
- setup-drift.png
- setup-finished.png
- setup-phone.png

## Reviewer summary

Round 2 reviewed the fix pass c0f41b1c2..942f8b99e against the eight round 1 findings. All eight are fixed and I found no new defects, so the disposition is clean.

- Setup now filters steps through the shared page-policy filter, so an administrator only sees steps whose page they can open.
- The heading sizes, left alignment and brand-colored progress bar are corrected in both the code and the new screenshots.
- New tests cover skip and resume, blocked Finish, settings changed during review, drift after Finish, and Retry.
- The Design regions now describe how to add a step.
- The "Ask is off" message appears only when that choice turned Ask off.

The Goal restatement matches the task, so I recorded no misread. I ran no build, tests, audit, hooks or targeted command. The gate results are the implementer's record: after the fixes, the build was clean, 11 Setup page tests passed, and the audit had 0 failures and 6 warnings. Template smoke was recorded before the fix pass and not repeated. The fixes touch no feature flags or template symbols, and the PR gate runs smoke again.

I added the review disposition to Results in work.md and left it unstaged for the host. The branch was 5 commits behind master when I checked, without a fetch.
