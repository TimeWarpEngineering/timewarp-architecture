# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 81385080fce8242829fa95f1abaa439bea6dc440..07b2c649c4ccad7a969bce4455eb94dc5d9868b5
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/settings/get-site-settings/get-site-settings-handler-application.cs:92

Violation. A local app on localhost got a wrong status and unusable instructions. Fixed in round 1's fix pass: Development accepts a loopback HTTPS origin, an unset origin reads 'Localhost (automatic)', and the commands omit --public-origin when none is configured. DevelopmentUsesAutomaticCallbacksOrTheConfiguredAddress covers it. Unchanged since round 2.

### M2 — Severity: bug — Status: fixed

- Location: tools/dev-cli/services/entra/deployed-entra.cs:178

Violation. The directory-role lookup called Graph with an OData cast but without the required header and count. Fixed: the request sends $count=true and ConsistencyLevel=eventual, and AuthorizedDirectoryRoleShouldAllowPlanning asserts both. Unchanged since round 2.

### M3 — Severity: bug — Status: fixed

- Location: tools/dev-cli/services/entra/deployed-entra.cs:222

Violation. Deployed status could inspect a different subscription from the one dev deploy used. Fixed: CheckSiteAsync uses the deploy resolver and passes --subscription, and the fixture asserts it. Unchanged since round 2.

### M4 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/settings/get-site-settings/microsoft-setup-instructions-application.cs:29

Violation. The copied deployed command always carried --audience, so a repair or move could narrow the registration. Fixed: the command never carries --audience, and only a first deployed setup tells the agent to ask. Tests cover repair, address change and first setup. Unchanged since round 2.

### M5 — Severity: bug — Status: fixed

- Location: tools/dev-cli/endpoints/entra-setup-command.cs:63

Violation. Options that do not apply to the chosen mode were dropped without a word, and a deployed secret could not be renewed. Fixed: --new-secret appends a new credential for a deployed site, and ModeError refuses options that do not apply. Tests cover renewal and each refusal. Unchanged since round 2.

### M6 — Severity: bug — Status: fixed

- Location: tools/dev-cli/services/entra/deployed-entra.cs:209

Violation. Setup could delete a live, committed credential after switching sites. Fixed: the pending credential is tracked by client id and unique name, apart from the committed one, and only that pending name on that registration is deleted. RenewalAndSwitchingSitesShouldKeepAllCommittedKeys covers it. Unchanged since round 2.

### M7 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/services/entra/deployed-entra.cs:36

Opportunity. Several refusals did not name the command that fixes them. Fixed: AzureError includes az stderr for every call except credential reset and gives advice for each kind of call. RefusalsShouldExplainHowToRecoverWithoutExposingResetOutput covers it. Unchanged since round 2.

### M8 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:54

Opportunity. The setup link appeared under every Directory sync notice. Fixed: a typed PermissionMissing flag, set only for a Forbidden response from Graph, controls the link. The render test covers both cases. Unchanged since round 2.

### M9 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:92

Opportunity. The Setup checklist listed both 'Only home accounts can sign in' and 'A Microsoft 365 account from any organization can sign in'. Fixed: NeedsConfirmation drives the first row and hides the second. The M10 change keeps them mutually exclusive, since AnyOrganization also requires the offer.

### M10 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:93

Violation. NeedsConfirmation did not check that Microsoft 365 sign-in is offered, so the confirm-work-accounts row made a false statement when it was off. Fixed: it now requires Policy(siteSettings, authenticationWiring).Offered, which is wired and enabled. Setup, MicrosoftSetupPage and SettingsPage all read this row, so all three are corrected. DisabledSignInShouldHideWorkAccountConfirmation asserts that the configured-but-not-offered row is present and that both the confirmation row and the any-organization row are absent. The enabled case is still asserted by UnconfirmedRegistrationShouldNeverAdvertiseAnyOrganization.

### M11 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:499

Violation. The Authentication page still makes the false statement M10 removed from the other three pages. The work-account confirmation block computes its own condition (GuidAuthority, WantsWorkAccounts, Confirmed, RegistrationConfirmed) and never checks Rules.Offered. Its only outer gate is Rules.CanOffer, which means wired. The file's Purpose says it shows only applicable settings, and the neighbouring account-creation, organization-mode and list controls all require the offer. Trigger (produced): the same state as M10. The app is wired with a GUID tenant, acceptance is Any or lists another organization, the registration is unconfirmed, and an administrator clears 'Offer Microsoft 365 sign-in'. Impact: under the cleared checkbox the page says 'Before accepting another organization, open this Microsoft registration' and 'Only home accounts can sign in until you confirm and save.' The organization controls are hidden, nobody can sign in with Microsoft, and confirming does not change that. The condition predates this task (b9b2785f5, already on master); this branch only added the id. The round 2 text of M10 missed this fourth copy when it said one change covered every page. Fix: add Rules.Offered to the condition at line 499. The draft command keeps a hidden confirmation, as it does for the other hidden settings, and the block returns when the offer is ticked again. Recurrence: a case beside Registration_Warning_Should_Follow_The_Organization_List in authentication-page-draft-tests.cs with entraSignInEnabled false and acceptance Any, asserting that the 'Only home accounts can sign in' text is absent.

## Reviewer notes

Reviewed the delta from 81385080f to 07b2c649c: one changed condition in the setup checklist, one new test, and the updated work.md. I also read the code it reaches: AuthenticationPolicy.Evaluate, the checklist's Policy helper, both pages that read the confirm-work-accounts row, the Authentication page's own confirmation block, and its render tests.

Correctness: Offered is wired and enabled, so the new condition is strictly narrower than the old one and keeps every wired check. The two rows that share the rule remain mutually exclusive. The new test asserts the state M10 described, and the existing test still covers the enabled case, so no check was weakened. M10 is fixed.

Following the same sentence through the product found one more copy. The Authentication page has its own condition, which does not check the offer, so it still makes the false statement when sign-in is off (M11). That code was on master before this task.

Product pages: I judged the five listed screenshots as pages. Directory sync shows the setup link directly under the permission error. Microsoft 365 sign-in has a title that fits its two cards, a natural-width copy button and a readable code block. Setup shows the confirmation row without the contradicting any-organization row. Settings places the warning beside the link action. The Authentication image is scrolled past its title and shows the confirmation checkbox with its explanation while sign-in is offered, where the text is true. No screenshot shows sign-in turned off. The M10 fix does not change any state shown, so the images are still current.

Record: the Round 2 validation section covers build, the targeted test file and the audit for this delta. The restatement matches the task, including the M10 goal. No targeted command was run; M11 comes from reading the markup and its enclosing gate.
