# Resolve whether Architecture ships verify-samples and check-version or Ganda exempts apps publishing no packages, then remove task 658 import workarounds

## Description

Generated Architecture apps have no NuGet release workflow and ship no compilable root samples. Keep those apps' normal CLI command set. Ganda task 915, merged in [PR #950](https://github.com/TimeWarpEngineering/timewarp-ganda/pull/950), added independent audit settings for those command requirements. Use the settings in generated apps and remove the temporary CLI changes from task 658's factory import smoke.

## Checklist

- [ ] Emit `dev-cli-capabilities.require-check-version = false` and `dev-cli-capabilities.require-verify-samples = false` under `[ganda.audit]` in the generated app's root `.editorconfig`. Document each reason with task 661 beside its key. Keep the Architecture monorepo's CLI checks and every other capability requirement, executable probe, JSON check, and description check enforced.
- [ ] Remove the endpoint copy, the MSBuild exclusion edit, and the dependent `dev verify-samples` invocation from `documentation/developer/guides/factory-smoke.sh`. Keep the factory overlay reproduction, supported staged import, and reviewed suppression-policy handling. Update the release guide and any affected smoke expectations.
- [ ] Verify with a Ganda build containing task 915. Ensure that the local proof and any CI lane that exercises these settings use compatible Ganda. Keep the full factory smoke running through the normal generated CLI and the standard Ganda audit.
- [ ] Run the full factory import smoke in one invocation with all five features. Verify the stock app has only the two intended exemptions, the monorepo has neither, and the app passes without either CLI patch. In a disposable negative control, remove an exemption and confirm audit reports its missing command. Also confirm an unrelated required command still gates audit. Record commands and results.

## Session

- Created: 1778868 (2026-12-23)

## Notes

Ganda 915 defaults every `require-<verb>` setting to true. The previously installed Ganda beta.40 at commit `964324796` predates support. The separate Ganda release remains governed by the Ganda repo. Task 658's successful smoke and evidence are in its Done kitchen.
