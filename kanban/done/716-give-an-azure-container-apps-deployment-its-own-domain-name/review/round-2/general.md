# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 5a645c92ecea45f9a89afccc6837c2e3eee0f429..498fe2dfcdaa4d466e1e9b875fff253614582275
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tools/dev-cli/endpoints/open-command.cs:238

Violation, fixed. `dev open` opened the configured host instead of the live binding. BuildPublicAppArguments now projects the SniEnabled custom domain, AcaPublicApp.OpenHost uses it or falls back to the Azure FQDN, and the open preflight no longer reads the setting. Smoke still asks the configured host, so a missing binding fails there. Tests cover the bound, empty and absent third field. Targeted check, run because an empty third field could have produced `https://`: `/opt/azure-cli/bin/python3 -I /tmp/t716-q.py`, which ran the query through the Azure CLI's JMESPath and TSV formatter with absent, empty, Disabled and SniEnabled domains. The first three print a trailing tab, which ParsePublicApp trims to two fields, so BoundHost is null and the FQDN is used.

### M2 — Severity: bug — Status: fixed

- Location: tools/dev-cli/endpoints/deprovision-command.cs:93

Violation, fixed. The DNS reminder was missing when `aspire destroy` failed. BuildManualCleanupLines and BuildPostDestroyLines now both take the custom host and add the same reminder naming the CNAME and the asuid TXT. aspire-deploy-operator-text-given-tests.cs asserts both texts for aca and aca-neon, and that no reminder prints after a successful destroy without a host.

### M3 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/services/aca-domain-deployment.cs:95

Opportunity, fixed. A Failed or Canceled certificate blocked repeat deploys without saying how to clear it. AspireDeployText.CertificateFailureMessage now prints the full `az containerapp env certificate delete` command with environment, resource group, subscription and certificate, and passkey-hosts.md step 2 covers the case. The installed Azure CLI source confirms that `--certificate` accepts a managed certificate's name. A test covers both states.

### M4 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/services/deploy-runner.cs:15

Opportunity, fixed. The Design regions in deploy-runner.cs, ingress-resource.cs, constants.cs, open-command.cs, deploy-smoke-runner.cs and deprovision-command.cs now describe the DNS check, registration and certificate wait, the binding made by passkey-rp-host, the live host lookup and the DNS reminder.

### M5 — Severity: suggestion — Status: open

- Location: skills/tw-deploy/SKILL.md:231

Opportunity, documentation drift caused by the M1 fix. SKILL.md lines 231-233 say `dev open` on aca and aca-neon opens `https://<fqdn>`, and quote the exact `az containerapp list` query without the new customDomains field. The same old rule is in references/azure-container-apps.md:46 and :64, and in references/azure-container-apps-neon.md:211 and :274. Trigger (produced): an agent or operator in this repo or a generated app follows the skill for an app with a bound domain. Impact: the skill contradicts passkey-hosts.md step 2 and the code, and the quoted query never shows the bound host. Fix: in SKILL.md say that `dev open` opens the live SniEnabled custom domain, else the Azure FQDN, and that smoke asks the configured `passkey-rp-host`, else the FQDN. Drop the quoted query and name DeployAca.BuildPublicAppArguments instead, or update it to match. Correct the four reference lines the same way. Recurrence: removing the copied query leaves one owner for it, deploy-aca.cs, whose test already asserts the exact text.

## Reviewer notes

I reviewed the fix delta 5a645c92e..498fe2dfc against the task, the restatement and M1 to M4, and read the call sites the delta reaches: the open, deprovision, deploy and smoke paths, the preflight scopes, the certificate loop and the public app parser. M1 to M4 are fixed and the code is correct on the paths I traced. The live-binding query gives the right output for absent, empty, Disabled and SniEnabled domains through the Azure CLI's own formatter. The preflight now reads the host only for deploy and deprovision, and user secrets are still loaded for both. The certificate delete command is valid for managed certificates by name. The new tests assert behaviour, and no existing check was weakened: the changed query expectation follows the intended change. The recorded Results cover the fix pass. One suggestion is open, M5: the tw-deploy skill and two of its references still describe the old `dev open` behaviour and quote the old query.
