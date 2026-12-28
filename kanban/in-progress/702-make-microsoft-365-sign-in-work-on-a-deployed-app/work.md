## Session
- Fix pass 4 investigates PR 921 run 52310192691 under the existing goal. Both the publish filter mismatch and the Compose tenant mismatch reproduced locally with the combined suites.
- Fix pass 3 addresses M7 and M8 under the goal and checklist below.

- Fix pass 2 (2026-12-28) addresses M1 through M6 under the existing goal and checklist.
- Implementation: 01a2bc7f-10a0-7613-aa80-7250dee55d5e (2026-12-28)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T12:38:23Z
- Review round 1: general reviewer (claude, model claude-opus-5-6), Blocked for a fix pass (2026-12-28)
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session e0a03692-ff30-4b80-8ed8-30680b075a2c, max-turns 120, artifacts verdict.json — 2026-12-28T12:42:59Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T13:35:16Z
- Implement oracle: implement-fix-3 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T13:56:37Z
- Implement oracle: implement-fix-4 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-28T14:45:37Z

## Goal (implementer restatement)

Make Microsoft 365 sign-in work on a deployed app

- Start by reproducing each finding with a failing test. If one does not reproduce, record why and change nothing for it.
- The client id, tenant id and public origin come from configuration on every deploy target. `ingress-resource.cs` already reads its port this way.
- The client secret reaches every target, as a secret. It is never printed.
- A client id with the placeholder secret stops the deployment with a message that names the missing setting.
- An app that sets none of this deploys as before, with Microsoft 365 off.
- The health check message names the addresses that were tried. If the check failed before any request, it names none.

- Reproduce each finding and record the result.
- Test the published values for each target, with and without the settings.
- Test the refusal for a client id without a real secret.
- Correct `SmokeFailure_Should_SayTheDeploymentIsUp`, which expects the wrong address for an app without the ingress.
- Run `dev template-smoke`.
- `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

- 675 will define one public origin for sign-in and provisioning. Only read the existing setting here, and do not add another one.
- Use synthetic values in tests. Do not change a real registration or deployment.

## Reproduction

Ran the three changed files together with `./bin/dev test` before changing production code. Four assertions failed. RR-dev-cli-02 published an empty client id instead of example-client, accepted an absent secret with a client id, and omitted the synthetic secret on the shared non-Azure copy path. The unconfigured model passed. RR-dev-cli-09 reported /web-server/alive even with no requests supplied to the summary. The smoke loop also returns immediately on the first terminal failure.

The fix pass reproduced M1 before the AppHost change. `./bin/dev test tests/container-apps/aspire/aspire-tests/entra-publish-tests.cs` failed in FilesOnlyPublish_Should_AllowClientIdWithoutSecret with InvalidOperationException naming Parameters:entra-client-secret.

## Results

The Production AppHost reads Microsoft 365 client ID, tenant ID and public origin from configuration on all four targets. The four Entra parameters ignore stale Aspire deployment state so a previous publish cannot override current settings. The CLI forwards AppHost user secrets to publish and deploy through the child environment, preserving environment overrides. The client secret stays a secret parameter with no published default. Files-only publish accepts a configured client ID without credentials. `dev deploy` checks for a real secret before confirmation and keeps sign-in off by default. If AppHost user secrets cannot be read, deployment stops when the client ID or its required secret remains unresolved. The generated release job accepts optional ENTRA_* settings separately from its Azure deployment identity. Smoke failures report only the paths attempted, including /alive for direct web-server access.

### How to validate

#### CI fix pass 4

- Smoke — run the two files below together, then the combined Aspire publish group. PR 921 run 52310192691 failed because the Entra class matched the target-only filter and Aspire loaded saved defaults after explicit settings. Both failures reproduced locally before the fix.
- Expect — the filter selects exactly four target suites. The cross-target tests load a synthetic previous deployment in a temporary Aspire home and verify the current settings, defaults and secret behavior on every target. Aspire 17 loads deployment state through a JSON stream. Recheck that provider when upgrading Aspire.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test --no-build` ran the following two project files together. Neither is a standalone JARIBU_MULTI runfile.
- `tests/container-apps/aspire/aspire-tests/entra-publish-tests.cs` passed all 3 tests.
- `tests/tools/dev-cli-tests/aspire-publish-targets-tests.cs` passed all 4 tests.
- `./bin/dev test --no-build --project aspire-tests --filter-class Publish` passed all 50 tests.
- `ganda repo audit --fix` passed with 49 checks, 0 failures and 5 warnings.

#### Fix pass 3

- Smoke — run `./bin/dev test tests/tools/dev-cli-tests/aspire-deploy-preflight-given-tests.cs` for M7. The project test uses synthetic values and simulates a timed-out read with partial output.
- Expect — an unresolved client ID and a configured client ID without a real secret both report unreadable secrets. The refusal names the environment setting and omits the credential. A configured client ID with an environment secret still passes.

- `dotnet run --file tools/dev-cli/dev.cs -- self-install` passed.
- `./bin/dev build` passed with 0 errors and 0 warnings.
- `./bin/dev test tests/tools/dev-cli-tests/aspire-deploy-preflight-given-tests.cs` passed all 18 tests through the dev-cli-tests project. This file has no standalone JARIBU_MULTI guard.
- `ganda repo audit --fix` passed with 49 checks, 0 failures and 5 warnings.

#### Earlier passes

- Smoke — run the five fix-pass files below together with `./bin/dev test`. They use synthetic values and require no live registration or deployment.
- Expect — Compose, Kubernetes, ACA and ACA with Neon retain configured values and safe defaults. A client ID alone permits files-only publish. Missing and placeholder credentials fail deploy preflight with the setting name and setup command. The workflow rejects a secret sourced from variables or a missing export guard. Discovery failures list no paths, a failed first probe lists only its path, and direct web-server checks omit the ingress prefix.
- Fix pass M1–M6 used `dotnet run --file tools/dev-cli/dev.cs -- self-install`. After correcting two TWA0023 identifiers, installation passed.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- The following five files ran in one `./bin/dev test` invocation. All 49 tests passed across seven classes.
- `./bin/dev test tests/container-apps/aspire/aspire-tests/entra-publish-tests.cs` passed all 3 tests.
- `./bin/dev test tests/tools/dev-cli-tests/aspire-deploy-preflight-given-tests.cs` passed all 18 tests.
- `./bin/dev test tests/tools/dev-cli-tests/deploy-operate-app-host-agreement-given-tests.cs` passed all 3 tests.
- `./bin/dev test tests/tools/dev-cli-tests/app-ci-workflow-shape-tests.cs` passed all 22 tests.
- `./bin/dev test tests/tools/dev-cli-tests/aspire-deploy-release-only-given-tests.cs` passed all 3 tests.
- Original implementation only, unchanged in this fix pass, `./bin/dev test tests/tools/dev-cli-tests/deploy-pipeline-tests.cs` passed all 18 tests.
- `./bin/dev check-version` passed for 2.0.0-beta.49.
- `./bin/dev lint-skills` passed 17 skills and two eval specs with pinned vally 0.19.0 from the installed Node 26.15.0 bin directory. The active Node shim lacked vally.
- `./bin/dev template-smoke --variant SmokeNoWeb` passed, including the generated CLI build and tests. The generated project omitted entra-publish-tests.cs.
- `./bin/dev template-smoke` passed for the default generated app, including the generated CLI build and tests.
- `ganda repo audit --fix` passed with 49 checks, 0 failures and 5 warnings.

### Review

- Round 1 (effort 2, roster: general) reviewed 7025f55cf. Open: 1 bug (M1), 4 suggestions (M2, M3, M4, M5), 1 nit (M6). Fix pass 2 addressed M1–M6 in deployment preflight, release workflow mappings, parameter agreement tests, template exclusions and deployment documentation. The findings are in `review/round-1/`.
- Round 2 (effort 2, roster: general) reviewed the fix delta at 0209f5c0f. Fixed: M1 to M6. Open: 1 bug (M7, unreadable user secrets turn sign-in off without a message) and 1 nit (M8, stale Design text in `deploy-runner.cs`). Fix pass 3 shares the probe result across preflight checks, omits potentially sensitive command output from errors and corrects the Design region to locate validation before deploy confirmation.
- Round 3 (effort 2, roster: general) reviewed the fix delta at e4c175872. Fixed: M7 and M8. New: 1 nit (M9), `wontfix` as a constructed trigger. When user secrets cannot be read but the client ID and secret both resolve elsewhere, a tenant ID or public origin kept only in user secrets is dropped without a message. No org repo is known to have that mix.
- Round 4 (effort 2, roster: general) reviewed the CI fix delta at 319b88e34 (product commit 7256a65f0). No new findings. The class rename and the saved-state exclusion address every test that failed in run 52310192691. M9 stays `wontfix`.
- Final counts: bug 2 fixed, suggestion 4 fixed, nit 2 fixed and 1 wontfix, 0 open. Disposition: accepted-exceptions (M9). The framework is `review/review-framework.md` and the last merged findings are in `review/round-4/merged.md`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
- Round 2: Blocked — open M7, M8
- Round 3: Done
- Round 4: Done
