# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: ebdc7755d1c53e2601b81bef7f14444206257fe2..3dbf69b7eecb9fe1202f0300547a269b9b033c00
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tools/dev-cli/endpoints/open-command.cs:238

Violation, fixed. `dev open` opened the configured host instead of the live binding. It now opens AcaPublicApp.OpenHost, which is the live SniEnabled custom domain or the Azure FQDN when none is bound. This code has not changed since round 3.

### M2 — Severity: bug — Status: fixed

- Location: tools/dev-cli/endpoints/deprovision-command.cs:93

Violation, fixed. The DNS reminder was missing when `aspire destroy` failed. The manual cleanup text and the successful destroy text both name the CNAME and the asuid TXT to remove. This code has not changed since round 3.

### M3 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/services/aca-domain-deployment.cs:95

Opportunity, fixed. A Failed or Canceled certificate blocked repeat deploys without saying how to clear it. The failure message now prints the scoped certificate delete command, and passkey-hosts.md covers the case. This code has not changed since round 3.

### M4 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/services/deploy-runner.cs:15

Opportunity, fixed. The Design regions named in round 1 describe the DNS check, registration, certificate wait, binding, live host lookup and DNS reminder. These regions have not changed since round 3.

### M5 — Severity: suggestion — Status: fixed

- Location: skills/tw-deploy/SKILL.md:232

Opportunity, fixed. The tw-deploy skill and both Azure references gave the old `dev open` query and URL rule. They now give the live binding rule for `dev open` and the configured host rule for smoke, and the skill names DeployAca.BuildPublicAppArguments. These files have not changed since round 3.

## Reviewer notes

Reviewed the delta d9e355cef..3dbf69b7e: constants.cs, ingress-resource.cs, web-server-resource.cs, aca-domain-publish-tests.cs and the kitchen files. Compared it with the failed log of run 52384416334 and with the two failing checks, KubernetesRequiredParameters_Should_MatchTheAppHostsValuelessParameters and CombinedFilter_Should_SelectExactlyThePublishSafetySuites. Both AddParameter calls now name the same constant with the unchanged value managed-certificate, and because they pass a value they stay out of the value-less parameter scan. The renamed class no longer contains the Publish_Given_ suffix, matches the Entra test pattern, keeps its assertions, and runs in the integration test group. The two checks were not edited. The recorded Results name the build, the three test files and the audit, and the local test log shows the three classes passing. The implementer restatement matches the task. Conclusion: the fix is correct, M1 to M5 stay fixed, and there are no new findings.
