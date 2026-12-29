# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a00fc84d4619487cb8188b6eabd0e5ba4b90e72c..8f25bfdfd64ff644b2b7d8e862e71018e97071b1
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/aspire/projects/aspire-app-host/aca-domains.cs:9

Violation in round 1: the documented Azure Container Apps move dropped the old custom domain's HTTPS binding. Fixed: the CLI and the AppHost share one host list, and each custom host gets a DNS check, a managed certificate and a binding. Fix pass 3 keeps this; the publish test still asserts two custom domains and two managed certificates for app.example.com to login.new-name.com.

### M2 — Severity: bug — Status: fixed

- Location: source/container-apps/aspire/projects/aspire-app-host/passkey-domain.cs:22

Violation in round 1: Azure's shared regional domains were accepted as an RP ID. Fixed: literal and one-label wildcard rules for azurecontainerapps.io and cloudapp.azure.com sit beside the embedded suffix list. An app's full Azure host is still accepted, which the M7 move needs.

### M3 — Severity: bug — Status: fixed

- Location: source/container-apps/web/projects/web-spa/features/identity/passkey-ceremony-failure-reporting.cs:79

Violation in round 1: cancelling the prompt on a moved site showed the original-address message. Fixed: only SecurityError selects the fallback, NotAllowedError keeps its usual messages, and account creation has its own wording. Not touched by fix pass 3.

### M4 — Severity: bug — Status: fixed

- Location: tests/container-apps/aspire/aspire-tests/aca-domain-publish-tests.cs:24

Violation in round 1: no published-output coverage for the new parameters. Fixed: one test publishes to compose, kubernetes, aca and aca-neon with all three parameters. Fix pass 3 adds an ACA case whose RP ID is the default Azure address.

### M5 — Severity: suggestion — Status: fixed

- Location: skills/tw-deploy/references/release-deploy.md:46

Opportunity in round 1: documentation drift. Fixed: PASSKEY_RP_ID and PASSKEY_ORIGINS are in the release table and the workflow comment, the guide says to keep all three set on every release, and a test requires every vars.* name in the deploy step to appear in the guide.

### M6 — Severity: nit — Status: fixed

- Location: source/container-apps/web/features/identity/web-authn-options-application.cs:26

Opportunity in round 1: accepted security decisions were dropped from the Design region. Fixed: the region again records why the RP ID is not derived from an arbitrary Host, why localhost stays allowed in production, and why revealing allowed names is acceptable.

### M7 — Severity: bug — Status: fixed

- Location: source/container-apps/aspire/projects/aspire-app-host/aca-host.cs:25

Violation in round 2: an app whose passkeys were made on its default Azure address could not move to a custom domain, because the deploy demanded DNS records in Microsoft's zone. Fixed: CustomHosts leaves out names ending in .azurecontainerapps.io, so the DNS check, certificate request and Bicep binding cover only the new host. The Azure name stays in the RP ID and origins, and startup validation and selection accept it. AcaDomains now keys the primary parameter on the host rather than on position, so a filtered list cannot bind the wrong name. A CustomHosts test and an ACA publish case assert a single binding and certificate. The guide documents the move and corrects the sentence about the Azure FQDN.

### M8 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/endpoints/deprovision-command.cs:102

Opportunity in round 2: the deprovision reminder named only the new host. Fixed: preflight resolves the same host list for deploy and deprovision, from the environment or AppHost secrets, and both the success and manual cleanup output print one reminder per custom host. The separate CustomHost field is gone, and smoke uses the first entry, which is the public host. The reminder test covers two hosts on both ACA targets. The guide tells the operator to supply the same host and origins to deprovision.

### M9 — Severity: nit — Status: fixed

- Location: source/container-apps/aspire/projects/aspire-app-host/aca-host.cs:26

Opportunity in round 2: a bad passkey-origins host produced an error that blamed passkey-rp-host. Fixed: the message names passkey-origins and the rejected host and says ACA deploys support only DNS subdomains. A test asserts this for a root-domain origin. The guide says root domains and sign-in origins served by a separate front end are outside the ACA deployment path.

### M10 — Severity: nit — Status: wontfix

- Location: tools/dev-cli/services/deploy/aspire-deploy-environment.cs:14

Opportunity: stale Design comment. This region and the one at tools/dev-cli/services/aspire-deploy-preflight.cs:30 say every deploy target copies 'the passkey host and four Entra parameters' from user secrets. Trigger (produced): the PublishParameters list in the same file now also holds the passkey RP ID and origins. Impact: a reader could think those two settings are not copied; behavior is correct. Fix: say 'the three passkey parameters and four Entra parameters' in both regions, or point to PublishParameters without a count. Recurrence: naming the list instead of counting it prevents a repeat. Wontfix rationale: comment only, with correct code and a correct operator guide, so it should not hold the walk. Correct it the next time either file changes. Recorded in review/disposition.md.

## Reviewer notes

Reviewed the fix delta a00fc84d4..8f25bfdfd and the code it reaches: the shared Azure host list, both AppHost edges, deploy and deprovision preflight, DNS and certificate preparation, smoke, the cleanup text, startup validation and RP ID selection, the guide, the tests and the updated work.md record.

M7 is resolved on the whole path. With the Azure address as RP ID and first origin, the DNS check, certificate request and Bicep binding see only the new host. At runtime the legacy entry for the Azure host equals the site's RP ID, which the validator permits, and selection uses the configured site first. If passkey-rp-host is itself an Azure name, the custom list is empty and smoke falls back to the Azure FQDN.

M8 and M9 are resolved as described. The preflight rewrite keeps the order of environment value, then user secret, and treats a blank environment value as unset, as publish does. On deprovision, an invalid origin now stops the command early with a message naming the setting. An invalid host already did that.

The tests were strengthened, not weakened: the publish test keeps its earlier assertions and adds a case. The recorded gates cover the fix pass. The restatement matches the task.

One new nit, M10, concerns two stale Design comments and is accepted as wontfix.

login.png shows the sign-in page with the warning above the card. The title fits the content, the old address is readable, and the sign-in actions stay visible below it. Fix pass 3 did not change this page.
