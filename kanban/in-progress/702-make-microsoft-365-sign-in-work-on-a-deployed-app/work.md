## Session

- Implementation: 01a2bc7f-10a0-7613-aa80-7250dee55d5e (2026-12-28)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-28T12:38:23Z
- Review round 1: general reviewer (claude, model claude-opus-5-6), Blocked for a fix pass (2026-12-28)
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session e0a03692-ff30-4b80-8ed8-30680b075a2c, max-turns 120, artifacts verdict.json — 2026-12-28T12:42:59Z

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

## Results

The Production AppHost reads Microsoft 365 client ID, tenant ID and public origin from configuration on all four targets. The CLI forwards AppHost user secrets to publish and deploy through the child environment, preserving environment overrides. The client secret stays a secret parameter with no published default. A configured client ID now requires a real secret, while an unconfigured app keeps sign-in off. Smoke failures report only the paths attempted, including /alive for direct web-server access.

### How to validate

- Smoke — run the three files below together with `./bin/dev test`. They use synthetic values and require no live registration or deployment.
- Expect — Compose, Kubernetes, ACA and ACA with Neon retain configured values and safe defaults. Missing and placeholder credentials with a client ID fail with the setting name. Discovery failures list no paths, a failed first probe lists only its path, and direct web-server checks omit the ingress prefix.
- `./bin/dev build` passed with 0 warnings and 0 errors.
- `./bin/dev test tests/container-apps/aspire/aspire-tests/entra-publish-tests.cs` passed all 3 tests.
- `./bin/dev test tests/tools/dev-cli-tests/aspire-deploy-preflight-given-tests.cs` passed all 17 tests.
- `./bin/dev test tests/tools/dev-cli-tests/deploy-pipeline-tests.cs` passed all 18 tests.
- `./bin/dev check-version` passed for 2.0.0-beta.49.
- `./bin/dev template-smoke` passed for the default generated app, including the generated CLI build and tests.
- `ganda repo audit --fix` passed with 49 checks, 0 failures and 5 warnings.

### Review

- Round 1 (effort 2, roster: general) reviewed 7025f55cf. Open: 1 bug (M1), 4 suggestions (M2, M3, M4, M5), 1 nit (M6). Disposition pending a fix pass. The findings are in `review/round-1/`.

## Review

- Round 1: Blocked — open M1, M2, M3, M4, M5, M6
