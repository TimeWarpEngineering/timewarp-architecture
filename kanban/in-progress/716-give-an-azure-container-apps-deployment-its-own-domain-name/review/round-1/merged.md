# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: ebdc7755d1c53e2601b81bef7f14444206257fe2..5a645c92ecea45f9a89afccc6837c2e3eee0f429
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 2 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tools/dev-cli/endpoints/open-command.cs:237

Violation. `dev open` opens `CustomHost ?? Fqdn`, and CustomHost is the operator's setting, not the live binding. The requirement is that it opens the custom domain when there is one. Trigger (produced): follow passkey-hosts.md step 1. The operator sets `Parameters:passkey-rp-host`, and `dev deploy` stops for the missing DNS records. Until the records propagate and a later deploy finishes, `dev open --target aca-neon` opens a name that does not resolve or has no certificate, although the Azure address works. Reverse trigger: the release job binds the domain through the PASSKEY_RP_HOST variable, and an operator machine without the user secret gets the Azure address although a custom domain is bound. Impact: a broken or wrong URL. Fix: read the binding from Azure. `dev open` already runs `az containerapp list` through DeployAca.BuildPublicAppArguments. Add the SniEnabled customDomains name to that projection and to AcaPublicApp, and open it when present, else the FQDN. The smoke step runs after the binding deploy and must keep asking the configured host, so a missing binding still fails there. Recurrence: extend deploy-operate-container-apps-given-tests.cs with bound, registered but Disabled, and absent domains.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: tools/dev-cli/endpoints/deprovision-command.cs:100

Violation. The DNS reminder prints only after `aspire destroy` succeeds. The failure branch returns earlier, after BuildManualCleanupLines, and never mentions the records. Trigger (produced): `aspire destroy` only knows deployments recorded on the machine that ran the deploy (stated in this file's Design region and in the printed text). An app deployed by the release job is therefore removed through the failure path and the printed `az group delete`. Impact: the requirement that `dev deprovision` says the DNS records stay and should be removed is not met on that path, and a dangling CNAME is left behind. The aca-neon Neon project note already prints on both success and failure. Fix: print the reminder on both paths, for example by passing the custom host to BuildManualCleanupLines and BuildPostDestroyLines. Recurrence: assert both texts with a host in aspire-deploy-operator-text-given-tests.cs.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: tools/dev-cli/services/aca-domain-deployment.cs:92

Opportunity. When the managed certificate is Failed or Canceled, every repeat of `dev deploy` stops at the same point until the operator deletes that certificate. The message names only the certificate, not the environment, the resource group or a command. Trigger (produced): issuance fails, for example because a CAA record does not allow digicert.com, and the operator fixes DNS and repeats the deploy as the guide says. Impact: the same command cannot finish the job, and the operator has to work out the az call, although the task wants `dev deploy` to lead the operator and a stopped deploy to be repeatable. Fix: print the exact command, `az containerapp env certificate delete --name <EnvironmentName> --resource-group <group> --subscription <id> --certificate <certificate>`, and mention this case in passkey-hosts.md step 2. Recurrence: put the text in a pure helper under services/deploy and test it.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: tools/dev-cli/services/deploy-runner.cs:13

Opportunity. Design regions, which this repo treats as the record of intent, still describe the old behaviour. (1) deploy-runner.cs step 2 says `aspire deploy (the same arguments and preflight as before)` and does not mention the DNS check before confirmation or the hostname registration and certificate request before `aspire deploy`. (2) ingress-resource.cs:72 and constants.cs:39 describe passkey-rp-host only as an extra passkey host, not as the setting that also binds the domain and certificate on Azure Container Apps, where localhost and root domains are now refused. (3) open-command.cs:24 and deploy-smoke-runner.cs:8 say the ACA URL is always `https://<fqdn>`. (4) deprovision-command.cs step 4 does not list the DNS reminder. Impact: the next editor reads the wrong contract. Fix: update those regions together with M1 and M2.

## Reviewer summary

Round 1 review of task 716 at 5a645c92e. The core design holds. One setting (`passkey-rp-host`) drives the DNS check, hostname registration, managed certificate, SNI binding and passkey host on both Azure targets, with and without yarp. DNS is checked before confirmation and before any change. Registration and certificate requests can be repeated. The certificate name comes from one function compiled into both the AppHost and the dev CLI.

Four findings are open:
- M1 (bug): `dev open` trusts the setting instead of the live binding. While DNS propagates it opens a name that does not work yet. On a machine without the setting it misses a domain that is bound.
- M2 (bug): `dev deprovision` gives the DNS reminder only when `aspire destroy` succeeds. The failure path, which prints the manual `az group delete`, never mentions the records.
- M3 (suggestion): a failed managed certificate blocks every repeat deploy, and the message does not give the command, environment or resource group needed to clear it.
- M4 (suggestion): several Design regions still describe the behaviour before this change.

The implementer restatement matches the original task, so I recorded no misread. I ran no build, test or audit gates. I read the recorded Results, which cover the build, the targeted tests, the template-smoke matrix, publish on both targets and the audit. I also decompiled the installed Aspire 17.0.2 packages and read the installed Azure CLI source to check parameter precedence, the binding expression and how the certificate commands behave. Nothing has been run against a real Azure subscription, which the task puts out of scope. I added a short Review entry to `work.md`; the disposition waits for the fix pass.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4
