# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: ce629a3802ddbdbb63649e677763626d11ae5c22..870abfb296f948a149e7ec507fd8f700506800dc
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 6 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/features/settings/get-site-settings/get-site-settings-handler-application.cs:92

Violation. A local app on localhost gets a wrong status and unusable instructions. Trigger (produced): the PublicOrigin helper returns null for every loopback address, and the default app has an empty PublicOrigin. wwwroot/auth.md documents both local setups as valid: direct Web.Server leaves PublicOrigin unset, and the Aspire ingress uses https://localhost:63610. The EntraAuthenticationOptions Design region also says unset is valid for direct localhost. Impact: a working local app shows 'Missing public sign-in address' and 'Not configured'. The copied text asks for a public HTTPS origin that does not exist, although `dev entra setup` works without --public-origin and always adds both localhost callbacks. Fix: in Development, accept a loopback HTTPS PublicOrigin, do not report an unset origin as missing, and omit --public-origin from both commands when none is configured. Keep the 'ask me' text for deployed hosts, and mention the option for a local app behind its own HTTPS name. Recurrence: handler tests with a Development IHostEnvironment for unset, https://localhost:63610 and a named HTTPS origin. Today only MicrosoftSetupInstructions.Create is tested for local.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: tools/dev-cli/services/entra/deployed-entra.cs:131

Violation. The fallback that lets a directory-role holder create the registration calls Graph in an undocumented form. Trigger (produced): a tenant with allowedToCreateApps=false and an account that holds Application Developer or Application Administrator. The code requests /me/transitiveMemberOf/microsoft.graph.directoryRole with no ConsistencyLevel header and no $count. Microsoft's page for this endpoint says 'This header and $count are required when using the $search, $filter, $orderby, or OData cast query parameters'. Impact: the call can fail, and the runner then prints 'Azure CLI failed during rest. Run az login', so an authorized administrator is refused with the wrong fix. The docs do not state the exact error, and I did not call a live tenant. The fixture answers every rest call with the same JSON, so it cannot show this. Fix: send ConsistencyLevel=eventual with $count=true, or read /me/transitiveMemberOf without the cast and filter on @odata.type. Recurrence: a fixture that rejects the cast without the header, plus a test where a role holder is allowed when allowedToCreateApps is false.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: tools/dev-cli/services/entra/deployed-entra.cs:195

Violation. `dev entra status --target` can inspect a different subscription from the one `dev deploy` used. Trigger (produced): Azure__SubscriptionId or the AppHost user secret Azure:SubscriptionId names a subscription that is not the az default. `dev deploy` resolves the subscription in that order (AspireDeployPreflight, and tw-deploy SKILL.md line 152), and the other containerapp calls pass --subscription. This revision list passes only --resource-group. Impact: the last step of the copied instructions fails, or reports drift for a healthy site, and the message only says to run az login. Fix: resolve the subscription with the same rule and pass --subscription. Recurrence: share the existing scope resolution instead of building the arguments here, and assert --subscription in the status test.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/features/settings/get-site-settings/microsoft-setup-instructions-application.cs:26

Violation. The copied deployed command always carries --audience, taken from the site's current acceptance list, also for Repair and Change of address. Trigger (produced): a registration that is AzureADMultipleOrgs, as `dev entra setup` creates and auth.md recommends, on a site whose Restricted list holds only the home organization. An address change then proposes narrowing the registration to AzureADMyOrg. ConfirmedWorkAccountClient stays set, so adding a partner later switches sign-in to the organizations address against a single-tenant registration, which auth.md says can reject even home users. For a first setup the text also picks the audience itself, while the task says the operator chooses. Fix: omit --audience when Microsoft 365 is already wired, because the CLI keeps the current audience when the option is absent. On first setup, tell the agent to ask whether to accept home only or any organization. Recurrence: assert that repair and address-change text has no --audience, and that first-setup text asks.

### M5 — Severity: bug — Status: open

- Axis: general
- Location: tools/dev-cli/endpoints/entra-setup-command.cs:62

Violation. Options that do not apply to the chosen mode are dropped without a word. With --target, --new-secret and --redirect-uri are ignored. Without --target, --audience and --yes are ignored. Trigger (produced): an operator follows the reference's 'Use the printed expiry to plan renewal' and runs setup with --target and --new-secret. The command keeps the old credential and exits 0. Impact: a deployed secret cannot be renewed before it expires, because DeployedEntra mints only when the key is missing or expired, so sign-in must break first. Fix: support --new-secret in deployed mode by appending a new named credential, storing it, and listing the old one for a person to retire after the deploy. Refuse the other inapplicable options with a message. Update the Purpose region and add a --target route example. Recurrence: tests for renewal before expiry and for each refused combination.

### M6 — Severity: bug — Status: open

- Axis: general
- Location: tools/dev-cli/services/entra/deployed-entra.cs:165

Violation. Setup can delete a live, committed credential. The Design region says to 'reconcile only our own uncommitted key', but the loop deletes every key whose name matches EntraSetup:Credential. That name is stored once per AppHost and is not tied to a registration or target. Trigger: the documented path 'Use a unique --name for a second site'. Set up site A, then site B with --name, then run A again. B reuses A's credential name. On the return to A the stored client is B, so sameClient is false, mint is true, and A's key in use is deleted. Impact: sign-in on A fails until the next deploy. The reference also does not say that a second site overwrites the four AppHost parameters of the first. Fix: store the client id with the pending credential, delete only keys from an unfinished attempt on that same registration, and use a new credential name when the registration changes. State in the reference that one AppHost store holds one site. Recurrence: an A, B, A test that asserts no delete of A's committed key.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: tools/dev-cli/services/deployed-entra-runner.cs:27

Opportunity. Several refusals do not name the command that fixes them, which the task requires. (1) Every az failure prints 'Run az login with an authorized account' and drops stderr. A deleted stored registration makes `az ad app show` exit non-zero, so the intended 'Stored registration missing' message at deployed-entra.cs:65 is reached only if az succeeds with empty output. A denied update or a wrong resource group gets the same text. (2) `dev entra status --target` before any setup says 'Supply --public-origin', an option status does not have (deployed-entra.cs:48). Fix: include az stderr for every call except credential reset, map a missing app to the --name message, and have status say that nothing is stored and print the setup command. Recurrence: refusal tests for a failing `ad app show` and for status on an empty store.

### M8 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/admin/directory-sync/pages/DirectorySyncPage.razor:50

Opportunity. The setup link appears under every notice, not only the missing-permission error the task names. Trigger (produced): DirectorySync also returns notices such as 'Applied the reviewed selection.', 'This preview expired. Read people again.' and 'Microsoft did not return the complete directory.' Impact: after a successful apply the page tells the administrator to set up Microsoft 365 sign-in and directory sync permissions, which reads as a failure. Fix: carry a typed flag such as PermissionMissing on the view and DirectoryData, set it for the Forbidden case, and show the link only then. Do not match on the notice text. Recurrence: extend the render test to assert the link is present for the permission error and absent for the applied notice.

### M9 — Severity: suggestion — Status: open

- Axis: general
- Location: source/container-apps/web/features/settings/authentication-setup-checklist-application.cs:95

Opportunity. The Setup checklist contradicts itself, as evidence/admin-setup.png shows. While the confirmation is off and acceptance is Any, it lists both 'Only home accounts can sign in until you verify...' and 'A Microsoft 365 account from any organization can sign in.' Only the first is true, because UseOrganizations needs the confirmation. Impact: an administrator cannot tell who can sign in and may mark the false row as intended. Fix: put the unconfirmed test in one predicate and use it for the new row and to hide any-microsoft-365-tenant until the registration is confirmed. Recurrence: a checklist test that asserts the two rows never show together.

## Evidence

- admin-directory-sync.png
- admin-authentication.png
- admin-microsoft-365.png
- admin-setup.png
- settings.png
- admin-microsoft-365-mobile.png
- admin-microsoft-365-missing.png

## Reviewer summary

Round 1 review of task 723 at 870abfb29 (effort 3, one axis: general). I read the diff against origin/master, the code it reaches, the recorded Results, and seven screenshots.

The main shape is right. The deployed command plans by default and passes the secret only on stdin. The browser guide is removed cleanly. The page shows two cards, a natural-width copy button and one wrapped code block. The implementer's restatement matches the task, so there is no misread to record. The Results cover build, tests, template smoke, skill lint, version check and audit.

Nine findings are open: six bugs and three suggestions.
- M1: a local app on localhost gets instructions and a status that are wrong for it.
- M2: the directory-role lookup is not in the form Microsoft Graph documents, so an authorized administrator may be refused.
- M3: deployed status checks the Azure CLI's default subscription, not the one `dev deploy` uses.
- M4: a repair or address change can narrow the registration's audience.
- M5: `--new-secret` is silently ignored with `--target`, so a deployed secret cannot be renewed before it expires.
- M6: setting up a second site with `--name` and then returning to the first deletes the first site's live credential.
- M7, M8 and M9 cover misleading refusal messages, a setup link shown under unrelated Directory sync notices, and contradictory Setup rows.

I ran no build, test, audit or live tenant call. M2 rests on Microsoft's documentation, which does not state the exact error, so it was not reproduced. No product or kitchen files were changed.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6, M7, M8, M9
