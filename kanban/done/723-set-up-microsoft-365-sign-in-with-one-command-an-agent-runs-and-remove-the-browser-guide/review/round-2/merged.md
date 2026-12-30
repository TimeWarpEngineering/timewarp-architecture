# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 870abfb296f948a149e7ec507fd8f700506800dc..81385080fce8242829fa95f1abaa439bea6dc440
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 6 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/get-site-settings/get-site-settings-handler-application.cs:92

Violation. A local app on localhost got a wrong status and unusable instructions. Fixed: Development accepts a loopback HTTPS origin, an unset origin reads 'Localhost (automatic)' and is not reported as missing, and the commands omit --public-origin when none is configured. The text still tells the agent to ask about the app's own HTTPS name. DevelopmentUsesAutomaticCallbacksOrTheConfiguredAddress covers unset, https://localhost:63610 and a named origin.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/entra/deployed-entra.cs:178

Violation. The directory-role lookup called Graph with an OData cast but without the required header and count. Fixed: the request now sends $count=true and ConsistencyLevel=eventual. AuthorizedDirectoryRoleShouldAllowPlanning asserts both and proves that a role holder is allowed when allowedToCreateApps is false.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/entra/deployed-entra.cs:222

Violation. Deployed status could inspect a different subscription from the one dev deploy used. Fixed: CheckSiteAsync calls AspireDeployAzure.ChooseAzureSubscription, the same resolver the deploy preflight uses, and passes --subscription. The fixture asserts the argument.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/get-site-settings/microsoft-setup-instructions-application.cs:29

Violation. The copied deployed command always carried --audience, so a repair or move could narrow the registration. Fixed: the command never carries --audience, and only a first deployed setup tells the agent to ask for home or any. Tests assert that repair and address-change text has no --audience and that first-setup text asks.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/entra-setup-command.cs:63

Violation. Options that do not apply to the chosen mode were dropped without a word, and a deployed secret could not be renewed. Fixed: --new-secret appends a new named credential for a deployed site and lists the old ones. ModeError refuses --redirect-uri with --target, and --audience or --yes without --target. The Purpose region, a route example and the reference are updated, and tests cover renewal and each refusal.

### M6 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/entra/deployed-entra.cs:209

Violation. Setup could delete a live, committed credential after switching sites. Fixed: the pending credential is stored with its client id and a unique name, separately from the committed one, and is cleared in the same write that commits the new secret. Only keys with that pending name on that same registration are deleted. RenewalAndSwitchingSitesShouldKeepAllCommittedKeys runs set up A, renew A, set up B, return to A, with no delete. The reference says one AppHost store holds one site.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/entra/deployed-entra.cs:36

Opportunity. Several refusals did not name the command that fixes them. Fixed: AzureError includes az stderr for every call except credential reset and gives advice for each kind of call, including --name for a missing registration. Status on an empty store prints the setup command. RefusalsShouldExplainHowToRecoverWithoutExposingResetOutput covers these.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:54

Opportunity. The setup link appeared under every Directory sync notice. Fixed: a typed PermissionMissing flag is set only for a Forbidden response from Graph and carried through the view and DirectoryData. The render test asserts the link for the permission error and its absence for the applied notice.

### M9 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:92

Opportunity. The Setup checklist listed both 'Only home accounts can sign in' and 'A Microsoft 365 account from any organization can sign in'. Fixed: NeedsConfirmation drives the first row and hides the second. A test asserts it, and evidence/admin-setup.png shows only the true row.

### M10 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:92

Violation. NeedsConfirmation does not check that Microsoft 365 sign-in is offered, so the confirm-work-accounts row makes a false statement when it is off. The Design region of this file gives the rule: rows that say a Microsoft 365 account can sign in also require the offer, because the sentence is false while sign-in is not offered. Trigger (produced): the app is wired with a GUID tenant, acceptance is Any or lists another organization, the registration is unconfirmed, and an administrator clears 'Offer Microsoft 365 sign-in' and saves. The acceptance mode and list are kept, so the predicate stays true. Impact: Setup shows 'Only home accounts can sign in until you verify...', which cannot be dismissed, next to 'Microsoft 365 sign-in is wired up, but nobody can use it.' Microsoft 365 sign-in shows 'Sign-in disabled in Authentication' above the same false sentence. Settings reads the same row, so it repeats the sentence. The sign-in policy refuses everyone in that state. Fix: require Policy(siteSettings, authenticationWiring).Offered in NeedsConfirmation in place of Microsoft365Wired, since Offered already includes wired. All three pages read this row, so one change covers them. Recurrence: a checklist test with entraSignInEnabled: false and acceptance Any that asserts microsoft-365-configured-not-offered is present and confirm-work-accounts is absent.

## Evidence

- admin-directory-sync.png
- admin-authentication.png
- admin-microsoft-365.png
- admin-setup.png
- settings.png
- admin-microsoft-365-missing.png
- admin-microsoft-365-mobile.png

## Reviewer summary

Round 2 review of task 723 at 81385080f (effort 2, one axis: general). I read the fix delta since round 1, the code it reaches, the updated Results, and seven screenshots.

All nine round 1 findings are fixed, and each fix has a test:
- M1: local apps on localhost get the right status and commands.
- M2: the directory-role lookup uses the form Microsoft Graph documents.
- M3: deployed status uses the same subscription rule as `dev deploy`.
- M4: repair and address changes no longer touch the audience, and first setup asks.
- M5: `--new-secret` works for a deployed site, and options that do not apply are refused.
- M6: only a credential from an unfinished attempt on the same registration is ever deleted.
- M7: Azure errors keep their detail, except for credential reset.
- M8: the setup link on Directory sync shows only for the missing-permission error.
- M9: the contradictory Setup rows no longer appear together.

One new finding is open, M10, a bug in the confirmation rule that the M9 fix now shares. The rule does not check whether Microsoft 365 sign-in is offered. When an administrator turns sign-in off while other organizations are accepted, Setup, Microsoft 365 sign-in and Settings say 'Only home accounts can sign in'. In fact nobody can sign in with Microsoft then. On Setup the row also cannot be dismissed. The fix is one added condition and one test.

The implementer's restatement still matches the task, so there is no misread to record. The recorded build, targeted tests, skill lint, template smoke and audit cover this delta. I ran no build, test, audit or live tenant call, and M10 comes from reading the code. I changed no product or kitchen files.

## Reviewer detail

fix pass needed for open findings M10
