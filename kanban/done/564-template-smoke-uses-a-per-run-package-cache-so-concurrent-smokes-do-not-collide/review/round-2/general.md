# Round 2 — general
**Date:** 2026-12-05
**Scope reviewed:** branch `task/564-template-smoke-uses-a-per-run-package-cache-so` vs merge-base `c0f886cd` (master). Re-review of the post-round-1 product delta (`9a5ee0d40..HEAD`): `Directory.Packages.props` (TimeWarp.Nuru and TimeWarp.Nuru.DevCli 4.0.0-beta.19 → 4.0.0-beta.20) and the member renames in `tools/dev-cli/endpoints/workflow-template-packages.cs`, `workflow-template-release.cs`, and `workflow-template-repository.cs`. Smoke isolation files were not changed after round 1. Goal restatement checked against the original requirements.

## Summary

Round 1 raised no findings. The smoke still packs, then sets `NUGET_PACKAGES` to `artifacts/template-smoke/nuget-packages` and `NUGET_FALLBACK_PACKAGES` to the previous user cache for the rest of the process, so restore, build, the generated dev CLI, and the test runs inherit that folder. `dotnet new` adds a per-run `DOTNET_CLI_HOME`. The run deletes `2.0.0-smoke` from the user cache at the start and from the run folder at the start and in `finally`. CI no longer has the evict step and caches both folders. That code is unchanged since round 1, and the recorded concurrent smoke still covers it.

The new delta is the audit package bump and a straight rename onto the beta.20 members. Each call site matches the package content: `PackagesArtifactOutcome.PackagesArtifactStatus` and `RunArtifact`, `RepoConfig.AttestationConfig` and `PullRequestBuildConfig` (JSON names stay `Attestation` and `PullRequestBuild`), `AttestationConfigResolver.DefaultPrAttestationMode` and `DefaultReleaseAttestationMode`, `AttestationVerifyOutcome.AttestationVerificationStatus`, and `CheckVersionAbort.FormatAbortReason(LastCheckVersionOutcome, GitHubPackageFeedUnreadableException)`. No old member names remain under `tools/`. Recorded results for this delta are self-install, `./bin/dev build`, the two template-smoke test files (4 of 4), and CI `classify` on run 47493851804. The goal restatement matches the original task. No misread.

## Issues

None.
