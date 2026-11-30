# Round 4 — general
**Date:** 2026-11-30
**Scope reviewed:** delta from round 3 head a6629060c to branch head ebe358516: c6ab396a1 (CI fix), d8d66ac60 (audit fixes), and kitchen commits 2c578891c, 86f278b97, 9f5702e19, ebe358516. Prior findings M1–M5 re-checked against that delta.

## Summary

PR #726 failed `ci (integration)` on one test: `SignOutState_.SignOut_Should_.ClearFourStates_And_SubmitBrowserSignOut` still found the seeded profile. Round 1 fix M3 added a `NavigationPromptGate` constructor dependency to `ProfileState.SignOutActionSet.Handler`. The in-proc `SignOutSpa` host in `sign-out-state-tests.cs` builds its own `ServiceCollection` and did not register that gate. Handler activation threw inside the pipeline, and `StateTransactionBehavior` restored the pre-action `ProfileState`.

The fix c6ab396a1 adds `services.AddScoped<NavigationPromptGate>()` to that host and a Design note saying why. This matches the product registration (`source/container-apps/web/projects/web-spa/program.cs:256`) and `static-render-host.cs:65`. It does not weaken the test: no assertion, input, or expected value changed, and the handler body is unchanged. A host with no shell lock never notes a prompt, so `WaitUntilQuietAsync` returns at once (`navigation-prompt-gate.cs` Design region), which is the right behavior for this headless host.

Only two test files send `SignOutActionSet.Action`: `sign-out-state-tests.cs` (fixed here) and `profile-sign-out-dirty-tests.cs`, which already resolved the gate. No other in-proc host is left without it.

d8d66ac60 is `ganda repo audit --fix` output in `Directory.Packages.props` (Nuru 4.0.0-beta.19, Amuru 3.0.0-beta.12, Foundation, Identity, and 402 2.0.0-beta.34, Multiavatar 1.0.0-beta.16, Jaribu 1.0.0-beta.20). These are the same pins `master` already carries (25700520f, which also raised `<Version>` to 2.0.0-beta.34). On this branch alone the platform pins are ahead of `source/Directory.Build.props` `<Version>` 2.0.0-beta.33. The merge with master makes them agree. Audit fixes are the baseline, so this is noted and is not a finding.

The recorded gates cover the change: `./bin/dev build` 0 warnings, 0 errors; `sign-out-state-tests.cs` 2 passed; `profile-sign-out-dirty-tests.cs` 2 passed; `ganda repo audit` 44 passed. CI runs on the push before the host merges.

## Issues

None.

Prior findings M1–M5 stay fixed. The delta touches none of the files they named except `task.md`, and the restored M5 runs are still in `### How to validate`.

No gate re-run and no targeted command.
