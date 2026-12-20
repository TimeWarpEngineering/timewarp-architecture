## Session

- 2026-12-20. Filed the template-defaults work from Flow 266.
- 2026-12-20. Implemented and validated Stage 1 in the task 641 claim.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-20T14:23:23Z
- Review round 1: reviewer claude (Opus 5.5), effort 1, roster general, head fdbe92331f8e96e3961f7adf53b44487bd3fe7d6. One open suggestion (M1, readme.md generated-app config path); fix pass requested — 2026-12-20
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 1d593c1f-e2e1-4c59-a3df-690225219a4d, max-turns 80, artifacts verdict.json — 2026-12-20T14:25:16Z

- 2026-12-20. Addressed M1 by correcting the generated app settings path in the NuGet readme.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-20T14:29:45Z

## Goal (implementer restatement)

Ship the Stage 1 template defaults from the [Flow 266 rollout](https://github.com/TimeWarpEngineering/timewarp-flow/blob/master/kanban/done/266-roll-out-tools-conventions-after-the-nuru-pilot/report/rollout.md). Generated apps should get DevCli configuration in `.tools/timewarp/dev-cli/dev.jsonc` while existing repositories continue to read legacy `.timewarp/dev.jsonc`.
- Raise the `TimeWarp.Nuru.DevCli` pin in `Directory.Packages.props` to 4.0.0-beta.26 or later. Reuse the wave upgrade if it has already landed. Verify the resolved package in the template repository and generated app.
- Update the Architecture template project to pack the DevCli config into `.tools/timewarp/dev-cli/dev.jsonc`. Keep Architecture's own config available at its current path for this stage. Verify generation emits the canonical config without a duplicate legacy copy.
- Update the template-repository workflow's config discovery and path classification, including `BuildConfigFile`, `workflow-path-classes`, the corresponding tests, and the template smoke manifest. Prefer the canonical path and preserve legacy discovery and existing failure behavior. Classify both paths while the legacy checkout and existing generated apps are supported.
- Add `.tools/**` to the generated app workflow push filter and retain `.timewarp/**` for existing workflows. Test that a canonical config edit triggers the intended build and that a generated app can run DevCli using only the canonical file.
- Verify template package contents, generation, DevCli smoke and classifier tests. Record the package or commit downstream users should use and any template propagation instructions.
This task covers TimeWarp-owned template and DevCli inputs. Keep Git hooks, platform discovery paths, and Architecture's own audit baselines in place. Architecture's source-tree relocation follows in Stage 3. Crunchit follows the template workflow change and also needs its own compatible DevCli pin and push filter. Flow's Stage 2 Ganda-only migrations do not require this template task.

## Review

- Round 1: Blocked — open M1
- Round 2: Done
## Notes

- Kept TimeWarp.Nuru and TimeWarp.Nuru.DevCli together on 4.0.0-beta.26. The package locator checks vendor, pilot and legacy files in order. Both workflow readers retain their missing-file defaults and error handling.
- For new apps use TimeWarp.Architecture 2.0.0-beta.43 built from this branch or a later release containing task 641. The smoke package was local. No release was cut.
- Existing apps including Crunchit should update the DevCli pin first, carry both push globs into .github/workflows/workflow.yml, then move their own config to .tools/timewarp/dev-cli/dev.jsonc while preserving app-specific settings. Installing the template does not update an existing checkout. Architecture retains .timewarp/dev.jsonc until Stage 3.

## Results

Generated apps now receive a single DevCli config at `.tools/timewarp/dev-cli/dev.jsonc`. The pack takes it from Architecture’s existing legacy file. The workflow uses DevCli’s config locator for CI and attestation, and changes at either supported path trigger template smoke and match the generated workflow’s push filter.

### How to validate

Smoke the default template and run the classifier against a change confined to the vendor config. Expect one config in the package and generated app, a working generated CLI, and CI plus template smoke for the config edit.

- `./bin/dev build` passed with zero warnings and errors. The M1 documentation fix passed with the same result.
- `./bin/dev test tests/tools/dev-cli-tests/{workflow-path-classes,app-ci-workflow-shape,template-smoke-dev-cli}-tests.cs` passed all 11 groups in one invocation.
  - workflow-path-classes-tests.cs passed all seven groups.
  - app-ci-workflow-shape-tests.cs passed all three groups.
  - template-smoke-dev-cli-tests.cs passed the command listing group.
- `./bin/dev check-version` passed for 2.0.0-beta.43.
- `bin/dev workflow --phase classify --attestation off` in an isolated Git fixture selected ci=true, template=true and all legs for a vendor-config-only PR. A skills-only push built with a vendor buildPaths override and with malformed vendor JSON, then skipped CI with only the legacy config.
- `unzip -Z1` and generated tree inspection found only the vendor dev.jsonc in the template package, Contoso.Shop and SmokeDefault. The repository and SmokeDefault runfile project.assets.json files both resolve TimeWarp.Nuru.DevCli/4.0.0-beta.26.
- `./bin/dev template-smoke` passed default generation, generated CLI capabilities and build, standalone tests and Jaribu aggregation. The fresh Git fixture logged metadata warnings before its first commit.
- `ganda repo audit --fix` passed 47 checks with zero failures and warnings. The M1 fix passed all 47 again with no warnings.
- M1. Compared the DevCli settings path in readme.md with the template project’s PackagePath and source filename. They agree. No test files changed or were requested for this documentation fix.

### Review disposition

- Rounds: 2. Effort 1, roster general (reviewer-claude, claude-opus-5-5).
- Final counts: bug 0, suggestion 1 fixed (M1), nit 0. Open 0, wontfix 0.
- Disposition: clean.
- Paths: `review/review-framework.md`, `review/round-1/`, `review/round-2/` (host-written from the round-2 answer).
