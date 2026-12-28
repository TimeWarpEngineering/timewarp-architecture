# Review round 4 — general

Written by the host from review/round-4/verdict.json.

- Scope reviewed: 6b23aea6f427b55e2bfcc294d067975fc3379184..319b88e34f7bfb28d635890b2365df386c2816cd
- Round: 4
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/aspire/projects/aspire-app-host/web-server-resource.cs:178

Violation. The AppHost refused a client id without a real secret on every publish, not only on a deployment. Fixed in round 2: the throw is gone from AddPublishedEntraSettings and the `dev deploy` preflight refuses through AspireDeployParameters.EntraCredentialProblem. The round 4 delta changes how the settings are read and adds no refusal; FilesOnlyPublish_Should_AllowClientIdWithoutSecret still covers it.

### M2 — Severity: suggestion — Status: fixed

- Location: skills/tw-deploy/references/parameter-notes.md:20

Opportunity (documentation drift). Two tw-deploy pages described the old `invalid_client` outcome. Fixed in round 2: both pages describe where the settings live, the forwarding on every target, and the refusal. The round 4 delta does not touch them.

### M3 — Severity: suggestion — Status: fixed

- Location: .github/app-workflows/workflow.yml:260

Opportunity. The generated release deploy job could not pass the Microsoft 365 settings. Fixed in round 2: all four ENTRA_* settings are mapped, each only when set, and AppCiWorkflowShape requires them.

### M4 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/services/deploy/aspire-deploy-environment.cs:33

Opportunity. Three Entra parameter names were bare literals with no agreement check. Fixed in round 2: all four are constants in AspireDeployParameters, compared with the AppHost constants by ResourceNames_Should_EqualTheAppHostConstants.

### M5 — Severity: suggestion — Status: fixed

- Location: .template.config/template.json:112

Opportunity (recorded result did not cover the change). Fixed in round 2: entra-publish-tests.cs is excluded under the (!web) condition and `dev template-smoke --variant SmokeNoWeb` is recorded as passing. The file name is unchanged by the round 4 class rename, so the exclusion still applies.

### M6 — Severity: nit — Status: fixed

- Location: tools/dev-cli/services/deploy/aspire-deploy-environment.cs:14

Opportunity (stale Design regions). Fixed in round 2: both Design regions name the passkey host and the four Entra parameters and describe PublishEnvironment.

### M7 — Severity: bug — Status: fixed

- Location: tools/dev-cli/services/aspire-deploy-preflight.cs:111

Violation. A failed read of the AppHost user secrets was ignored for the Microsoft 365 settings, so sign-in could be turned off silently. Fixed in round 3: the preflight passes the failure reason to EntraCredentialProblem, which refuses when the client id is unresolved or an enabled client id has no real secret, and prints no command output. The round 4 delta does not touch the preflight.

### M8 — Severity: nit — Status: fixed

- Location: tools/dev-cli/services/deploy-runner.cs:48

Opportunity (stale Design region). The region said publish validates the credentials. Fixed in round 3: it says PublishEnvironment hands publish the same settings as deploy, and the deploy preflight makes the refusal before confirmation.

### M9 — Severity: nit — Status: wontfix

- Location: tools/dev-cli/services/deploy/aspire-deploy-parameters.cs:165

Violation, constructed. After a failed user-secrets read, an unresolved tenant id or public origin is still dropped without a message. EntraCredentialProblem checks only the client id and the client secret. Trigger (constructed): the client id and secret both resolve from the environment or appsettings, the tenant id or public origin exists only in AppHost user secrets, and `dotnet user-secrets list` fails. No org repo or machine is known to have that mix. Impact: the app deploys with the default tenant `organizations` and an empty public origin. Fix: when the read failed and the client id is set, also refuse if the tenant id or public origin is unresolved. Recurrence: one more failed-read case in EntraPreflight_Should_RequireARealSecretOnlyWhenEnabled. Constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the fix delta from e4c175872 to 319b88e34. The product commit is 7256a65f0, which changes web-server-resource.cs and entra-publish-tests.cs; the rest is kitchen files. I also read the failed logs of CI run 52310192691, AspirePublishTargets and its test, TestGroups, and the decompiled Aspire.Hosting 17.0.2 builder and parameter code.

The saved-state fix is correct. DistributedApplicationBuilder.LoadDeploymentState calls AddJsonStream once, in publish mode, after the command line and environment sources, and it is the only JSON stream source in Aspire.Hosting. Skipping JsonStreamConfigurationProvider and walking the remaining providers in reverse keeps the normal last-wins order, including an explicit empty value falling back to the default. The value overload of AddParameter returns the captured value and does not read configuration again, so saved state cannot return through the parameter. The Design region explains the exclusion, and work.md says to recheck the provider on an Aspire upgrade. If Aspire stops loading state this way, the test's assertion that the previous tenant was loaded fails, so the exclusion cannot go stale silently.

The tests are not weakened. The expected values are unchanged, and each case now runs against a synthetic previous deployment in a temporary Aspire home that is deleted afterwards. The secret is compared as a boolean, so it is never printed. The class rename fits the convention that only the four target suites end in Publish_Given_, and the class still runs in the integration group.

The recorded gates cover this delta: build with 0 warnings and 0 errors, the 3 Entra tests, the 4 filter tests, the 50 publish tests and the audit. Template smoke was not re-run, which I accept because the delta adds no feature-flag regions. I ran no gates and no targeted test command. The goal restatement matches the task.

No new findings. The pushed PR head conflicts with master only in the kitchen work.md; the local tip merges cleanly. CI has not yet run on this fix.
