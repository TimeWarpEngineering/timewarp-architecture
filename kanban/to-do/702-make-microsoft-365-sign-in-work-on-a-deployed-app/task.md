# Make Microsoft 365 sign-in work on a deployed app

## Description

Microsoft 365 sign-in cannot be turned on for a deployed app. The deployment ignores the configured client id and always publishes an empty one, and Compose and Kubernetes also lose the client secret. Nothing fails, so the only sign is that the sign-in button is missing. A second problem is in the same deploy code: after a failed health check on Azure without the ingress, the message names an address that does not exist.

Findings: RR-dev-cli-02, RR-dev-cli-09, from the repository review in task 663.

## Propagation

required

## Evidence

The cited code was read on master on 2026-12-25. Nothing has been reproduced by running it.

- `source/container-apps/aspire/projects/aspire-app-host/web-server-resource.cs:171-181` passes `""` as the published client id. That Aspire call never reads configuration. The tenant id and public origin use the same form.
- `AddAzureUserSecretEnvironment` in `aspire-deploy-environment.cs:43-53` copies the client secret only for the Azure targets. Compose and Kubernetes publish the placeholder `unused`.
- `tools/dev-cli/services/deploy-pipeline.cs:84` always names `SmokePaths`, although the check may have used `WebServerSmokePaths` (lines 35-40).

Read first, in `kanban/in-progress/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/`: `rr-dev-cli-02.md`, `rr-dev-cli-09.md`. They correct the original claims and list the counterexamples already ruled out.

## Requirements

- Start by reproducing each finding with a failing test. If one does not reproduce, record why and change nothing for it.
- The client id, tenant id and public origin come from configuration on every deploy target. `ingress-resource.cs` already reads its port this way.
- The client secret reaches every target, as a secret. It is never printed.
- A client id with the placeholder secret stops the deployment with a message that names the missing setting.
- An app that sets none of this deploys as before, with Microsoft 365 off.
- The health check message names the addresses that were tried. If the check failed before any request, it names none.

## Checklist

- [ ] Reproduce each finding and record the result.
- [ ] Test the published values for each target, with and without the settings.
- [ ] Test the refusal for a client id without a real secret.
- [ ] Correct `SmokeFailure_Should_SayTheDeploymentIsUp`, which expects the wrong address for an app without the ingress.
- [ ] Run `dev template-smoke`.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

- 675 will define one public origin for sign-in and provisioning. Only read the existing setting here, and do not add another one.
- Use synthetic values in tests. Do not change a real registration or deployment.

## Session

- Created: fdc653bf-ebac-493e-9e49-98a6d18b882b (2026-12-25)
