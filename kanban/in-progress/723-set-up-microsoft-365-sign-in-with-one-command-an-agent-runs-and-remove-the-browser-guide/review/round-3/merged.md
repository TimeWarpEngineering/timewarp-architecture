# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 81385080fce8242829fa95f1abaa439bea6dc440..07b2c649c4ccad7a969bce4455eb94dc5d9868b5
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 7 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/get-site-settings/get-site-settings-handler-application.cs:92

Violation. A local app on localhost got a wrong status and unusable instructions. Fixed in round 1's fix pass: Development accepts a loopback HTTPS origin, an unset origin reads 'Localhost (automatic)', and the commands omit --public-origin when none is configured. DevelopmentUsesAutomaticCallbacksOrTheConfiguredAddress covers it. Unchanged since round 2.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/entra/deployed-entra.cs:178

Violation. The directory-role lookup called Graph with an OData cast but without the required header and count. Fixed: the request sends $count=true and ConsistencyLevel=eventual, and AuthorizedDirectoryRoleShouldAllowPlanning asserts both. Unchanged since round 2.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/entra/deployed-entra.cs:222

Violation. Deployed status could inspect a different subscription from the one dev deploy used. Fixed: CheckSiteAsync uses the deploy resolver and passes --subscription, and the fixture asserts it. Unchanged since round 2.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/get-site-settings/microsoft-setup-instructions-application.cs:29

Violation. The copied deployed command always carried --audience, so a repair or move could narrow the registration. Fixed: the command never carries --audience, and only a first deployed setup tells the agent to ask. Tests cover repair, address change and first setup. Unchanged since round 2.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/entra-setup-command.cs:63

Violation. Options that do not apply to the chosen mode were dropped without a word, and a deployed secret could not be renewed. Fixed: --new-secret appends a new credential for a deployed site, and ModeError refuses options that do not apply. Tests cover renewal and each refusal. Unchanged since round 2.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/entra/deployed-entra.cs:209

Violation. Setup could delete a live, committed credential after switching sites. Fixed: the pending credential is tracked by client id and unique name, apart from the committed one, and only that pending name on that registration is deleted. RenewalAndSwitchingSitesShouldKeepAllCommittedKeys covers it. Unchanged since round 2.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/entra/deployed-entra.cs:36

Opportunity. Several refusals did not name the command that fixes them. Fixed: AzureError includes az stderr for every call except credential reset and gives advice for each kind of call. RefusalsShouldExplainHowToRecoverWithoutExposingResetOutput covers it. Unchanged since round 2.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:54

Opportunity. The setup link appeared under every Directory sync notice. Fixed: a typed PermissionMissing flag, set only for a Forbidden response from Graph, controls the link. The render test covers both cases. Unchanged since round 2.

### M9 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:92

Opportunity. The Setup checklist listed both 'Only home accounts can sign in' and 'A Microsoft 365 account from any organization can sign in'. Fixed: NeedsConfirmation drives the first row and hides the second. The M10 change keeps them mutually exclusive, since AnyOrganization also requires the offer.

### M10 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:93

Violation. NeedsConfirmation did not check that Microsoft 365 sign-in is offered, so the confirm-work-accounts row made a false statement when it was off. Fixed: it now requires Policy(siteSettings, authenticationWiring).Offered, which is wired and enabled. Setup, MicrosoftSetupPage and SettingsPage all read this row, so all three are corrected. DisabledSignInShouldHideWorkAccountConfirmation asserts that the configured-but-not-offered row is present and that both the confirmation row and the any-organization row are absent. The enabled case is still asserted by UnconfirmedRegistrationShouldNeverAdvertiseAnyOrganization.

### M11 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/site-settings/pages/AuthenticationPage.razor:499

Violation. The Authentication page still makes the false statement M10 removed from the other three pages. The work-account confirmation block computes its own condition (GuidAuthority, WantsWorkAccounts, Confirmed, RegistrationConfirmed) and never checks Rules.Offered. Its only outer gate is Rules.CanOffer, which means wired. The file's Purpose says it shows only applicable settings, and the neighbouring account-creation, organization-mode and list controls all require the offer. Trigger (produced): the same state as M10. The app is wired with a GUID tenant, acceptance is Any or lists another organization, the registration is unconfirmed, and an administrator clears 'Offer Microsoft 365 sign-in'. Impact: under the cleared checkbox the page says 'Before accepting another organization, open this Microsoft registration' and 'Only home accounts can sign in until you confirm and save.' The organization controls are hidden, nobody can sign in with Microsoft, and confirming does not change that. The condition predates this task (b9b2785f5, already on master); this branch only added the id. The round 2 text of M10 missed this fourth copy when it said one change covered every page. Fix: add Rules.Offered to the condition at line 499. The draft command keeps a hidden confirmation, as it does for the other hidden settings, and the block returns when the offer is ticked again. Recurrence: a case beside Registration_Warning_Should_Follow_The_Organization_List in authentication-page-draft-tests.cs with entraSignInEnabled false and acceptance Any, asserting that the 'Only home accounts can sign in' text is absent.

## Evidence

- admin-directory-sync.png
- admin-authentication.png
- admin-microsoft-365.png
- admin-setup.png
- settings.png

## Reviewer summary

Round 3 review of task 723 at 07b2c649c (effort 2, one axis: general). I read the fix since round 2, the code it reaches, the updated Results and the five listed screenshots.

M10 is fixed. The confirmation rule now requires Microsoft 365 sign-in to be offered. With sign-in off, Setup, Microsoft 365 sign-in and Settings no longer say 'Only home accounts can sign in'. A new test covers that state. M1 to M9 stay fixed, because nothing they depend on changed.

One finding is open, M11, a bug. The Authentication page has its own copy of the same warning, and that copy still ignores the switch. When an administrator turns Microsoft 365 sign-in off while other organizations are accepted and unconfirmed, the page says 'Only home accounts can sign in until you confirm and save' under the cleared checkbox. In fact nobody can sign in with Microsoft then, and confirming would not change that.

This text was on master before this task, so the branch did not introduce it. My round 2 finding missed it when it said one change covered every page. I kept it open because it is the same false statement in the same state as M10, on the page the other warnings link to. The fix is one added condition and one render test.

The implementer's restatement still matches the task, so there is no misread to record. The recorded build, targeted test and audit cover this delta. I ran no build, test, audit or live tenant call; M11 comes from reading the code. I changed no product or kitchen files, and the review disposition is not yet in Results because a finding is open.

## Reviewer detail

fix pass needed for open findings M11
