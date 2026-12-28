# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 498fe2dfcdaa4d466e1e9b875fff253614582275..d9e355cef51bef664681adccf34223fcc8365255
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tools/dev-cli/endpoints/open-command.cs:238

Violation, fixed. `dev open` opened the configured host instead of the live binding. It now opens AcaPublicApp.OpenHost, which is the live SniEnabled custom domain or the Azure FQDN when none is bound. Smoke still asks the configured host, so a missing binding fails there. No code changed since round 2.

### M2 — Severity: bug — Status: fixed

- Location: tools/dev-cli/endpoints/deprovision-command.cs:93

Violation, fixed. The DNS reminder was missing when `aspire destroy` failed. The manual cleanup text and the successful destroy text both name the CNAME and the asuid TXT to remove, with tests for aca and aca-neon. No code changed since round 2.

### M3 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/services/aca-domain-deployment.cs:95

Opportunity, fixed. A Failed or Canceled certificate blocked repeat deploys without saying how to clear it. The failure message now prints the scoped `az containerapp env certificate delete` command, and passkey-hosts.md step 2 covers the case. No code changed since round 2.

### M4 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/services/deploy-runner.cs:15

Opportunity, fixed. The Design regions named in round 1 describe the DNS check, registration, certificate wait, binding, live host lookup and DNS reminder. No code changed since round 2.

### M5 — Severity: suggestion — Status: fixed

- Location: skills/tw-deploy/SKILL.md:232

Opportunity, fixed. The tw-deploy skill and both Azure references gave the old `dev open` query and URL rule. SKILL.md now names DeployAca.BuildPublicAppArguments instead of copying the query. All three files say that `dev open` opens the live SniEnabled domain or the Azure FQDN, and that smoke asks `passkey-rp-host` or the Azure FQDN when it is not set. This matches open-command.cs:238, aca-public-app.cs:9 and deploy-smoke-runner.cs. A search of skills/ found no remaining copy of the query or the old FQDN placeholders.

## Reviewer notes

Reviewed the delta 498fe2dfc..d9e355cef: text changes in skills/tw-deploy/SKILL.md, references/azure-container-apps.md and references/azure-container-apps-neon.md, plus kitchen files. Compared each changed statement with open-command.cs, deploy-smoke-runner.cs, deploy-aca.cs and aca-public-app.cs: which host `dev open` uses, which host smoke uses, the smoke paths with and without yarp, and the single external app rule. All of them match, and passkey-hosts.md agrees. Searched skills/ for leftover copies of the old query and FQDN placeholders and found none. The recorded Results cover the fix, and the implementer restatement matches the task. Conclusion: M1 to M5 are fixed, with no new findings.
