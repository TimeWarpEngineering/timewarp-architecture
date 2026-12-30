# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 07b2c649c4ccad7a969bce4455eb94dc5d9868b5..d41d8e77a78b8b74081c3ef75eb2f58bda304978
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 8 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/get-site-settings/get-site-settings-handler-application.cs:92

Violation. A local app on localhost got a wrong status and unusable instructions. Fixed in round 1's fix pass: Development accepts a loopback HTTPS origin, an unset origin reads 'Localhost (automatic)', and the commands omit --public-origin when none is configured. DevelopmentUsesAutomaticCallbacksOrTheConfiguredAddress covers it. Unchanged since round 3.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/entra/deployed-entra.cs:178

Violation. The directory-role lookup called Graph with an OData cast but without the required header and count. Fixed: the request sends $count=true and ConsistencyLevel=eventual, and AuthorizedDirectoryRoleShouldAllowPlanning asserts both. Unchanged since round 3.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/entra/deployed-entra.cs:222

Violation. Deployed status could inspect a different subscription from the one dev deploy used. Fixed: CheckSiteAsync uses the deploy resolver and passes --subscription, and the fixture asserts it. Unchanged since round 3.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/get-site-settings/microsoft-setup-instructions-application.cs:29

Violation. The copied deployed command always carried --audience, so a repair or move could narrow the registration. Fixed: the command never carries --audience, and only a first deployed setup tells the agent to ask. Tests cover repair, address change and first setup. Unchanged since round 3.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/entra-setup-command.cs:63

Violation. Options that do not apply to the chosen mode were dropped without a word, and a deployed secret could not be renewed. Fixed: --new-secret appends a new credential for a deployed site, and ModeError refuses options that do not apply. Tests cover renewal and each refusal. Unchanged since round 3.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/entra/deployed-entra.cs:209

Violation. Setup could delete a live, committed credential after switching sites. Fixed: the pending credential is tracked by client id and unique name, apart from the committed one, and only that pending name on that registration is deleted. RenewalAndSwitchingSitesShouldKeepAllCommittedKeys covers it. Unchanged since round 3.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/entra/deployed-entra.cs:36

Opportunity. Several refusals did not name the command that fixes them. Fixed: AzureError includes az stderr for every call except credential reset and gives advice for each kind of call. RefusalsShouldExplainHowToRecoverWithoutExposingResetOutput covers it. Unchanged since round 3.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:54

Opportunity. The setup link appeared under every Directory sync notice. Fixed: a typed PermissionMissing flag, set only for a Forbidden response from Graph, controls the link. The render test covers both cases. Unchanged since round 3.

### M9 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:92

Opportunity. The Setup checklist listed both 'Only home accounts can sign in' and 'A Microsoft 365 account from any organization can sign in'. Fixed: NeedsConfirmation drives the first row and hides the second. Unchanged since round 3.

### M10 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:93

Violation. NeedsConfirmation did not check that Microsoft 365 sign-in is offered, so the confirm-work-accounts row made a false statement when it was off. Fixed: it requires Policy(siteSettings, authenticationWiring).Offered, which corrects Setup, MicrosoftSetupPage and SettingsPage. DisabledSignInShouldHideWorkAccountConfirmation covers it. Unchanged since round 3.

### M11 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:499

Violation. The Authentication page computed its own confirmation condition without checking the offer, so it said 'Only home accounts can sign in' while Microsoft 365 sign-in was off. Fixed: the condition now starts with Rules.Offered, evaluated from the draft, so the block hides when the offer is cleared and returns when it is ticked again. Render_Only_Applicable_Controls_And_Keep_Each_Anchor_Once now gives the page a registration and a home tenant and asserts the sentence appears exactly when the app is wired, sign-in is enabled, a home tenant exists and acceptance is Any. That includes the disabled case this finding described. Registration_Warning_Should_Follow_The_Organization_List still covers the enabled case with a listed organization.

## Evidence

- admin-directory-sync.png
- admin-authentication.png
- admin-microsoft-365.png
- admin-setup.png
- settings.png

## Reviewer summary

Round 4 review of task 723 at d41d8e77a (effort 2, one axis: general). I read the fix since round 3, the code it reaches, the updated Results and the five listed screenshots.

M11 is fixed. The Authentication page now shows the work-account confirmation only while Microsoft 365 sign-in is offered, so it no longer says 'Only home accounts can sign in' when sign-in is off. The existing controls test now checks that sentence in every combination of settings it covers, with sign-in both on and off. I searched the source for other copies of the sentence: all four places that show it now depend on sign-in being offered. M1 to M10 stay fixed, because nothing they depend on changed.

There are no new findings and none are open, so the disposition is clean: 8 bugs and 3 suggestions, all fixed. I added that disposition to Results in work.md and left the file unstaged for the host. No product files were changed.

The implementer's restatement matches the task, so there is no misread to record. I ran no build, test or audit. The recorded build, targeted test, browser check and audit cover this change. One limit carries over from the implementer's record: the setup command was only exercised against fixtures, never against a live Microsoft tenant.
