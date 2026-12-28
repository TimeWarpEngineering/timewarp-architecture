# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: ebdc7755d1c53e2601b81bef7f14444206257fe2..3dbf69b7eecb9fe1202f0300547a269b9b033c00
- Round: 4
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

Violation, fixed. `dev open` opened the configured host instead of the live binding. It now opens AcaPublicApp.OpenHost, which is the live SniEnabled custom domain or the Azure FQDN when none is bound. This code has not changed since round 3.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/endpoints/deprovision-command.cs:93

Violation, fixed. The DNS reminder was missing when `aspire destroy` failed. The manual cleanup text and the successful destroy text both name the CNAME and the asuid TXT to remove. This code has not changed since round 3.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/aca-domain-deployment.cs:95

Opportunity, fixed. A Failed or Canceled certificate blocked repeat deploys without saying how to clear it. The failure message now prints the scoped certificate delete command, and passkey-hosts.md covers the case. This code has not changed since round 3.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/deploy-runner.cs:15

Opportunity, fixed. The Design regions named in round 1 describe the DNS check, registration, certificate wait, binding, live host lookup and DNS reminder. These regions have not changed since round 3.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-deploy/SKILL.md:232

Opportunity, fixed. The tw-deploy skill and both Azure references gave the old `dev open` query and URL rule. They now give the live binding rule for `dev open` and the configured host rule for smoke, and the skill names DeployAca.BuildPublicAppArguments. These files have not changed since round 3.

## Reviewer summary

Round 4 review of task 716 at 3dbf69b7e, covering the changes since d9e355cef. The review is clean: M1 to M5 stay fixed and there are no new findings.

The only product change is CI fix pass 4 (7242135cb), which answers the two dev-cli-tests failures in ci (fast) run 52384416334.
- The certificate parameter name was a string literal in two AddParameter calls. Both now use a new constant, ManagedCertificateParameterName, with the same value, so the published parameter name is unchanged. I found no other literal AddParameter name in the AppHost.
- The domain publish test class matched the filter that must select only the four publish safety suites. It is now AcaDomainPublishParameters_Given_, the same pattern as EntraPublishParameters_Given_.

Neither failing check was edited, so nothing was weakened. The renamed test keeps its assertions. By the test-group rules it still runs in the integration CI leg, which runs the whole aspire-tests project.

I ran no build, tests, audit or targeted check. The recorded Results cover the fix, and the local test log agrees: all three named classes passed (2, 15 and 4 tests). The implementer's restatement matches the task, so there is no misread to record. I added the round 4 disposition to work.md and left it unstaged for the host.

Remaining risks: PR #924 at 7242135cb reported no CI checks when I looked, so green CI is not yet confirmed. The fix pass did not rerun template-smoke, which CI covers. The Results still contain an older generated-app command that filters on the previous class name, AcaDomainPublish_Given_; on a newly generated app, use AcaDomainPublishParameters_Given_. Nothing has run against a real Azure subscription, which the task puts out of scope.
