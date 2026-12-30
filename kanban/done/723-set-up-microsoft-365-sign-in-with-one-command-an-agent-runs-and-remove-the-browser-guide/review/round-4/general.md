# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 07b2c649c4ccad7a969bce4455eb94dc5d9868b5..d41d8e77a78b8b74081c3ef75eb2f58bda304978
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/settings/get-site-settings/get-site-settings-handler-application.cs:92

Violation. A local app on localhost got a wrong status and unusable instructions. Fixed in round 1's fix pass: Development accepts a loopback HTTPS origin, an unset origin reads 'Localhost (automatic)', and the commands omit --public-origin when none is configured. DevelopmentUsesAutomaticCallbacksOrTheConfiguredAddress covers it. Unchanged since round 3.

### M2 — Severity: bug — Status: fixed

- Location: tools/dev-cli/services/entra/deployed-entra.cs:178

Violation. The directory-role lookup called Graph with an OData cast but without the required header and count. Fixed: the request sends $count=true and ConsistencyLevel=eventual, and AuthorizedDirectoryRoleShouldAllowPlanning asserts both. Unchanged since round 3.

### M3 — Severity: bug — Status: fixed

- Location: tools/dev-cli/services/entra/deployed-entra.cs:222

Violation. Deployed status could inspect a different subscription from the one dev deploy used. Fixed: CheckSiteAsync uses the deploy resolver and passes --subscription, and the fixture asserts it. Unchanged since round 3.

### M4 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/settings/get-site-settings/microsoft-setup-instructions-application.cs:29

Violation. The copied deployed command always carried --audience, so a repair or move could narrow the registration. Fixed: the command never carries --audience, and only a first deployed setup tells the agent to ask. Tests cover repair, address change and first setup. Unchanged since round 3.

### M5 — Severity: bug — Status: fixed

- Location: tools/dev-cli/endpoints/entra-setup-command.cs:63

Violation. Options that do not apply to the chosen mode were dropped without a word, and a deployed secret could not be renewed. Fixed: --new-secret appends a new credential for a deployed site, and ModeError refuses options that do not apply. Tests cover renewal and each refusal. Unchanged since round 3.

### M6 — Severity: bug — Status: fixed

- Location: tools/dev-cli/services/entra/deployed-entra.cs:209

Violation. Setup could delete a live, committed credential after switching sites. Fixed: the pending credential is tracked by client id and unique name, apart from the committed one, and only that pending name on that registration is deleted. RenewalAndSwitchingSitesShouldKeepAllCommittedKeys covers it. Unchanged since round 3.

### M7 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/services/entra/deployed-entra.cs:36

Opportunity. Several refusals did not name the command that fixes them. Fixed: AzureError includes az stderr for every call except credential reset and gives advice for each kind of call. RefusalsShouldExplainHowToRecoverWithoutExposingResetOutput covers it. Unchanged since round 3.

### M8 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:54

Opportunity. The setup link appeared under every Directory sync notice. Fixed: a typed PermissionMissing flag, set only for a Forbidden response from Graph, controls the link. The render test covers both cases. Unchanged since round 3.

### M9 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:92

Opportunity. The Setup checklist listed both 'Only home accounts can sign in' and 'A Microsoft 365 account from any organization can sign in'. Fixed: NeedsConfirmation drives the first row and hides the second. Unchanged since round 3.

### M10 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:93

Violation. NeedsConfirmation did not check that Microsoft 365 sign-in is offered, so the confirm-work-accounts row made a false statement when it was off. Fixed: it requires Policy(siteSettings, authenticationWiring).Offered, which corrects Setup, MicrosoftSetupPage and SettingsPage. DisabledSignInShouldHideWorkAccountConfirmation covers it. Unchanged since round 3.

### M11 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:499

Violation. The Authentication page computed its own confirmation condition without checking the offer, so it said 'Only home accounts can sign in' while Microsoft 365 sign-in was off. Fixed: the condition now starts with Rules.Offered, evaluated from the draft, so the block hides when the offer is cleared and returns when it is ticked again. Render_Only_Applicable_Controls_And_Keep_Each_Anchor_Once now gives the page a registration and a home tenant and asserts the sentence appears exactly when the app is wired, sign-in is enabled, a home tenant exists and acceptance is Any. That includes the disabled case this finding described. Registration_Warning_Should_Follow_The_Organization_List still covers the enabled case with a listed organization.

## Reviewer notes

Reviewed the delta from 07b2c649c to d41d8e77a: one added condition on the Authentication page, one extended render test with a shortened Design region, one replaced screenshot, and the updated work.md. I also read the code it reaches: the page's Rules and Confirmed members, EvaluatePolicy, the save handler's treatment of ConfirmWorkAccountClient, and the test's Settings helper.

Correctness: Rules is evaluated from the draft command, so the block follows the checkbox before saving. The new condition only narrows when the block shows. A confirmation the administrator had already ticked stays in the draft when the block hides, as the other hidden settings do. A search of source, tests, tools and skills found the sentence in four product places. The checklist, Microsoft 365 page and Settings page follow the checklist row fixed in M10, and the Authentication page is fixed here, so no ungated copy remains.

Tests: the new case was folded into the existing controls matrix instead of standing beside the warning test. That covers more than the finding asked for, because the matrix runs every combination of wired, enabled, home, listed and acceptance. The matrix now builds its response directly instead of through the Settings helper, and every earlier assertion is still there. No check was weakened.

Product pages: I judged the five listed screenshots as pages. Authentication shows its title, the Microsoft 365 section with the offer cleared and no confirmation warning, then Passkeys and an unsaved-changes footer. Directory sync shows the setup link directly under the permission error. Microsoft 365 sign-in has a title that fits its two cards, a natural-width copy button and a readable code block. Setup shows the confirmation row without a contradicting any-organization row. Settings places the warning beside the link action. Titles, placement and copy fit the content on each.

Record: the Round 3 validation section covers build, the targeted test file, a browser check of the off and on transitions, and the audit for this delta. The restatement matches the task, including the M11 goal. No targeted command was run. No new findings.
