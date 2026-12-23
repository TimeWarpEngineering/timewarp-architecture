## Goal (implementer restatement)

Generated Architecture apps have no NuGet release workflow and ship no compilable root samples. Keep those apps' normal CLI command set. Ganda task 915, merged in [PR #950](https://github.com/TimeWarpEngineering/timewarp-ganda/pull/950), added independent audit settings for those command requirements. Use the settings in generated apps and remove the temporary CLI changes from task 658's factory import smoke.
- Emit `dev-cli-capabilities.require-check-version = false` and `dev-cli-capabilities.require-verify-samples = false` under `[ganda.audit]` in the generated app's root `.editorconfig`. Document each reason with task 661 beside its key. Keep the Architecture monorepo's CLI checks and every other capability requirement, executable probe, JSON check, and description check enforced.
- Remove the endpoint copy, the MSBuild exclusion edit, and the dependent `dev verify-samples` invocation from `documentation/developer/guides/factory-smoke.sh`. Keep the factory overlay reproduction, supported staged import, and reviewed suppression-policy handling. Update the release guide and any affected smoke expectations.
- Verify with a Ganda build containing task 915. Ensure that the local proof and any CI lane that exercises these settings use compatible Ganda. Keep the full factory smoke running through the normal generated CLI and the standard Ganda audit.
- Run the full factory import smoke in one invocation with all five features. Verify the stock app has only the two intended exemptions, the monorepo has neither, and the app passes without either CLI patch. In a disposable negative control, remove an exemption and confirm audit reports its missing command. Also confirm an unrelated required command still gates audit. Record commands and results.

## Session

- 2026-12-23. Implementing task 661 in the claimed worktree.
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-23T14:05:56Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 968861af-7b31-414e-9de8-cc4c0afd50ac, max-turns 80, artifacts verdict.json — 2026-12-23T14:07:46Z

## Review

- Round 1: Done

## Notes

- The installed beta.40 at 964324796 predates task 915. I used a private build in ignored artifacts without replacing the installed Ganda. Neither the repository nor generated app workflow runs the factory script or a Ganda capability audit. No CI installation needed changing.
- To reproduce, clone https://github.com/TimeWarpEngineering/timewarp-ganda.git at 8cc46e5e86ee7eccd2b48229f5cf77891bda6019 into `artifacts/661/ganda`. From that clone run `dotnet publish source/ganda-repo -c Release -p:PublishAot=false -o ../proof` and `dotnet publish source/ganda-launcher -c Release -p:PublishAot=false -p:GandaFlavour=r2r -o ../proof`. From Architecture, `artifacts/661/proof/ganda --version --verbose` confirmed 8cc46e5 for both binaries.
- The first smoke reached a clean final consumer audit but the control used --checks, which requires --fix. Switched the controls to full read-only audits and restarted from packing.

- The second smoke exposed an extra dev-audit failure in the clean control. Limited JSON filtering to --capabilities and required exactly one failure in each control.

## Results

Generated apps keep their normal CLI. The template pack adds two documented Ganda exemptions to the app's root .editorconfig because apps have no NuGet release workflow or compilable root samples. Architecture keeps every command requirement. The factory smoke replaces the scaffold CLI as a unit, imports reviewed suppression counts, and exercises the stock CLI without copying an endpoint or editing MSBuild. Two negative controls check that command enforcement still works.

### How to validate

- Smoke with `./bin/dev build`. Passed with zero errors and warnings.
- Smoke with `bash -n documentation/developer/guides/factory-smoke.sh`. Passed. No Jaribu file changed. The Bash smoke exercises the template pack directly.
- From the claim root with the compatible build, run `PATH="$PWD/artifacts/661/proof:$PATH" bash documentation/developer/guides/factory-smoke.sh`. Expect the naive overlay to fail with CA1515 or TWA0053 and the staged import to finish with `Factory import smoke passed`. The script includes `./bin/dev template-smoke --variant SmokeDefault` and enables api, grpc, web, yarp and postgres together.
- Generated `create-role-tests.cs` passed 6/6.
- Generated `get-weather-forecasts-tests.cs` passed 5/5.
- Generated `hello-tests.cs` passed 4/4.
- Generated web, API and common Jaribu suites passed 695/695, 14/14 and 18/18 respectively.
- The final single invocation exited 0 with `Factory import smoke passed`. Compared the generated .editorconfig with the root file. Only the two task 661 keys and reasons were added under [ganda.audit]. The root had neither. The scaffold failed with CA1515 and TWA0053 as expected. The staged import preserved the board and Git config.
- Consumer `ganda repo audit --fix` and `ganda repo audit` each passed 43 checks without warnings. The generated CLI self-installed and built with zero warnings and errors.
- Consumer `./bin/dev test source/container-apps/api/features/weather-forecast/get-weather-forecasts/get-weather-forecasts-tests.cs` passed.
- Removing require-check-version and running `ganda repo audit` produced 42 passes and one dev-cli-capabilities failure naming check-version. Restoring the setting and filtering clean from the real --capabilities response produced 42 passes and one failure naming clean. Both exited nonzero as expected.
- Repository `PATH="$PWD/artifacts/661/proof:$PATH" ganda repo audit --fix` exited 0 with 45 passed, zero failures and one kanban-landed warning for the separate live task 663.

### Review

- Round 1, effort 1, roster general (claude-opus-5-6). Reviewed 600fbc43afa52144dc562ac37912520f5a89ee2a.
- Findings: 0 bug, 0 suggestion, 0 nit. Disposition: clean.
- Files: `review/review-framework.md`, `review/round-1/merged.md`.
