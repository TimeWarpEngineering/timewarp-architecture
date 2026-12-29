# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 8f3037faf75c5b3aceb12ff934053a2408e194f7..91943ae9156cbcaf53a959685c49e374f0a8793d
- Round: 4
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 5 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 2 | 2 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/aspire/projects/aspire-app-host/aca-domains.cs:9

Violation in round 1: the documented Azure Container Apps move dropped the old custom domain's HTTPS binding. Fixed: the CLI and the AppHost share one host list, and each custom host gets a DNS check, a managed certificate and a binding. Fix pass 4 edits this method but keeps the same parameter names, defaults and bindings.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/aspire/projects/aspire-app-host/passkey-domain.cs:22

Violation in round 1: Azure's shared regional domains were accepted as an RP ID. Fixed: literal and one-label wildcard rules for azurecontainerapps.io and cloudapp.azure.com sit beside the embedded suffix list. Not touched by fix pass 4.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-spa/features/identity/passkey-ceremony-failure-reporting.cs:79

Violation in round 1: cancelling the prompt on a moved site showed the original-address message. Fixed: only SecurityError selects the fallback, NotAllowedError keeps its usual messages, and account creation has its own wording. Not touched by fix pass 4.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/container-apps/aspire/aspire-tests/aca-domain-publish-tests.cs:24

Violation in round 1: no published-output coverage for the new parameters. Fixed: the publish tests cover compose, kubernetes, aca and aca-neon with all three parameters, plus an ACA case whose RP ID is the default Azure address. Not touched by fix pass 4.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-deploy/references/release-deploy.md:46

Opportunity in round 1: documentation drift. Fixed: PASSKEY_RP_ID and PASSKEY_ORIGINS are in the release table and the workflow comment, and a test requires every vars.* name in the deploy step to appear in the guide. Not touched by fix pass 4.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/identity/web-authn-options-application.cs:26

Opportunity in round 1: accepted security decisions were dropped from the Design region. Fixed: the region again records why the RP ID is not derived from an arbitrary Host, why localhost stays allowed in production, and why revealing allowed names is acceptable. Not touched by fix pass 4.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/aspire/projects/aspire-app-host/aca-host.cs:25

Violation in round 2: an app whose passkeys were made on its default Azure address could not move to a custom domain, because the deploy demanded DNS records in Microsoft's zone. Fixed: CustomHosts leaves out names ending in .azurecontainerapps.io, so the DNS check, certificate request and binding cover only the new host. Fix pass 4 still iterates that filtered list and keys the primary parameter on the host.

### M8 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/deprovision-command.cs:102

Opportunity in round 2: the deprovision reminder named only the new host. Fixed: deploy and deprovision resolve the same host list, and both cleanup outputs print one reminder per custom host. Not touched by fix pass 4.

### M9 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/aspire/projects/aspire-app-host/aca-host.cs:26

Opportunity in round 2: a bad passkey-origins host produced an error that blamed passkey-rp-host. Fixed: the message names passkey-origins and the rejected host and says ACA deploys support only DNS subdomains. Not touched by fix pass 4.

### M10 — Severity: nit — Status: wontfix

- Axis: general
- Location: tools/dev-cli/services/deploy/aspire-deploy-environment.cs:14

Opportunity: stale Design comment. This region and the one at tools/dev-cli/services/aspire-deploy-preflight.cs:30 say every deploy target copies 'the passkey host and four Entra parameters' from user secrets. Trigger (produced): the PublishParameters list now also holds the passkey RP ID and origins. Impact: a reader could think those two settings are not copied; behavior is correct. Fix: point to PublishParameters without a count. Recurrence: naming the list instead of counting it prevents a repeat. Wontfix rationale: comment only, with correct code and a correct operator guide. Correct it the next time either file changes; fix pass 4 changed neither. Recorded in review/disposition.md.

### M11 — Severity: nit — Status: wontfix

- Axis: general
- Location: tests/tools/dev-cli-tests/aspire-deploy-parameters-given-tests.cs:6

Opportunity: stale Design comment. The region says every AddParameter names a constants.cs identifier first. Trigger (produced): aca-domains.cs:26-27 now pass the local variables domainParameterName and certificateParameterName. Impact: the stated rule is broader than what the scan enforces, which is any identifier. The check is not weakened: a call without a value that passes a name outside constants.cs still fails the test, because the constants lookup throws, and both of these calls carry a default value. Fix: say every AddParameter starts with an identifier, and one without a value must be a constants.cs name. Recurrence: the existing lookup already enforces the part that matters. Wontfix rationale: comment only, with a correct test. Correct it the next time the file changes. Recorded in review/disposition.md.

## Evidence

- login.png

## Reviewer summary

Round 4 review of task 717 at 91943ae91, covering fix pass 4 (7192828d6) since 8f25bfdfd. The fix is correct and nothing is open.

The only product change is in aca-domains.cs. CI run 52536485209 failed one dev-cli test because two AddParameter calls built their names inline, and the test's source scan accepts only an identifier there. The fix moves each name into a local variable. The parameter names, defaults and certificate bindings are the same as before, and the test was not changed. That test was the only failure in the run; the integration, publish, template-smoke and skill lint jobs passed.

I recorded one new nit, M11, as wontfix. The test's Design region says every AddParameter names a constants.cs identifier, and these two calls now pass a local variable. The scan still catches a parameter without a value. M10 stays wontfix, because neither file it names changed.

I ran no build, tests or audit. The fix pass record shows a clean build, 15 passing tests in the affected file and an audit with zero failures. It did not rerun the ACA publish tests after this edit. They last passed in fix pass 3, and CI's integration job runs them.

Two things for the host to watch on PR #925 (https://github.com/TimeWarpEngineering/timewarp-architecture/pull/925):
- GitHub shows it as conflicting with master, and no checks are reported yet. The pushed head is 7192828d6, and the only conflict is in this task's work.md. A local trial merge of the branch tip 91943ae91 with master is clean, so pushing the tip should clear it.
- The CI fix is not yet confirmed by a CI run.

The implementer's restatement matches the task, so I recorded no misread. I updated the review disposition in work.md and review/disposition.md. Both are unstaged for the host.
