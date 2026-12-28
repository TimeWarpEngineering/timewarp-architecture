# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 498fe2dfcdaa4d466e1e9b875fff253614582275..d9e355cef51bef664681adccf34223fcc8365255
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/open-command.cs:238

Violation, fixed. `dev open` opened the configured host instead of the live binding. It now opens AcaPublicApp.OpenHost, which is the live SniEnabled custom domain or the Azure FQDN when none is bound. Smoke still asks the configured host, so a missing binding fails there. No code changed since round 2.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/deprovision-command.cs:93

Violation, fixed. The DNS reminder was missing when `aspire destroy` failed. The manual cleanup text and the successful destroy text both name the CNAME and the asuid TXT to remove, with tests for aca and aca-neon. No code changed since round 2.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/aca-domain-deployment.cs:95

Opportunity, fixed. A Failed or Canceled certificate blocked repeat deploys without saying how to clear it. The failure message now prints the scoped `az containerapp env certificate delete` command, and passkey-hosts.md step 2 covers the case. No code changed since round 2.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/deploy-runner.cs:15

Opportunity, fixed. The Design regions named in round 1 describe the DNS check, registration, certificate wait, binding, live host lookup and DNS reminder. No code changed since round 2.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-deploy/SKILL.md:232

Opportunity, fixed. The tw-deploy skill and both Azure references gave the old `dev open` query and URL rule. SKILL.md now names DeployAca.BuildPublicAppArguments instead of copying the query. All three files say that `dev open` opens the live SniEnabled domain or the Azure FQDN, and that smoke asks `passkey-rp-host` or the Azure FQDN when it is not set. This matches open-command.cs:238, aca-public-app.cs:9 and deploy-smoke-runner.cs. A search of skills/ found no remaining copy of the query or the old FQDN placeholders.

## Reviewer summary

Round 3 review of task 716 at d9e355cef, covering the changes since 498fe2dfc. The review is clean: M5 is fixed, M1 to M4 stay fixed, and there are no new findings.

The only product change since round 2 is text in three tw-deploy files: SKILL.md, azure-container-apps.md and azure-container-apps-neon.md. I compared it with the code. `dev open` uses the live SniEnabled domain or, without one, the Azure address. Smoke uses the configured `passkey-rp-host` or, when it is not set, the Azure address. The guides now say the same. The copied `az` query is gone, and the skill names `DeployAca.BuildPublicAppArguments` instead. I found no old version of the rule elsewhere under skills/.

I ran no build, tests, audit or targeted check. The recorded Results cover this text-only fix: build, skill lint, version check, default template-smoke, audit, and a comparison of the three guides in a generated app. The implementer's restatement matches the task, so there is no misread to record. I added the round 3 disposition to work.md and left it unstaged for the host.

Remaining risks: nothing has run against a real Azure subscription, which the task puts out of scope. `dev deprovision` prints the DNS reminder only on a machine where `passkey-rp-host` is set, though the guide also tells the operator to remove the records. The branch was 4 commits behind master when the review started, going by local refs without a fetch.
