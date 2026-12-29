# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8f3037faf75c5b3aceb12ff934053a2408e194f7..21408787b88f40bf512f44719f19ec94dbe2029a
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/aspire/projects/aspire-app-host/ingress-resource.cs:328

Violation. Moving an Azure Container Apps site with the documented command takes the old address offline. Trigger (produced): the guide's own example, `dev deploy --target aca-neon` with passkey-rp-host=login.new-name.com, passkey-rp-id=app.example.com and both origins. The generated Bicep configures one custom domain, the new passkey-rp-host, and passkey-hosts.md:39 itself says the parameter must stay on every deploy to retain a binding. The old host's binding is therefore not in the new template. The workaround in the guide (passkey-hosts.md:86, 'an existing front end routing to the same service') does not repair this. The published YARP image has no trusted-proxy middleware and overwrites X-Forwarded-Host with the Host it receives, which must be a name ACA knows. If the front end sends the new host, /.well-known/webauthn returns 404 because the request host is not the RP ID. If it sends the Azure FQDN, selection picks the FQDN's own legacy RP ID and sign-in at the old address fails. Impact: browsers cannot fetch the related-origins file, so existing passkeys fail at the new domain, and the fallback message points to an address that no longer works. That is the account loss this task exists to prevent, and it breaks the requirement that the old address keeps serving sign-in. Fix: on ACA, bind every HTTPS origin host in passkey-origins that belongs to the app, with a DNS check, hostname registration and managed certificate for each, not only passkey-rp-host. If a host must be served elsewhere, make the guide say the front end has to publish the JSON file itself and state which Host it must send. Recurrence: an aca-domain publish test asserting that both the old and new hosts appear in customDomains.

### M2 — Severity: bug — Status: open

- Location: source/container-apps/aspire/projects/aspire-app-host/passkey-domain.cs:41

Violation. The task requires refusing a cloud provider's shared domain as RP ID, but only the bare `azurecontainerapps.io` is special-cased. Azure app hosts have the form <app>.<env>.<region>.azurecontainerapps.io, and the embedded suffix list has no azurecontainerapps.io entry and no cloudapp.azure.com entry. Trigger: passkey-rp-host=ingress.happy.eastus.azurecontainerapps.io (the host shape used in the repo's own dev-cli tests) with passkey-rp-id=eastus.azurecontainerapps.io, or an AKS name with RP ID eastus.cloudapp.azure.com. By reading the code, IsValid returns true and Problem returns null, so both the deploy preflight and startup accept it. Impact: the permanent RP ID is a domain shared by every Azure customer in that region. The operator does not control that host, cannot serve the related-origins file there, and other tenants' sites may ask browsers for these passkeys. The choice cannot be undone without orphaning passkeys. Fix: refuse azurecontainerapps.io and any single label directly under it, and the same for cloudapp.azure.com, for example by adding supplemental suffix rules `azurecontainerapps.io`, `*.azurecontainerapps.io`, `cloudapp.azure.com` and `*.cloudapp.azure.com` beside the list. Keep <env>.<region> and full app hosts valid. Recurrence: add the regional names to Refuse_Suffixes_Ambiguous_Hosts_And_Uncovered_Moves and the deploy-pipeline test, plus a case showing the default ingress FQDN is still accepted.

### M3 — Severity: bug — Status: open

- Location: source/container-apps/web/projects/web-spa/features/identity/passkey-ceremony-failure-reporting.cs:77

Violation. The fallback message replaces the normal dismissal message on every moved site. The new arm matches NotAllowedError for all ceremony kinds whenever FallbackOrigin is set, and FallbackOrigin is set for every request on a host outside the RP ID's domain, whatever the browser supports. This file's Design region says NotAllowedError means a person dismissed the prompt, which is a normal action. Trigger (produced): on new-name.com in Chrome, which supports related origins, a person clicks Create account and cancels, or clicks Sign in and cancels. They see 'Try the original sign-in address ... sign in at https://old-name.com with the same passkey'. A new user has no such passkey, and the correct 'Passkey was not saved' and 'No passkey on this device' messages can no longer appear there. Impact: wrong instructions for ordinary cancels, and new users are sent to the retired address. Fix: use the fallback notification for SecurityError, the error a browser raises when it refuses the RP ID for this origin (keep NotSupportedError only if a browser is known to raise it for this). Leave NotAllowedError with its existing messages, and at most append the old address for sign-in ceremonies. Give create ceremonies wording that does not assume an existing passkey. Update the Design region with the rule. Recurrence: passkey-ceremony-failure-tests.cs has no case with FallbackOrigin set; add SecurityError and NotAllowedError cases for sign-in and create.

### M4 — Severity: bug — Status: open

- Location: tests/container-apps/aspire/aspire-tests/aca-domain-publish-tests.cs:46

Violation: missing required coverage. The checklist ticks the AppHost parameter for Azure Container Apps, compose and Kubernetes, but no test publishes with passkey-rp-id or passkey-origins. A search of tests/ finds no reference to WebAuthnOptions__Sites__ or to either parameter name; the only coverage is the pure PasskeyHostProblem validator. The change also rewired existing publish behaviour: AddPasskeyHost, the AllowedRpIds index choice, and a new compose/Kubernetes path when the yarp flag is off. The recorded Results list six test files, none from aspire-tests, and no `dev template-smoke`, which AGENTS.md requires when template output changes. deploy-operate-app-host-agreement-given-tests.cs:23 checks that PasskeyRpHostParameterName matches the dev CLI constant, but the two new duplicated names are not checked. Impact: a renamed parameter or a dropped Sites variable would silently deploy with the legacy per-host RP ID, and passkeys made then would sit under the wrong permanent ID. Fix: add publish cases for aca, compose and kubernetes that set all three parameters and assert Sites__0__Host, RpId and Origins are emitted and the custom host is not in AllowedRpIds. Add both new names to the agreement test. Run those tests and the template smoke, and record the results in work.md. Recurrence: those tests.

### M5 — Severity: suggestion — Status: open

- Location: skills/tw-deploy/references/release-deploy.md:45

Opportunity: documentation drift. The workflow now reads PASSKEY_RP_ID and PASSKEY_ORIGINS, but this table, the operator's list of release variables, names only PASSKEY_RP_HOST. An operator who sets the values locally and then releases through CI without these variables deploys with the legacy RP ID. The comment listing the variables at .github/app-workflows/workflow.yml:220 has the same gap. These places also still describe only the old model: passkey-hosts.md:8-18 (a custom domain always adds its own AllowedRpIds entry), the Purpose region of web-authn-relying-party-selection-application.cs (matched against AllowedRpIds), the Design region of passkey-host-contracts.cs (refuses a host outside AllowedRpIds), and the constants.cs Design region, which describes PasskeyRpHostParameterName but not the two new constants. Fix: add two table rows and update the workflow comment. State in the guide that both variables must stay set on every deploy, because dropping them changes the RP ID. Mention Sites in the listed regions. Recurrence: a dev-cli test that every vars.* name in the app workflow's deploy step appears in release-deploy.md.

### M6 — Severity: nit — Status: open

- Location: source/container-apps/web/features/identity/web-authn-options-application.cs:17

Opportunity. The rewrite of this Design region dropped recorded security decisions that are still true of the code. One is that localhost is permanently in AllowedRpIds even in production, and why that is accepted (loopback only, not remotely exploitable). Another is that the 200 versus 400 answer on the anonymous Start endpoints reveals which hosts are allowed, accepted because host names are public. A third is why the list is an allowlist rather than derived from the request host. The task asked to update statements about exact-host binding, not to remove these. Impact: the next reader or reviewer has no local record that these were considered and may reopen or change them. Fix: restore each as one or two sentences in the shorter region. Recurrence: none needed beyond the region itself.

## Reviewer notes

Reviewed the whole diff except the body of the vendored suffix list, which I checked by its header, its ending and targeted searches. I followed the change into the ingress wiring, the public-host accessor, the WebAuthn origin check, the dev CLI preflight and Azure domain provisioning, the browser failure reporting and its tests, the template packing rules and the CI job list.

Correct: selection by exact configured origin host, partitioning by RP ID, fail-closed handling of a flat AllowedOrigins list, validation that one host cannot select two RP IDs, the /.well-known/webauthn handler answering only on the RP ID host, and the unchanged legacy path with localhost. The library checks for challenge, RP ID hash and signature are untouched. Integration tests cover subdomain and domain moves to the same principal, and refusal of foreign, sibling, other-party and wrong-port origins for registration and sign-in.

Not correct or not proven: the Azure move does not keep the old address served (M1), regional Azure shared domains pass validation (M2), the fallback message appears on ordinary cancels (M3), and the published output of the new parameters is untested and unrecorded (M4). M5 is documentation drift and M6 is lost rationale.

The restatement in work.md repeats the task's requirements, so there is no misread.

Screenshot login.png: the sign-in page title, card and buttons match the content. The warning sits above the card, names the old HTTPS address and reads clearly for a browser that refuses the passkey. The page is acceptable for that case; M3 concerns when the message is shown.
