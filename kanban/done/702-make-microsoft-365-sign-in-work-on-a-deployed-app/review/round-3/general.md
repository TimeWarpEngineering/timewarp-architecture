# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 0209f5c0f9a98bf37aa959632e9aaa9160fa4ad4..e4c1758722db7e8aca4ab19907ed30b4c8f6b12a
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/aspire/projects/aspire-app-host/web-server-resource.cs:178

Violation. The AppHost refused a client id without a real secret on every publish, not only on a deployment. Fixed in round 2: the throw is gone from AddPublishedEntraSettings and the `dev deploy` preflight refuses through AspireDeployParameters.EntraCredentialProblem. The round 3 delta does not touch the AppHost.

### M2 — Severity: suggestion — Status: fixed

- Location: skills/tw-deploy/references/parameter-notes.md:20

Opportunity (documentation drift). Two tw-deploy pages described the old `invalid_client` outcome. Fixed in round 2: both pages describe where the settings live, the forwarding on every target, and the refusal. They still match the code after this delta.

### M3 — Severity: suggestion — Status: fixed

- Location: .github/app-workflows/workflow.yml:260

Opportunity. The generated release deploy job could not pass the Microsoft 365 settings. Fixed in round 2: all four ENTRA_* settings are mapped, each only when set, and AppCiWorkflowShape requires them.

### M4 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/services/deploy/aspire-deploy-environment.cs:33

Opportunity. Three Entra parameter names were bare literals with no agreement check. Fixed in round 2: all four are constants in AspireDeployParameters, compared with the AppHost constants by ResourceNames_Should_EqualTheAppHostConstants.

### M5 — Severity: suggestion — Status: fixed

- Location: .template.config/template.json:112

Opportunity (recorded result did not cover the change). Fixed in round 2: entra-publish-tests.cs is excluded under the (!web) condition and `dev template-smoke --variant SmokeNoWeb` is recorded as passing.

### M6 — Severity: nit — Status: fixed

- Location: tools/dev-cli/services/deploy/aspire-deploy-environment.cs:14

Opportunity (stale Design regions). Fixed in round 2: both Design regions name the passkey host and the four Entra parameters and describe PublishEnvironment.

### M7 — Severity: bug — Status: fixed

- Location: tools/dev-cli/services/aspire-deploy-preflight.cs:111

Violation. A failed read of the AppHost user secrets was ignored for the Microsoft 365 settings, so sign-in could be turned off silently. Fixed: the preflight computes the failure reason once and passes it to EntraCredentialProblem, which refuses with UserSecretsUnreadableMessage when the client id is unresolved, or when an enabled client id has no real secret. The refusal names the Parameters__ environment variables and carries only the timeout or exit code, not command output. EntraPreflight_Should_RequireARealSecretOnlyWhenEnabled covers both failed-read cases, the omitted credential, and the pass when the secret comes from the environment.

### M8 — Severity: nit — Status: fixed

- Location: tools/dev-cli/services/deploy-runner.cs:48

Opportunity (stale Design region). The region said publish validates the credentials. Fixed: it now says PublishEnvironment hands publish the same settings as deploy, and the deploy preflight refuses a client id without a real secret before confirmation.

### M9 — Severity: nit — Status: wontfix

- Location: tools/dev-cli/services/deploy/aspire-deploy-parameters.cs:165

Violation, constructed. After a failed user-secrets read, an unresolved tenant id or public origin is still dropped without a message. EntraCredentialProblem checks only the client id and the client secret. Trigger (constructed): the client id and secret both resolve from the environment or appsettings, the tenant id or public origin exists only in AppHost user secrets, and `dotnet user-secrets list` fails. No org repo or machine is known to have that mix, and the release job supplies all four from the environment. Impact: the app deploys with the default tenant `organizations` and an empty public origin. Fix: when the read failed and the client id is set, also refuse if the tenant id or public origin is unresolved. Recurrence: one more failed-read case in EntraPreflight_Should_RequireARealSecretOnlyWhenEnabled. Constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the fix delta from 0209f5c0f to e4c175872 (product commit 4ed0e6907): aspire-deploy-preflight.cs, aspire-deploy-parameters.cs, deploy-runner.cs, the preflight test, and the record in work.md. Also read the code the delta reaches: ResolveParameters, ParseUserSecret, CollectParameterProblems, CollectSecretProblems, the environment copy, the AppHost Entra settings and the generated release job.

M7 is fixed. The failure reason is computed once and shared by the Kubernetes, Neon and Entra checks, replacing two duplicate switches. The user-secrets read still happens for every scope that used it, including the Azure subscription lookup, whose separate late probe was removed. Partial output from a failed read is ignored, and command output no longer reaches an error message. The cost is less detail in the Kubernetes and Neon reports, which now show the exit code instead of the tool's first error line; the message still names the command to re-run.

M8 is fixed. The Design regions in deploy-runner.cs and aspire-deploy-parameters.cs match the code.

One new nit, M9, is recorded as wontfix because its trigger is constructed.

The recorded gates cover this delta: CLI install, build with 0 warnings and 0 errors, 18 preflight tests and the audit. Template smoke was not re-run after this pass, which I accept: the delta has no feature-flag regions, the earlier default and web-off runs are recorded as passing, and pull request CI smokes the default variant. I ran no gates and no targeted command. The goal restatement matches the task.
