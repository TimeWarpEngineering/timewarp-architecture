# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 7025f55cfb89be594706831fca63e90e2efd3955..0209f5c0f9a98bf37aa959632e9aaa9160fa4ad4
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/aspire/projects/aspire-app-host/web-server-resource.cs:178

Violation. The AppHost refused a client id without a real secret on every publish, not only on a deployment. Fixed: the throw is gone from AddPublishedEntraSettings. The `dev deploy` preflight now refuses through AspireDeployParameters.EntraCredentialProblem, before the plan and confirmation, resolving environment, then user secret, then appsettings. FilesOnlyPublish_Should_AllowClientIdWithoutSecret covers all four targets and EntraPreflight_Should_RequireARealSecretOnlyWhenEnabled covers the refusal.

### M2 — Severity: suggestion — Status: fixed

- Location: skills/tw-deploy/references/parameter-notes.md:20

Opportunity (documentation drift). Two tw-deploy pages described the old `invalid_client` outcome. Fixed: parameter-notes.md and azure-container-apps-neon.md now say where each of the four settings lives, that `dev deploy` forwards them on every target, and that preflight refuses a missing or `unused` secret. `dev lint-skills` is recorded as passing.

### M3 — Severity: suggestion — Status: fixed

- Location: .github/app-workflows/workflow.yml:260

Opportunity. The generated release deploy job could not pass the Microsoft 365 settings. Fixed: ENTRA_CLIENT_ID, ENTRA_TENANT_ID and ENTRA_PUBLIC_ORIGIN come from variables and ENTRA_CLIENT_SECRET from secrets, each exported only when set. release-deploy.md lists them, and AppCiWorkflowShape requires all four mappings with their source and guard.

### M4 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/services/deploy/aspire-deploy-environment.cs:33

Opportunity. Three Entra parameter names were bare literals with no agreement check. Fixed: all four names are constants in AspireDeployParameters, and ResourceNames_Should_EqualTheAppHostConstants compares them with the AppHost constants.

### M5 — Severity: suggestion — Status: fixed

- Location: .template.config/template.json:112

Opportunity (recorded result did not cover the change). Fixed: entra-publish-tests.cs is excluded under the (!web) condition, its `#if web` is gone, and `dev template-smoke --variant SmokeNoWeb` is recorded as passing with the file omitted.

### M6 — Severity: nit — Status: fixed

- Location: tools/dev-cli/services/deploy/aspire-deploy-environment.cs:14

Opportunity (stale Design regions). Fixed: the Design regions of aspire-deploy-environment.cs and aspire-deploy-preflight.cs both name the passkey host and the four Entra parameters, and say PublishEnvironment passes the same set to aspire publish.

### M7 — Severity: bug — Status: open

- Location: tools/dev-cli/services/aspire-deploy-preflight.cs:253

Violation. A failed read of the AppHost user secrets is ignored for the Microsoft 365 settings, so sign-in can be turned off silently. The preflight passes `secretsCommandOutput?.Success == true` to CopyPublishParametersWhenUnset and EntraCredentialProblem, and both treat a failed read as 'not set'. The failure reason is computed only for the Kubernetes required parameters and the Neon strings, and it is reported only when one of those is missing.
Trigger (produced by a failure; read in the code, not reproduced): `dotnet user-secrets list` runs MSBuild under a 20 second limit and times out on a loaded machine, or exits nonzero. The codebase already handles this case for the other parameters.
Impact: (a) With the client id in user secrets, as the skill documents, EntraCredentialProblem returns null. Compose, aca, and Kubernetes with its committed parameters then deploy with an empty client id and no message. A redeploy of a live app would remove Microsoft 365 sign-in, which is the silent failure this task fixes. (b) With the client id in appsettings.json and the secret in user secrets, the deploy is refused, but the message only says to set the secret, which may already be set. The Design region of aspire-deploy-parameters.cs says that when the read fails and a parameter is missing, the report says the secrets could not be read.
Fix: compute the user-secrets failure reason once in the preflight (it is duplicated in two switches today) and pass it to EntraCredentialProblem in place of the bool. When the read failed and the client id, or the secret of an enabled client id, was not resolved from another source, refuse with UserSecretsUnreadableMessage. In the refusal, also name the Parameters__entra-client-secret environment variable, as the other missing-parameter reports do, because a release runner has no user secrets.
Recurrence: extend EntraPreflight_Should_RequireARealSecretOnlyWhenEnabled with a failed read, once with the client id unresolved and once with it in appsettings. Both must report the unreadable secrets.
Targeted command: `dotnet user-secrets list` on an unrestored throwaway project and on the AppHost with output discarded, to see whether a missing restore alone causes the failure. It does not; both exited 0 in about 6 seconds.

### M8 — Severity: nit — Status: open

- Location: tools/dev-cli/services/deploy-runner.cs:48

Opportunity (stale Design region, caused by the M1 fix). The region says 'PublishEnvironment includes the passkey host and Entra settings so publish validates the same credentials as deploy.' Publish no longer validates credentials; only the `dev deploy` preflight does.
Trigger (produced): a maintainer reads this region to learn where the refusal lives. Impact: it points them to the AppHost publish, where round 1 removed the check.
Fix: say that PublishEnvironment hands publish the same settings deploy uses, and that preflight refuses a client id without a real secret before the confirmation.

## Reviewer notes

Reviewed the fix delta 7025f55cf..0209f5c0f against the six round 1 findings, the task and the goal restatement.

Refusal: it moved from the AppHost to the `dev deploy` preflight and runs before the plan and the confirmation. It uses the same source order as the other deploy parameters, compares the placeholder without regard to case, and never prints the secret. `dev publish` and `dev deploy migrate` no longer need a credential.

Release job: the four mappings follow the existing passkey pattern, and an unset value is left out. The shape check's ban on the text `client-secret` was narrowed to the YAML key `client-secret:`, because the new mapping contains `entra-client-secret`. The existing test that an Azure login with a client secret fails is unchanged, so this is not a weakened check.

Tests: the AppHost refusal test was replaced by a files-only publish test on all four targets plus a preflight refusal test. That matches the intended behavior change and is explained in the record. The recorded results cover the delta, including the SmokeNoWeb variant.

New defects: the preflight drops the reason when the user secrets cannot be read, so Microsoft 365 can still be turned off silently or refused with misleading advice (M7). One Design region still says publish validates credentials (M8).

Conclusion: M1 to M6 are fixed; M7 and M8 are open. I ran no gates, only the one targeted command named in M7.
