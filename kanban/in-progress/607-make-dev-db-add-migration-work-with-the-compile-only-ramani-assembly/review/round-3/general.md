# Round 3 — general
**Date:** 2026-12-12
**Scope reviewed:** fix delta since round 2. That is commit 25e91da37, the `ci (fast)` fix for PR #809: `tests/tools/dev-cli-tests/domain-model-runtime-assets-tests.cs` and `tests/tools/dev-cli-tests/global-usings.cs`, plus the updated `## Results`, `## Parked`, and resume note in `task.md`. I also reread the whole branch product diff against `master` at effort 2. HEAD af6d5259f.

## Summary

CI's `ci (fast)` failed because `WebServer_Should_PublishNoRamaniAssembly` ran web-server `ComputeResolvedFilesToPublishList` in MSBuild's default Debug configuration. That target reads the referenced projects' static-web-asset manifests under `obj/Debug/`, and CI builds Release only. The fix passes `-p:Configuration=<test assembly AssemblyConfiguration>` to the probe. The value comes from `AssemblyConfigurationAttribute` on the test assembly. The SDK generates that attribute from `$(Configuration)`, and no `GenerateAssembly*` override exists in `dev-cli-tests.csproj` or the root `Directory.Build.props`. So the probe evaluates the same configuration that `dev build` produced and the test run reads. `System.Reflection` was added to the test global usings for `GetCustomAttribute`. The test Design region explains the configuration choice. The other two probes (`ResolvePackageAssets` and the `RamaniDesignTimeAssembly` evaluation-only `-getItem`) do not read static-web-asset manifests, so they correctly stay without a configuration.

`## Results` records the fix-pass build (0 warnings), a failing diagnostic run before the fix (Debug manifests hidden, exit 1 with the CI error), and the passing run after the fix with those manifests hidden (Release, 221 items, no Ramani). That matches a Release-only tree, but it is not the clean-clone check the resume note suggested. CI on the pushed branch is the final proof, and the host merge gate waits for it. `gh pr checks 809` reported no checks for the branch yet when I read it.

The rest of the branch diff (the design-time copy in web-infrastructure, the web-server publish backstop, the comments, and the Design regions) is the same as rounds 1 and 2 reviewed. M1 and M2 stay fixed. The goal restatement matches the task. Its added publish-list and Release-only acceptance lines follow from the task's "no change to runtime behavior" requirement and the CI failure, so this is not a misread. No new defects.

Targeted command: `gh pr checks 809` (read-only) checked whether CI had already run on the fix. It reported "no checks reported" for the branch. No build, test, or audit was run.

## Issues

<!-- None. Round 1 M1 and M2 re-verified as fixed; no new findings on the CI fix delta. -->
