# RR-template-05 by grok-4.7 (reviewer-grok)

I'll judge only RR-template-05 against the review standard, the finding's evidence, and the cited code.

The finding is an opportunity about the generated app's deploy job. I'll read that workflow and the deploy path it calls.

The deploy job is in the generated-app workflow. I'll check whether `dev deploy` or the release path already requires a green CI run.

RR-template-05 Revise
The deploy job never reads a CI result. In `.github/app-workflows/workflow.yml` the job starts at line 210. Its `if` at line 222 is `github.event_name == 'release' || (github.event_name == 'workflow_dispatch' && inputs.deploy)`, and it has no `needs`. The steps are checkout, setup-ci, `azure/login` at line 242, and `dev deploy --target $env:DEPLOY_TARGET --yes --no-browser` at line 278. `classify` (line 91) and `ci` (line 169) both require `github.event_name != 'release' && !inputs.deploy`, so a release run skips them. `DeployRunner` (`tools/dev-cli/services/deploy-runner.cs`, Design, lines 6–18) has no Actions lookup. With PostgreSQL present it runs `dev deploy migrate --yes` after `aspire deploy`. Without PostgreSQL it skips migrate.

This repository's release path does check the commit. `WorkflowTemplateRelease.TagGateAsync` (`tools/dev-cli/endpoints/workflow-template-release.cs:167-171`) refuses a HEAD that is not an ancestor of `origin/master`. `LocateRunsAsync` (`:183-211`) refuses when no successful non-pull-request `workflow.yml` run exists at that commit. That file is template-only, and an app's release mode is refused.

The release half of the trigger holds. `on.release.types` is `[published]` (lines 64–65). Publishing a release deploys the tagged commit with no read of its `ci` conclusion: a failed push run and a commit the push path filter never started both deploy. Lines 62–63 assume the pull request already passed. Task 529 leaves Production reviewers optional, and lines 217–218 match that. That is the only gate written on the release path.

The dispatch half is a specified bypass. Task 529 requires `workflow_dispatch` with `deploy` on to deploy the chosen ref and to run no CI jobs in that run. `AppCiWorkflowShape.DeployJobErrors` (`tools/dev-cli/services/template-smoke/app-ci-workflow-shape.cs:151-158` and `:174-178`) fails the build unless the deploy `if` contains that clause and unless `classify` and `ci` contain the skip. The input at lines 70–72 is "Deploy this ref to Azure instead of running CI". `inputs.deploy` is already the explicit bypass. A check before every Azure login, plus a new emergency flag, would change that path. The lookup belongs on the release event only. A same-run `needs: [ci]` cannot do it: on a release, `ci` is skipped, and the shape check requires that skip.

Corrected claim: Opportunity. A published release deploys its commit with no check that `ci` succeeded. Location: `.github/app-workflows/workflow.yml:210-279`. Trigger: produced, by publishing a release of a commit whose `ci` run failed or never ran. Impact: that run executes `dev deploy --yes`, which publishes, deploys, and migrates when PostgreSQL is present. The release path's only written gate is an optional Production reviewer rule. Fix: on `github.event_name == 'release'` only, before `azure/login`, require a successful non-pull-request `ci` run for `github.sha`. The push `ci` job already succeeds when the green key skips `ci-group`. Leave `workflow_dispatch` with `deploy` set as the bypass. Recurrence: extend `AppCiWorkflowShape.DeployJobErrors` so the release branch contains that lookup, while `classify` and `ci` still skip on a deploy run.
ORACLE_RESULT: Done

Status: complete
