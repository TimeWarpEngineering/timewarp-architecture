# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 6b23aea6f427b55e2bfcc294d067975fc3379184..7025f55cfb89be594706831fca63e90e2efd3955
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/aspire/projects/aspire-app-host/web-server-resource.cs:178

Violation. The refusal stops every publish, not only a deployment. AddPublishedEntraSettings throws whenever IsPublishMode is true, a client id is set and the secret is unset. Only `dev deploy` forwards user secrets (deploy-runner.cs:126). `dev publish` (aspire-publish.cs, PublishAndCheckAsync) and the republish in `dev deploy migrate` (deploy-migrate-command.cs:104) call aspire publish with no environment.
Trigger (produced by the documented layout; read in the code, not run): the client id is committed in the AppHost appsettings.json Parameters section and the secret is in user secrets, as skills/tw-deploy/references/parameter-notes.md:6-9 advises. Then `dev publish <target>` fails, the generated app's CI fails on every pull request because it runs `dev publish all`, and `dev deploy migrate` fails when its artifact is missing. No org repo was found with a client id set; before this change setting one had no effect.
Impact: turning Microsoft 365 on breaks CI for a command that only writes files and needs no secret. The task asks for the refusal to stop the deployment. In `dev deploy` the refusal also arrives late, after the confirmation, and the publish failure text says to re-run `dev publish <target>`, which does not read user secrets and so cannot succeed.
Fix: refuse in the `dev deploy` preflight, beside the passkey host check, resolving the client id and secret from environment, then user secret, then appsettings, and name Parameters:entra-client-secret with the command that sets it. Let a files-only publish succeed, since the output carries only an empty secret reference. If the AppHost keeps a guard for raw `aspire deploy`, limit it to deploying.
Recurrence: a preflight test for the refusal, and an AppHost test that a files-only publish with a client id and no secret succeeds.

### M2 — Severity: suggestion — Status: open

- Location: skills/tw-deploy/references/parameter-notes.md:20

Opportunity (documentation drift). Two pages of the tw-deploy skill, which ships in every generated app, still describe the old behavior. parameter-notes.md:20-24 and azure-container-apps-neon.md:188-193 say that a client id with the `unused` placeholder makes sign-in fail with AADSTS `invalid_client`. That deployment is now refused.
Trigger (produced): an operator or agent follows the skill to turn Microsoft 365 on. The pages also do not say that `dev deploy` now copies the client id, tenant id and public origin from user secrets on every target.
Fix: replace the `invalid_client` sentences with the refusal and the setting it names. State where each of the four parameters is set and that `dev deploy` forwards them on every target. Match the wording to the outcome of M1, and run `dev lint-skills`.

### M3 — Severity: suggestion — Status: open

- Location: .github/app-workflows/workflow.yml:275

Opportunity. The generated app's release deploy job cannot turn Microsoft 365 on. It maps the passkey host and the Neon strings into Parameters__ variables, but none of the four Entra parameters, and the GitHub runner has no user secrets.
Trigger (produced): an app deploys through this job, the only deploy path in its CI. With no client id set, sign-in stays off. With the client id committed in appsettings, the job is now refused, and references/release-deploy.md offers no setting for the secret.
Fix: map optional variables for the client id, tenant id and public origin, and a repository secret for the client secret, each only when set, like PASSKEY_RP_HOST. Use an ENTRA_ prefix, because AZURE_CLIENT_ID is the deploy identity. Add them to the workflow comment and to the table in release-deploy.md.
Recurrence: extend the AppCiWorkflowShape check to require the four mappings.

### M4 — Severity: suggestion — Status: open

- Location: tools/dev-cli/services/deploy/aspire-deploy-environment.cs:33

Opportunity. The names "entra-client-id", "entra-tenant-id" and "entra-public-origin" are bare literals that must equal the AppHost constants (constants.cs:94-97), and nothing checks it. AGENTS.md requires generation or a build check when two things must agree.
Trigger: an AppHost parameter is renamed. The CLI then forwards a name nobody reads, and Microsoft 365 is silently off again, which is the failure this task fixes. The new preflight test repeats the same literals, so it would still pass.
Fix: declare the three names beside EntraClientSecretParameter in AspireDeployParameters. Assert all four against the AppHost constants in ResourceNames_Should_EqualTheAppHostConstants (deploy-operate-app-host-agreement-given-tests.cs:22-23), which already does this for the passkey host and the ingress port.

### M5 — Severity: suggestion — Status: open

- Location: tests/container-apps/aspire/aspire-tests/entra-publish-tests.cs:13

Opportunity (recorded result does not cover the change). The new test file wraps its whole body in `#if web`, but the record shows only the default `dev template-smoke`. AGENTS.md asks for the matrix when `#if flag` regions change, because pull request CI smokes only the default variant.
Trigger: generating with `--web false` ships a test class with no tests, only a module initializer that registers it. Whether that builds without warnings and runs is unproven, and a failure would appear only in the nightly matrix.
Fix: exclude this file under the existing `(!web)` condition in .template.config/template.json, as ingress-smoke-tests.cs is, and drop the `#if`. Then run `dev template-smoke --variant SmokeNoWeb` and record it.

### M6 — Severity: nit — Status: open

- Location: tools/dev-cli/services/deploy/aspire-deploy-environment.cs:14

Opportunity (stale Design regions). This region still says only the passkey host is copied the same way, and does not mention the Entra parameters or PublishEnvironment. The Design region of tools/dev-cli/services/aspire-deploy-preflight.cs:31-33 likewise says `dev deploy` reads and copies only Parameters:passkey-rp-host.
Impact: Design regions are the intent record for these files, and they now omit the behavior this change adds.
Fix: state in both that the passkey host and the four Entra parameters are copied for every deploy target, and that PublishEnvironment hands the same set to aspire publish.

## Reviewer notes

Reviewed the full diff against the task, the goal restatement, and the two corrected findings from task 663 (rr-dev-cli-02 and rr-dev-cli-09).

Published settings: the AppHost now reads the client id, tenant id and public origin from configuration before declaring each parameter, so the constant-value overload no longer discards them. With nothing set, the values stay empty, `organizations`, empty and `unused`, so Microsoft 365 stays off. The copy from user secrets runs for every deploy target, and an environment variable still wins.

Secret handling: the secret is now also passed to the aspire publish process, so I checked whether it could reach the output. In the decompiled Aspire 17.0.2 packages, the Compose publisher writes the `.env` without values and the Kubernetes publisher writes an empty string for a secret parameter. For the Azure targets I relied on the parameter being secret with no default, which the new test asserts; I did not decompile that package. The secret is not added to the plan or the command line.

Smoke message: the paths come from the check itself, a failure before any request returns an empty list, and an app without the ingress reports `/alive`. The corrected test now asserts the right path.

Tests: the assertion removed from the Azure user-secret test moved to a new test of the shared copy, so no check was weakened. The `.editorconfig` and `BannedSymbols.txt` edits are audit baseline and already match master.

Conclusion: the core fix is right, but the refusal is placed too broadly (M1). The shipped skill, the release deploy job, the name agreement, the web-off variant and two Design regions still need to follow the change (M2 to M6). I ran no gates.
