# Review round 4 — merged

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 6b23aea6f427b55e2bfcc294d067975fc3379184..319b88e34f7bfb28d635890b2365df386c2816cd
- Round: 4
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

Violation. The AppHost refused a client id without a real secret on every publish, not only on a deployment. Fixed in round 2: the throw is gone from AddPublishedEntraSettings and the `dev deploy` preflight refuses through AspireDeployParameters.EntraCredentialProblem. The round 4 delta changes how the settings are read and adds no refusal; FilesOnlyPublish_Should_AllowClientIdWithoutSecret still covers it.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-deploy/references/parameter-notes.md:20

Opportunity (documentation drift). Two tw-deploy pages described the old `invalid_client` outcome. Fixed in round 2: both pages describe where the settings live, the forwarding on every target, and the refusal. The round 4 delta does not touch them.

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

Opportunity (recorded result did not cover the change). Fixed in round 2: entra-publish-tests.cs is excluded under the (!web) condition and `dev template-smoke --variant SmokeNoWeb` is recorded as passing. The file name is unchanged by the round 4 class rename, so the exclusion still applies.

### M6 — Severity: nit — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/deploy/aspire-deploy-environment.cs:14

Opportunity (stale Design regions). Fixed in round 2: both Design regions name the passkey host and the four Entra parameters and describe PublishEnvironment.

### M7 — Severity: bug — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/aspire-deploy-preflight.cs:111

Violation. A failed read of the AppHost user secrets was ignored for the Microsoft 365 settings, so sign-in could be turned off silently. Fixed in round 3: the preflight passes the failure reason to EntraCredentialProblem, which refuses when the client id is unresolved or an enabled client id has no real secret, and prints no command output. The round 4 delta does not touch the preflight.

### M8 — Severity: nit — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/deploy-runner.cs:48

Opportunity (stale Design region). The region said publish validates the credentials. Fixed in round 3: it says PublishEnvironment hands publish the same settings as deploy, and the deploy preflight makes the refusal before confirmation.

### M9 — Severity: nit — Status: wontfix

- Axis: general
- Location: tools/dev-cli/services/deploy/aspire-deploy-parameters.cs:165

Violation, constructed. After a failed user-secrets read, an unresolved tenant id or public origin is still dropped without a message. EntraCredentialProblem checks only the client id and the client secret. Trigger (constructed): the client id and secret both resolve from the environment or appsettings, the tenant id or public origin exists only in AppHost user secrets, and `dotnet user-secrets list` fails. No org repo or machine is known to have that mix. Impact: the app deploys with the default tenant `organizations` and an empty public origin. Fix: when the read failed and the client id is set, also refuse if the tenant id or public origin is unresolved. Recurrence: one more failed-read case in EntraPreflight_Should_RequireARealSecretOnlyWhenEnabled. Constructed trigger, recorded once; does not block.

## Reviewer summary

Round 4 passes with no open findings and no new ones. M9 stays wontfix, so the disposition is accepted-exceptions.

The delta fixes the red CI run 52310192691. I read that run's logs, and one test failed in each of the three red jobs:
- **ci (fast):** `CombinedFilter_Should_SelectExactlyThePublishSafetySuites` failed because the new Entra test class name matched the filter for the four publish safety suites. The class is renamed, so it no longer matches. It still runs in the integration group.
- **ci (integration) and ci (publish):** `Publish_Should_UseConfiguredValuesOnEveryTarget` failed because values saved by an earlier publish on the same machine replaced the current tenant ID. The AppHost now skips Aspire's saved state when it reads the four Microsoft 365 settings.

This was also a product bug. On a machine that had published before, old saved values could override the current settings or turn sign-in back on after they were removed. I decompiled Aspire.Hosting 17.0.2 to check the fix. Saved state is the only source Aspire adds as a JSON stream, and it is added last, so skipping that source type is correct. The tests now load a synthetic earlier deployment and first assert that it was loaded.

I ran no build, tests, audit or template smoke. The implementer records a build with 0 warnings and 0 errors, the 3 Entra tests, the 4 filter tests, all 50 publish tests and the audit passing. Template smoke was not re-run after this pass; the delta adds no feature-flag regions, and pull request CI runs the default variant.

**Before merging:** PR 921 has no CI result for this fix yet. GitHub shows no checks on the pushed commit 7256a65f0 and marks the PR as conflicting with master. The only conflict is in this task's `work.md`. The local tip 319b88e34 merges cleanly with master as of 4a8186024, so pushing the branch should clear it. If the PR still shows a conflict after the host pushes, merge master into the branch. CI must then pass.

**Outside this task:** Aspire's saved state also takes priority over current configuration for parameters declared the ordinary way. That behavior was there before this change.

The goal restatement still matches the task, so there is no misread to record. I added the round 4 result to `work.md`.
