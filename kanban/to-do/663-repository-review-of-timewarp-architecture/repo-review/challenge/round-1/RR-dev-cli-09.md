# RR-dev-cli-09 by grok-4.7 (reviewer-grok)

I'll judge only RR-dev-cli-09 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding cites two sites. I'll read those and the smoke-path and mode logic they depend on.

RR-dev-cli-09 Revise

The smoke mismatch is real and produced. The mode half is constructed, and its impact does not happen on every typo.

Smoke. `FailureMessage` for the smoke step always names `SmokePaths` (`/web-server/alive` and `/api/identity/sign-in-methods`) at `tools/dev-cli/services/deploy-pipeline.cs:84`. `SmokePathsFor` returns `WebServerSmokePaths` (`/alive` and the same API path) when the public app name is `web-server` (`deploy-pipeline.cs:35-40`). The only caller is `SmokeContainerAppsAsync` (`deploy-smoke-runner.cs:111`), used for `aca` and `aca-neon` (`aspire-deploy.cs:49-52`). Publish mode with yarp off makes web-server the external app on those two targets (`web-server-resource.cs:30-32`, `deploy-aca.cs:17-20`, `deploy-command.cs:16-17`). The resource name is `web-server` (`service-names.cs:18`). Web-server maps liveness at `HealthEndpointPaths.Alive` (`/alive`) in `service-defaults-extensions.cs:132`. `/web-server/alive` is `IngressPaths.WebServerAlivePath`, rewritten to `/alive` only on the YARP resource (`ingress-resource.cs:377-378`). `/api/identity/sign-in-methods` is a web-server route (`get-sign-in-methods-contracts.cs:24`) and is in both arrays. `DeploySmoke.CheckAsync` prints `failed <path>` or `<status> <path>` (`deploy-smoke.cs:31-39`) before `deploy-runner.cs:182-185` prints the summary. Compose and kubernetes require yarp (`deploy-command.cs:52-53`) and call `SmokeAtAsync` with no path list, so the check and the summary both use `SmokePaths`.

That trigger is produced. A yarp-off app is a template flag, and ACA without yarp is the public-app rule in `deploy-aca.cs`. Any non-zero smoke exit prints the same summary, including a failure before the GET (no resource group, `az` failure).

The written impact does not hold as stated. The summary names one path web-server does not serve and one path it does. The lines above already name the path that was requested. The re-run command in that same sentence goes through `SmokePathsFor` again.

Mode. `DetermineMode` (`workflow-command.cs:247-256`) maps `merge` and `release` to those modes and every other non-empty `--mode`, including the documented `pr` and any typo, to `CiMode.Pr`. Unknown `--phase` and `--group` are refused (`workflow-command.cs:223-238`). After that choice, only `CiMode.Release` takes a different pipeline (`workflow-command.cs:146-156`). `Pr` and `Merge` both call `RunPrAsync`, and nothing else reads the enum. `RunPrAsync` prints `Pipeline SUCCEEDED` only after clean, build, test, and publish all return (`workflow-command.cs:305-317`). A failed step prints `Pipeline FAILED` (`workflow-command.cs:340-343`). The handler prints `Mode: {ciMode}` first (`workflow-command.cs:141-142`). `.github/workflows/workflow.yml:409-412` passes `--mode release` or no `--mode`. No caller passes a bad mode. The finding already calls this constructed, and the kind line does not.

Passing the paths that were requested into the smoke failure line is the right fix. `SmokeFailure_Should_SayTheDeploymentIsUp` currently requires `/web-server/alive` for every ACA smoke failure (`deploy-pipeline-tests.cs:67-69`). Refusing an unknown mode is a closed set `{pr, merge, release}`: the discard arm is how `pr` is accepted today.

Corrected claim:

Violation. On `aca` and `aca-neon`, when the public container app is `web-server`, smoke has already requested `/alive` and `/api/identity/sign-in-methods`, and the failure line still says to re-check `/web-server/alive` and `/api/identity/sign-in-methods`. `/web-server/alive` is the ingress rewrite. The API path is a web-server route. Compose and kubernetes are outside this case.

Trigger (produced): yarp off, `dev deploy --target aca` or `aca-neon`, smoke exit not zero.

Impact: the summary's liveness path was not probed and is not mapped on web-server. The probe lines above the summary name the path that failed. The re-run uses the web-server path list.

Fix: pass the path list `SmokeAtAsync` used into the smoke failure text. When smoke fails before a GET, name no probe path. Recurrence: the smoke-failure test for a web-server public app asserts `/alive` and drops the `/web-server/alive` assertion.

Separate constructed note: an explicit `--mode` other than `merge` or `release` becomes `CiMode.Pr` and runs `RunPrAsync`. A typo of `release` does not pack or push. `Pipeline SUCCEEDED` is printed only when that pipeline's steps all exit 0, and the banner says `Mode: Pr`. `workflow.yml` passes a real mode. Accept only `pr`, `merge`, and `release`.

ORACLE_RESULT: Done

Status: complete
