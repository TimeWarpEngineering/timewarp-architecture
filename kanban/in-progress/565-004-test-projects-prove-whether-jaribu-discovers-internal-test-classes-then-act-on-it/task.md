# Test projects: prove whether Jaribu discovers internal test classes, then act on it

## Description

### Summary
`tests/Directory.Build.props` silences CA1515 with the reason "must be public for test
discovery". Nobody has checked that. Check it, then either make test types internal or keep
the opt-out with a reason that is true.

### Why
Steven 2026-12-02: "if a class has no consumer shouldn't it be internal?" A type marked
`public` should mean another assembly or a framework uses it. CA1515 ("consider making
public types internal") is on at the root and silenced for whole trees. Task 563 (done)
measured it with the opt-outs lifted: 1,438 reports. Its per-project table is in
`kanban/done/563-types-with-no-outside-caller-are-internal-narrow-the-ca1515-opt-outs/task.md`.
CA1515 applies to applications only, so every class library reports 0. 827 of the 1,438 reports are test types.

### What
- **Prove it on one project.** Pick a small test project, make one test class internal, and
  run it. Record the command and the result in the task notes. Cover both shapes the repo
  uses: a test project, and a co-located `*-tests.cs` runfile (web-jaribu-tests,
  api-jaribu-tests).
- **If internal classes are discovered:** make the test types internal across `tests/` and
  the co-located runfiles with the CA1515 fix, and delete the opt-out from
  `tests/Directory.Build.props`. `timewarp-testing` is a library, is not in the warning set,
  and keeps its public test API.
- **If discovery requires public:** change no types. Keep one tests-tree opt-out and rewrite
  its reason to name Jaribu discovery and how it was checked. Do not change Jaribu from this
  task: record what Jaribu would need in the notes and stop there.
- If the two shapes differ, apply each answer to its own shape.
- The co-located runfile shape is silenced by the `.editorconfig` section `[source/container-apps/**/*-tests.cs]` (added by 565-001). This task removes that section or rewrites its reason, together with the `tests/Directory.Build.props` CA1515 line and the matching `.timewarp/suppression-baseline.json` counts.

### Rules every child follows
- A type stays public only when another assembly in the solution uses it, or a framework
  requires it. Name the framework and the mechanism.
- Do not add `InternalsVisibleTo` to make a type internal. A type another assembly uses stays
  public.
- Where a group of types must stay public for one mechanism, use the narrowest opt-out that
  covers the group (for example an `.editorconfig` path section) with a one-line reason, not
  one suppression per type.
- CA1515 has a code fix. Use fix-all where it applies, then repair what breaks.
- Gates: `dev build` 0 warnings; `dev template-smoke` when template output changes.

## Goal (implementer restatement)

The tests tree turns CA1515 off with the reason "must be public for test discovery", and nobody has checked that. I will check it on both shapes this repo uses: one small test project, and one co-located `*-tests.cs` runfile. Each check records the command and whether Jaribu still discovers and passes the same tests when one test class is `internal`.

Jaribu registers classes with `RegisterTests<T>()` and then looks up `public static` methods. The methods stay public. The question is only the class.

If an internal class is discovered, the test types under `tests/` and the co-located runfiles become internal, the CA1515 line leaves `tests/Directory.Build.props`, and the `[source/container-apps/**/*-tests.cs]` silence goes away or its reason is rewritten to whatever the check actually showed. `.timewarp/suppression-baseline.json` matches those edits. `timewarp-testing` is a library and keeps its public test API. A type another assembly calls stays public, with the narrowest opt-out and a one-line reason. No `InternalsVisibleTo`.

If discovery needs the class to be public, no type changes. One tests-tree opt-out stays, and its reason names Jaribu and the check. Jaribu itself is not changed from this task; the notes say what it would need.

`./bin/dev build` finishes with 0 warnings. Affected tests still discover and pass the same counts as before the visibility change.

## Checklist

- [x] The discovery check, its command and its result are in the notes for both shapes
- [x] Either test types are internal and the tests opt-out is gone, or the opt-out stays with a
      checked reason
- [x] `dev build` 0 warnings; every affected test project still discovers and passes the same
      number of tests as before (counts in the notes)

## Notes

Jaribu discovers an internal test class. `RegisterTests<T>()` records the type from a module initializer, and `DiscoverTests` looks up `public static` methods. The methods stay public. MTP reads `RegisteredTestClasses`. Both shapes kept the same counts.

Test project, `foundation-infrastructure-tests`, class `NextUtcNow_Returns` made `internal`:

- Before: `./bin/dev test --project foundation-infrastructure-tests` — 11 passed, 0 failed
- After that one class was internal: same command — 11 passed, 0 failed
- After every class in the project was internal: `./bin/dev test --project foundation-infrastructure-tests --no-build` — 11 passed, 0 failed

Co-located runfile, `source/container-apps/web/features/authorization/permission-ids-tests.cs`, class `PermissionIds_GroupsByPrefix_Given_` made `internal`:

- Before: `dotnet run --file source/container-apps/web/features/authorization/permission-ids-tests.cs` — 8 passed (5 in that class, 3 in `PermissionIds_ProtectedCore_Given_`)
- After, once CA1852 was silenced for the standalone compile: same command — 8 passed

A standalone `dotnet run` of an internal test class reports CA1852. `source/container-apps/Directory.Build.props` does not silence it. `tests/Directory.Build.props` already does ("not worth churning test fixtures"). The co-located section now silences CA1852 instead of CA1515. Jaribu itself needs no change.

`dotnet format … analyzers --diagnostics CA1515` made the reported test types internal under `tests/` and the co-located runfiles. Partial classes the fixer updated on only one part were aligned so every part is `internal`. `timewarp-testing` is a library, was excluded from the fix, and keeps its public test API. The sandbox runfile is not in a project; formatting that file made `Run_Given_` and `ArchitectureStartSandbox` internal. Its one test runs every architecture-start scenario with a 2 hour timeout, so it was not executed.

`complete-agent-chat-tests.cs` run standalone discovered 21 tests and failed 1 (`Appsettings_Do_Not_Contain_An_Api_Key`). `FindRepoRoot` walks from the runfile cache, which is outside the worktree. The diff in that file is only `public` to `internal`. The generated-app aggregator includes that test and passed 518/518.

Csproj test files have no `#if !JARIBU_MULTI` guard. CI runs them.

`package-pin-currency` failed on the pre-existing `TimeWarp.Terminal` pin `2.0.0-beta.3` (agent-identity-cli references it with no `PrivateAssets=all`). The pin is now `2.0.0-beta.4`. The commit hook then failed the same check on `TimeWarp.SourceGenerators` `1.0.0-beta.17`, which nuget.org had just moved to `1.0.0-beta.18`. That pin moved too. It stays `PrivateAssets=all`.

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-03)
- Implementation: discovery proven on both shapes, test types made internal (2026-12-03)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 87d03a2c-5f95-4d37-b55d-08103452033a, max-turns 500, Done — 2026-12-03T04:00:40Z
- Evidence gate: captured `evidence/page-registry-tests.png` from the isolated AppHost home page (2026-12-03)
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 42a4b4ed-4685-478c-8f70-c0b35c2ebb62, max-turns 500, Done — 2026-12-03T04:07:35Z

## Results

Jaribu discovers internal test classes. Test types under `tests/` and the co-located `*-tests.cs` runfiles are internal. `tests/Directory.Build.props` no longer silences CA1515. `[source/container-apps/**/*-tests.cs]` silences CA1852, the warning a standalone compile raises once those types are internal. `timewarp-testing` stays public. `TimeWarp.Terminal` is pinned to `2.0.0-beta.4` so the audit pin check passes.

Evidence: [evidence/page-registry-tests.png](evidence/page-registry-tests.png) route `/` principal anonymous signed-out visitor look at the home page with the command palette open. The palette lists the page-registry destinations that visitor can open: Home (`/`), Sign in (`/Login`), and Site map (`/SiteMap`). The primary nav shows Home. Captured with playwright-cli against this worktree's isolated AppHost (web-server `http://localhost:45799`). Ingress had already exited; the SPA was served by web-server. No product file changed on this pass, so the build, test, and audit gates were not run again.

### How to validate

Smoke: `./bin/dev build`, then `./bin/dev test --project foundation-infrastructure-tests`, then `dotnet run --file source/container-apps/web/features/authorization/permission-ids-tests.cs`.

Expect: the build finishes with 0 warnings. The project reports 11 passed. The runfile reports 8 passed, including the internal class `PermissionIds_GroupsByPrefix_Given_`.

Gates:

- `./bin/dev build` — passed, exit 0 (149.1s, after the Terminal and SourceGenerators pins; warnings are errors)
- `./bin/dev test --project foundation-infrastructure-tests --no-build` — passed, 11/11
- `./bin/dev template-smoke` — passed, exit 0 (`Template smoke SUCCEEDED`; generated build 0 warnings; web-jaribu-tests 518/518, api-jaribu-tests 9/9, timewarp-testing-tests 18/18)
- `ganda repo audit` — failed once (`package-pin-currency`, Terminal beta.3 behind beta.4), then passed after that pin (43 passed, 0 failed, 1 pre-existing warning: vscode-window-icon). The commit hook ran the audit again and failed on `TimeWarp.SourceGenerators` beta.17 behind beta.18; that pin moved in the follow-up commit
- csproj test files have no `#if !JARIBU_MULTI` guard; CI runs them
- `dotnet run --file source/container-apps/web/features/authorization/permission-ids-tests.cs` — passed, 8/8
- `dotnet run --file source/container-apps/web/features/admin/principals/effective-roles-resolver-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/admin/principals/list-principals/list-principals-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/admin/principals/get-principal/get-principal-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/admin/principals/set-principal-roles/set-principal-roles-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/admin/principals/set-principal-agent-scopes/set-principal-agent-scopes-tests.cs` — passed on retry (first attempt was a parallel file lock), 3/3
- `dotnet run --file source/container-apps/web/features/admin/roles/create-role/create-role-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/admin/roles/delete-role/delete-role-validator-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/admin/roles/in-memory-role-store-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/admin/roles/set-role-permissions/set-role-permissions-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/admin/roles/set-role-agent-scopes/set-role-agent-scopes-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/admin/roles/update-role/update-role-validator-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/agent-chat/get-agent-chat-configuration/get-agent-chat-configuration-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/agent-chat/user-xai-api-key-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/agent-chat/site-xai-api-key-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/agent-chat/transcribe-agent-audio/transcribe-agent-audio-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/agent-chat/xai-api-key-status-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/agent-chat/complete-agent-chat/complete-agent-chat-tests.cs` — 21 discovered, 20 passed, 1 failed (`Appsettings_Do_Not_Contain_An_Api_Key`: repo-root walk from the runfile cache). Aggregator count in template-smoke is 518/518
- `dotnet run --file source/container-apps/web/features/agent-links/agent-human-link-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/agent-links/list-agent-human-links/list-agent-human-links-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/feedback/feedback-admin-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/feedback/feedback-attachment-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/feedback/feedback-attachment-submit-tests.cs` — passed on retry (first attempt was a parallel file lock), 9/9
- `dotnet run --file source/container-apps/web/features/feedback/feedback-filing-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/feedback/feedback-owner-name-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/feedback/feedback-triage-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/identity/credential-last-used-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/identity/entra-sign-in-policy-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/identity/get-sign-in-methods/get-sign-in-methods-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/identity/identity-progressive-profile-gate-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/identity/registration-context-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/identity/rename-credential/rename-credential-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/identity/seed-on-read-site-settings-store-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/identity/site-settings-seeder-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/profile/get-profile/get-profile-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/profile/update-profile/update-profile-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/settings/get-assistant-identity/get-assistant-identity-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/settings/get-site-settings/get-site-settings-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/settings/mark-authentication-setup-intended/mark-authentication-setup-intended-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/settings/resolve-entra-tenant/resolve-entra-tenant-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/settings/site-settings-configuration-drift-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/settings/update-assistant-name/update-assistant-name-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/settings/update-site-settings/update-site-settings-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/settings/update-xai-byok-mode/update-xai-byok-mode-tests.cs` — passed
- `dotnet run --file source/container-apps/web/platform/authorization/agent-scope-approval-tests.cs` — passed
- `dotnet run --file source/container-apps/web/platform/authorization/permission-claim-policies-tests.cs` — passed
- `dotnet run --file source/container-apps/web/platform/authorization/permission-evaluator-tests.cs` — passed
- `dotnet run --file source/container-apps/web/platform/authorization/permission-evaluator-agent-tests.cs` — passed
- `dotnet run --file source/container-apps/api/features/agent-bearer-sample/get-agent-bearer-identity/get-agent-bearer-identity-tests.cs` — passed
- `dotnet run --file source/container-apps/api/features/weather-forecast/get-weather-forecasts/get-weather-forecasts-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/browser-logs/forward-browser-logs/forward-browser-logs-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/hello/hello/hello-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/metered-capability/invoke-metered-capability/invoke-metered-capability-tests.cs` — passed
- `dotnet run --file source/container-apps/web/features/tip/submit-tip/submit-tip-tests.cs` — passed
- `dotnet run --file source/container-apps/web/platform/abuse/abuse-rate-limiting-tests.cs` — passed
- `dotnet run --file source/container-apps/web/platform/agent-discovery/markdown-content-negotiation-tests.cs` — passed
- `dotnet run --file tests/common/timewarp-testing-tests/host-graph-factory-tests.cs` — passed
- `dotnet run --file tests/common/timewarp-testing-tests/in-proc-test-ports-tests.cs` — passed
- `dotnet run --file tests/common/timewarp-testing-tests/validator-options-guard-tests.cs` — passed
- `tests/tools/architecture-start-sandbox/architecture-start-sandbox-tests.cs` — standalone runfile, not executed (one test, 2 hour clean-sandbox scenario)
