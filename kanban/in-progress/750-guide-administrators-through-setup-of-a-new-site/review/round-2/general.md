# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 42fcc9962e44aaeec35e33199abd65f3f8fb7af7..942f8b99ec05bc5043f89cec8564f441f4ec20b1
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:70

Violation. Steps were filtered with a hard-coded /Admin/Mail permission check, so a contributed step with another policy could send an administrator to a 403. Fixed: RefreshAsync keeps only steps whose PagePath is in NavigationDestinations.ForAsync for the current user, and CanUseMail and the path literal are gone. deferAvailability is appropriate because the server already decides whether Directory sync applies, and the page's Design region says so. Show_Only_Registered_And_Permitted_Steps now covers denied Mail and Roles, an allowed Directory sync step and an unregistered page.

### M2 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor:129

Opportunity. The step heading rendered larger than the page title. Fixed: the step h2 uses twe-type-section-title and the second card uses Title="Required actions". setup-page.png shows both below the page title in size, and a render test asserts the class.

### M3 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor.css:46

Opportunity. The progress bar used the browser's blue. Fixed: accent-color is var(--twe-primary). The screenshots show the brand purple, and work.md records a dark mode check.

### M4 — Severity: suggestion — Status: fixed

- Location: tests/container-apps/web/web-spa-integration-tests/features/admin/setup-page-render-tests.cs:90

Opportunity. Navigation, Finish and drift had no automated tests. Fixed: new tests cover skip and resume across scopes, Back and Next clearing a skip, Finish refused with an open requirement, a version change during review, reopening the affected step after Finish, and Retry after a failed read. The Design region describes them.

### M5 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:6

Opportunity. The Design regions described only the old checklist. Fixed: both regions explain how to add a SetupStep, when Optional allows Skip, and what DecisionLabel names. DecisionLabel, SetupStep and SetupSteps have [Description] text.

### M6 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/settings/site-settings-state/site-settings-state.mark-authentication-setup-intended.cs:58

Opportunity. The success message said Ask is off after unrelated choices. Fixed: the handler compares AssistantEnabled before the snapshot is revised with the response, and adds "Ask is off." only when this choice turned it off. A test marks the passkey row with Ask already off and expects "Choice recorded."

### M7 — Severity: nit — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/SetupPage.razor.css:36

Opportunity. The Setup column was centered away from its title. Fixed: margin-inline: auto is removed, and setup-page.png shows the site name, progress and cards starting at the title's left edge.

### M8 — Severity: nit — Status: fixed

- Location: kanban/in-progress/750-guide-administrators-through-setup-of-a-new-site/evidence/setup-drift.png

Opportunity. Two screenshots did not show the settled page. Fixed: all five were retaken. setup-drift.png reads "1 required action remaining", and settings-page.png shows the loaded passkey, Microsoft 365 card and account name with no spinners.

## Reviewer notes

I reviewed the fix delta c0f41b1c2..942f8b99e, the full current SetupPage, the setup catalog and its contracts, the SetupProgress and MarkAuthenticationSetupIntended handlers, NavigationDestinations, the render tests, the work.md record and all five screenshots.

All eight round 1 findings are fixed.

I checked two risks the fixes could have added:
- The policy filter adds an await between marking the settings loaded and filling the step list, and a render in that gap would index an empty list. By reading the code, I found the SPA's only registered custom authorization handler completes synchronously and the authentication task has already completed, so the gap does not open.
- The page defers the browser's Directory sync availability check. The server already includes that step only when Microsoft 365 is offered and the directory is configured, so deferring it does not show an inapplicable step.

Finish still re-reads the server, compares the reviewed revision and stays blocked while any decision is open. Navigation writes only the browser bookmark.

As product pages, Setup and Settings read well. Each title matches its content, the heading sizes are in order, the cards line up with the title, and the button that disables Ask names its effect.

The recorded gates cover the fix delta, except that template smoke was not repeated after it. I raised no finding for that because the fixes change no feature flags or template symbols and the PR gate runs smoke. Conclusion: clean.
