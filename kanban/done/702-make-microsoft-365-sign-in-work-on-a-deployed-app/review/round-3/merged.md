# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 0209f5c0f9a98bf37aa959632e9aaa9160fa4ad4..e4c1758722db7e8aca4ab19907ed30b4c8f6b12a
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 2 | 0 |
| suggestion | 0 | 4 | 0 |
| nit | 0 | 2 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/aspire/projects/aspire-app-host/web-server-resource.cs:178

Violation. The AppHost refused a client id without a real secret on every publish, not only on a deployment. Fixed in round 2: the throw is gone from AddPublishedEntraSettings and the `dev deploy` preflight refuses through AspireDeployParameters.EntraCredentialProblem. The round 3 delta does not touch the AppHost.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-deploy/references/parameter-notes.md:20

Opportunity (documentation drift). Two tw-deploy pages described the old `invalid_client` outcome. Fixed in round 2: both pages describe where the settings live, the forwarding on every target, and the refusal. They still match the code after this delta.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: .github/app-workflows/workflow.yml:260

Opportunity. The generated release deploy job could not pass the Microsoft 365 settings. Fixed in round 2: all four ENTRA_* settings are mapped, each only when set, and AppCiWorkflowShape requires them.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/deploy/aspire-deploy-environment.cs:33

Opportunity. Three Entra parameter names were bare literals with no agreement check. Fixed in round 2: all four are constants in AspireDeployParameters, compared with the AppHost constants by ResourceNames_Should_EqualTheAppHostConstants.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: .template.config/template.json:112

Opportunity (recorded result did not cover the change). Fixed in round 2: entra-publish-tests.cs is excluded under the (!web) condition and `dev template-smoke --variant SmokeNoWeb` is recorded as passing.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/deploy/aspire-deploy-environment.cs:14

Opportunity (stale Design regions). Fixed in round 2: both Design regions name the passkey host and the four Entra parameters and describe PublishEnvironment.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/aspire-deploy-preflight.cs:111

Violation. A failed read of the AppHost user secrets was ignored for the Microsoft 365 settings, so sign-in could be turned off silently. Fixed: the preflight computes the failure reason once and passes it to EntraCredentialProblem, which refuses with UserSecretsUnreadableMessage when the client id is unresolved, or when an enabled client id has no real secret. The refusal names the Parameters__ environment variables and carries only the timeout or exit code, not command output. EntraPreflight_Should_RequireARealSecretOnlyWhenEnabled covers both failed-read cases, the omitted credential, and the pass when the secret comes from the environment.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/deploy-runner.cs:48

Opportunity (stale Design region). The region said publish validates the credentials. Fixed: it now says PublishEnvironment hands publish the same settings as deploy, and the deploy preflight refuses a client id without a real secret before confirmation.

### M9 — Severity: nit — Status: wontfix

- Axis: general
- Location: tools/dev-cli/services/deploy/aspire-deploy-parameters.cs:165

Violation, constructed. After a failed user-secrets read, an unresolved tenant id or public origin is still dropped without a message. EntraCredentialProblem checks only the client id and the client secret. Trigger (constructed): the client id and secret both resolve from the environment or appsettings, the tenant id or public origin exists only in AppHost user secrets, and `dotnet user-secrets list` fails. No org repo or machine is known to have that mix, and the release job supplies all four from the environment. Impact: the app deploys with the default tenant `organizations` and an empty public origin. Fix: when the read failed and the client id is set, also refuse if the tenant id or public origin is unresolved. Recurrence: one more failed-read case in EntraPreflight_Should_RequireARealSecretOnlyWhenEnabled. Constructed trigger, recorded once; does not block.

## Reviewer summary

Round 3 passes with no open findings. The fix pass resolved both round 2 findings, M7 and M8. I recorded one new nit, M9, as wontfix, so the disposition is accepted-exceptions.

M7 (bug, fixed): `dev deploy` now stops before the confirmation when the AppHost user secrets cannot be read and either the client id or the secret of an enabled client id is still unresolved. The message says the secrets could not be read, gives the timeout or exit code, and names the environment variables. It never prints the command's output. If both values come from another source, the deploy continues.

M8 (nit, fixed): the Design comment in `deploy-runner.cs` now says the deploy preflight makes the refusal, not publish.

M9 (nit, wontfix): when the read fails but the client id and secret both come from elsewhere, a tenant id or public origin kept only in user secrets is still dropped without a message. No org repo is known to have that mix, so it does not block.

Behavior to know about: if `dotnet user-secrets list` fails or exceeds its 20 second limit, `dev deploy` now also stops for an app that does not use Microsoft 365, because it cannot tell whether sign-in is meant to be on. A repeated failure in the release job would therefore stop the release with that message. I did not see this happen, and round 2 measured the read at about 6 seconds.

I reviewed by reading the fix delta, its callers and the recorded results, and ran no build, tests, audit or template smoke. The implementer records the CLI install, the build with 0 warnings and 0 errors, all 18 preflight tests and the audit passing for this fix pass. The template smoke was not re-run after this pass. The earlier runs are recorded as passing, this delta adds no feature-flag regions, and pull request CI smokes the default variant.

The goal restatement still matches the task, so there is no misread to record. I added the round 3 result, final counts and disposition to `work.md`.
