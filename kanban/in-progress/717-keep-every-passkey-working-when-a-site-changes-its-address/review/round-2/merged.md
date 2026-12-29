# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 21408787b88f40bf512f44719f19ec94dbe2029a..a00fc84d4619487cb8188b6eabd0e5ba4b90e72c
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 4 | 0 |
| suggestion | 1 | 1 | 0 |
| nit | 1 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/aspire/projects/aspire-app-host/aca-domains.cs:9

Violation in round 1: the documented Azure Container Apps move dropped the old custom domain's HTTPS binding. Fixed: AcaHost.CustomHosts builds one distinct list from passkey-rp-host and passkey-origins. The CLI checks DNS and prepares a certificate for each name, and AcaDomains binds each on the ingress or on web-server. The new publish test asserts two custom domains and two managed certificates. The guide now states the front end's duties. The fix also catches the default Azure address, which is raised separately as M7.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/aspire/projects/aspire-app-host/passkey-domain.cs:22

Violation in round 1: Azure's shared regional domains were accepted as an RP ID. Fixed: literal and one-label wildcard rules for azurecontainerapps.io and cloudapp.azure.com are added beside the embedded list. Tests refuse the regional names and still accept the full ingress host and the environment domain.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/passkey-ceremony-failure-reporting.cs:79

Violation in round 1: cancelling the prompt on a moved site showed the original-address message. Fixed: only SecurityError selects the fallback, NotAllowedError keeps its usual messages, and account creation has its own wording that assumes no existing passkey. The Design region records the rule, and a test covers both errors for sign-in and creation.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/aspire/aspire-tests/aca-domain-publish-tests.cs:24

Violation in round 1: no published-output coverage for the new parameters. Fixed: one test publishes to compose, kubernetes, aca and aca-neon with all three parameters, and checks the Sites variables, the AllowedRpIds indexes and the Azure bindings. The agreement test covers both new parameter names. work.md records the aspire-tests run and a passing template-smoke.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-deploy/references/release-deploy.md:46

Opportunity in round 1: documentation drift. Fixed: PASSKEY_RP_ID and PASSKEY_ORIGINS are in the release table and the workflow comment, and the guide says to keep all three set on every release. The guide's opening, the listed regions and constants.cs describe the new settings. A new test requires every vars.* name in the deploy step to appear in the guide.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/web-authn-options-application.cs:26

Opportunity in round 1: accepted security decisions were dropped from the Design region. Fixed: the region again records why the RP ID is not derived from an arbitrary Host, why localhost stays allowed in production, and why the 200 or 400 answer revealing allowed names is acceptable.

### M7 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/aspire/projects/aspire-app-host/aca-host.cs:25

Violation. An app whose passkeys were made on its default Azure address can no longer be moved to a custom domain with dev deploy; the M1 fix introduced this. Trigger (produced): the guide tells operators to deploy first without passkey-rp-host, so the first passkeys get the RP ID ingress.<env>.<region>.azurecontainerapps.io (web-server.<env>... without yarp). crunchit records a deployment at web-server.purplecoast-c28f8c51.centralus.azurecontainerapps.io in its kanban task 049. To move, the operator keeps that name as passkey-rp-id, and PasskeyDomain.Problem requires an origin under it in passkey-origins. CustomHosts then returns the Azure address as a custom domain. deploy-runner.cs:97 calls AcaDomainDeployment.CheckAsync for it, and AcaDns.Problems demands a CNAME from that name to itself plus an asuid TXT record in Microsoft's zone. Neither can exist, so every deploy stops at 'Update DNS'. Established by reading the code; I ran no command. A direct aspire publish would also emit a custom domain and certificate for Azure's own name. Impact: the only way forward is to change the RP ID and orphan every passkey, which this task exists to prevent. Before the fix pass only the new host was bound, and the Azure address needed no binding. Fix: leave the app's own Azure-assigned address out of CustomHosts, for example any host ending in .azurecontainerapps.io, since Azure already serves it over HTTPS. Add this move to the guide, and correct the sentence at passkey-hosts.md:126 that says sending the Azure FQDN selects a different RP ID, which is untrue here. Recurrence: a CustomHosts test and an ACA publish case with the Azure address as RP ID and first origin, asserting that only the new host is in customDomains.

### M8 — Severity: suggestion — Status: open

- Axis: general
- Location: tools/dev-cli/endpoints/deprovision-command.cs:102

Opportunity. The deprovision cleanup reminder misses the additional hosts. Trigger (produced): run dev deprovision on an Azure app moved with the guide's example, where app.example.com and login.new-name.com both have a CNAME and an asuid TXT record. BuildPostDestroyLines and BuildManualCleanupLines (line 93) receive only CustomHost, so the output names login.new-name.com alone. The preflight also computes CustomHosts only in the deploy scope. Impact: the operator is not told to remove the old address's records and leaves a dangling alias, the outcome passkey-hosts.md says to avoid. Fix: compute CustomHosts in the deprovision scope too and print the reminder for each host. CustomHost can then be the first entry of that list instead of a second field. Recurrence: extend the reminder case in aspire-deploy-operator-text-given-tests.cs to two hosts.

### M9 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/aspire/projects/aspire-app-host/aca-host.cs:26

Opportunity. The error for an unsupported origin host names the wrong setting. CustomHosts passes each passkey-origins host to Parse, whose message always says 'Parameters:passkey-rp-host must be a bare DNS subdomain such as app.example.com.' Trigger (produced by an operator following the task's own second example, a move from example.com): on an ACA target, passkey-rp-host=login.new-name.com with passkey-origins=https://example.com,https://login.new-name.com. passkey-rp-host is valid, yet the deploy fails blaming it. Impact: the operator corrects the wrong value and does not learn that this path cannot bind a root domain. Fix: have the message name passkey-origins and the rejected host when the value came from there, and say that ACA deploys support subdomains only. State in the guide that a sign-in origin served by a separate front end cannot be listed on an ACA deploy unless its CNAME points directly at the app, because the front-end paragraph at line 124 currently suggests it can. Recurrence: a CustomHosts test asserting the message for a root-domain origin.

## Evidence

- login.png

## Reviewer summary

Round 2 review of task 717 at a00fc84d4, covering the fix delta since f947d8e27. All six round 1 findings (M1 to M6) are fixed. The M1 fix introduced one new bug, and there are two smaller new findings.

- M7 (bug): the fix now treats every host in passkey-origins as a custom domain that needs its own CNAME, TXT record and certificate. An app whose passkeys were made on its default Azure address must list that address, because it is the permanent RP ID. Nobody can create those DNS records for an azurecontainerapps.io name, so `dev deploy` always refuses the move to a custom domain. crunchit has a recorded deployment on that kind of address.
- M8 (suggestion): after `dev deprovision`, the DNS cleanup reminder names only the new host, although the old one now has records too.
- M9 (nit): a bad entry in passkey-origins produces an error that blames passkey-rp-host.

I ran no build, test, audit or product code. I read the delta, its call sites and the recorded results, and used read-only searches. The fix-pass record covers the change: build clean, 40 tests in five files including the Azure publish tests, skill lint, template-smoke, and audit with zero failures. No template flag regions changed. I found no mismatch between the restatement and the task, so I recorded no misread. I wrote no kitchen files. Disposition waits for the next fix pass.

## Reviewer detail

fix pass needed for open findings M7, M8, M9
