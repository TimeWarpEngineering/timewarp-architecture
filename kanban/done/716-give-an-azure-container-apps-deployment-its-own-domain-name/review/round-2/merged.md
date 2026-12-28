# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 5a645c92ecea45f9a89afccc6837c2e3eee0f429..498fe2dfcdaa4d466e1e9b875fff253614582275
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 1 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/open-command.cs:238

Violation, fixed. `dev open` opened the configured host instead of the live binding. BuildPublicAppArguments now projects the SniEnabled custom domain, AcaPublicApp.OpenHost uses it or falls back to the Azure FQDN, and the open preflight no longer reads the setting. Smoke still asks the configured host, so a missing binding fails there. Tests cover the bound, empty and absent third field. Targeted check, run because an empty third field could have produced `https://`: `/opt/azure-cli/bin/python3 -I /tmp/t716-q.py`, which ran the query through the Azure CLI's JMESPath and TSV formatter with absent, empty, Disabled and SniEnabled domains. The first three print a trailing tab, which ParsePublicApp trims to two fields, so BoundHost is null and the FQDN is used.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/deprovision-command.cs:93

Violation, fixed. The DNS reminder was missing when `aspire destroy` failed. BuildManualCleanupLines and BuildPostDestroyLines now both take the custom host and add the same reminder naming the CNAME and the asuid TXT. aspire-deploy-operator-text-given-tests.cs asserts both texts for aca and aca-neon, and that no reminder prints after a successful destroy without a host.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/aca-domain-deployment.cs:95

Opportunity, fixed. A Failed or Canceled certificate blocked repeat deploys without saying how to clear it. AspireDeployText.CertificateFailureMessage now prints the full `az containerapp env certificate delete` command with environment, resource group, subscription and certificate, and passkey-hosts.md step 2 covers the case. The installed Azure CLI source confirms that `--certificate` accepts a managed certificate's name. A test covers both states.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/deploy-runner.cs:15

Opportunity, fixed. The Design regions in deploy-runner.cs, ingress-resource.cs, constants.cs, open-command.cs, deploy-smoke-runner.cs and deprovision-command.cs now describe the DNS check, registration and certificate wait, the binding made by passkey-rp-host, the live host lookup and the DNS reminder.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-deploy/SKILL.md:231

Opportunity, documentation drift caused by the M1 fix. SKILL.md lines 231-233 say `dev open` on aca and aca-neon opens `https://<fqdn>`, and quote the exact `az containerapp list` query without the new customDomains field. The same old rule is in references/azure-container-apps.md:46 and :64, and in references/azure-container-apps-neon.md:211 and :274. Trigger (produced): an agent or operator in this repo or a generated app follows the skill for an app with a bound domain. Impact: the skill contradicts passkey-hosts.md step 2 and the code, and the quoted query never shows the bound host. Fix: in SKILL.md say that `dev open` opens the live SniEnabled custom domain, else the Azure FQDN, and that smoke asks the configured `passkey-rp-host`, else the FQDN. Drop the quoted query and name DeployAca.BuildPublicAppArguments instead, or update it to match. Correct the four reference lines the same way. Recurrence: removing the copied query leaves one owner for it, deploy-aca.cs, whose test already asserts the exact text.

## Reviewer summary

Round 2 review of task 716 at 498fe2dfc, covering the fix delta since 5a645c92e. All four round 1 findings (M1 to M4) are fixed. One new suggestion, M5, is open, so a short fix pass is needed.

- M1 fixed: `dev open` now reads the live SniEnabled domain from Azure and falls back to the Azure address. Smoke still asks the configured host.
- M2 fixed: the DNS reminder prints after a successful destroy and with the manual removal steps.
- M3 fixed: a Failed or Canceled certificate now prints the full delete command, with environment, group, subscription and certificate.
- M4 fixed: the named Design regions describe the new behaviour.
- M5 open (suggestion): the shipped `tw-deploy` skill still gives the old `az` query and says `dev open` always opens the Azure address. This is a text-only fix.

I ran one targeted check for a suspected M1 bug (an empty third field giving `https://`). I ran the new query through the installed Azure CLI's own JMESPath and TSV formatter on synthetic data with absent, empty, Disabled and SniEnabled domains. The output was correct in all four cases, and the parser turns the empty field into the Azure address. I also read the installed CLI source: `env certificate delete --certificate` accepts a managed certificate's name.

I ran no build, test or audit gates. The recorded Results cover the fix pass: build, both changed test files, skill lint, version check, default template-smoke and audit. The implementer restatement matches the task, so I recorded no misread.

Remaining risks: nothing has run against a real Azure subscription, which the task puts out of scope. `dev deprovision` follows the setting, as the checklist asks, so a machine without `passkey-rp-host` set gets no DNS reminder; the guide does cover removing the records. I added a round 2 entry to `work.md`; the disposition waits for M5.

## Reviewer detail

fix pass needed for open findings M5
