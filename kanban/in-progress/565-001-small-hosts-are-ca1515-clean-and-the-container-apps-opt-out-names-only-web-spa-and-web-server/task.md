# Small hosts are CA1515-clean, and the container-apps opt-out names only web-spa and web-server

## Description

### Summary
Clean the four small applications, then shrink the tree-wide opt-out so only the two projects
still to do carry one.

### Why
Steven 2026-12-02: "if a class has no consumer shouldn't it be internal?" A type marked
`public` should mean another assembly or a framework uses it. CA1515 ("consider making
public types internal") is on at the root and silenced for whole trees. Task 563 (done)
measured it with the opt-outs lifted: 1,438 reports. Its per-project table is in
`kanban/done/563-types-with-no-outside-caller-are-internal-narrow-the-ca1515-opt-outs/task.md`.
CA1515 applies to applications only, so every class library reports 0. While `source/container-apps/Directory.Build.props` silences CA1515 for the whole
tree, a project that has been cleaned can regress with no build error.

### What
- **api-server (5):** `Program`, `GenericPipelineBehavior`, `AgentTokenDefaults`,
  `AgentCallerContext`, `AgentTokenAuthenticationHandler`.
- **grpc-server (5):** `Program`, `ProtobufGenerationHostedService`, `GreeterService`,
  `HelloService`, `SuperheroService`.
- **yarp (2):** `Program` (`IAspNetProgram`), `TrustedProxyForwardedHeaders`.
- **dev-cli (6):** the four Nuru route-group bases `DbGroup`, `DeployGroup`, `EntraGroup`,
  `PublishGroup`, plus `InProcTestPorts` and `BaseSource`. Those last two are linked in from
  `timewarp-testing`, whose other assemblies call them, so they stay public.
- Sort each type by the rules above and make the rest internal. Integration test projects
  reference these hosts, so check each `Program` and each type against them first.
- Remove `CA1515` from `source/container-apps/Directory.Build.props`. Add a CA1515 opt-out to
  `web-spa` and to `web-server` only, each with the reason "not yet sorted, task 565-003" /
  "task 565-002".
- Remove `CA1515` from the `NoWarn` list in `tools/dev-cli/Directory.Build.props`, with a
  narrow opt-out for whatever must stay public.
- Update `.timewarp/suppression-baseline.json` the way the repo's tooling expects when
  suppressions move.
- After editing `tools/dev-cli`, gate with a fresh dev binary (self-install or the runfile),
  not a stale `./bin/dev`.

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

api-server, grpc-server, yarp, and the dev CLI stop hiding public types behind a tree-wide CA1515 silence. A type in those applications stays public only when another assembly in this solution names it. The rest become internal. No new InternalsVisibleTo.

Callers that keep a type public: timewarp-testing's `WebApplicationHost<Api.Server.Program>` and `WebApplicationHost<Yarp.Server.Program>`; yarp-integration-tests' call to `UseTrustedProxyForwardedHeaders`; and the assemblies that call `InProcTestPorts` and `BaseSource` (that file is also linked into the dev CLI application). Each of those files gets a path-scoped CA1515 opt-out and a one-line reason. The four Nuru route-group bases become internal with their commands.

The container-apps `Directory.Build.props` CA1515 line goes away. web-spa and web-server, still unsorted, each take a project opt-out whose reason names task 565-003 and task 565-002. The dev CLI drops CA1515 from its project-wide `NoWarn`. `.timewarp/suppression-baseline.json` records the same moves: the two tree lines come out, and the new project and file opt-outs go in.

`./bin/dev build` finishes with 0 warnings. `./bin/dev template-smoke` passes, because the template ships these hosts. Co-located Jaribu runfiles under `source/container-apps` are applications too. They keep one path opt-out (`**/*-tests.cs`) whose reason names task 565-004, so removing the tree silence does not fail their standalone `dotnet run`.

## Checklist

- [x] api-server, grpc-server, yarp and dev-cli report no CA1515 with no project-wide opt-out
- [x] Each type left public has a named outside caller or mechanism
- [x] The container-apps tree opt-out is gone; web-spa and web-server each carry their own
- [x] `dev build` 0 warnings; `dev template-smoke` passes

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-03)
- Implement: four small hosts sorted; tree CA1515 opt-out moved to web-spa and web-server (2026-12-03)
- Boy-scout: TimeWarp.Ramani.UseCases pin 1.0.0-beta.26 → 1.0.0-beta.27. The commit hook's attest failed `package-pin-currency` on that dev-only test pin. The test project still builds.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 7388dc0d-d01a-4d41-949a-4f2b32a03bee, max-turns 500, Done — 2026-12-03T02:47:37Z
- Review round 1: review oracle claude-opus-5-5 (headless), effort 2, roster general. 1 open suggestion (M1); fix pass requested — 2026-12-03
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session dea84b12-aa28-4c30-a565-e3a9266ee273, max-turns 120, artifacts general.md, merged.md — 2026-12-03T02:50:10Z
- Fix pass (review round 1 M1): the 565-004 card's `### What` now names the co-located runfile opt-out (2026-12-03)
- Review round 2: review oracle claude-opus-5-5 (headless), effort 1, roster general, max-turns 80. M1 verified fixed, 0 open. Disposition clean — 2026-12-03

## Results

api-server, grpc-server, yarp, and the dev CLI no longer take a project-wide CA1515 silence. Types with no outside caller are internal. grpc-server's five types are also sealed, because CA1852 fired once they were no longer public.

Left public, each with a path opt-out and the caller named in `.editorconfig`:

- `Api.Server.Program` — timewarp-testing `WebApplicationHost<Api.Server.Program>`
- `Yarp.Server.Program` — timewarp-testing `WebApplicationHost<Yarp.Server.Program>`
- `TrustedProxyForwardedHeaders` — yarp-integration-tests calls `UseTrustedProxyForwardedHeaders`
- `InProcTestPorts` and `BaseSource` — other assemblies call them, and the dev CLI links that file into an application

`source/container-apps/Directory.Build.props` and `tools/dev-cli/Directory.Build.props` no longer list CA1515. web-spa's project opt-out says "not yet sorted, task 565-003". web-server's says "not yet sorted, task 565-002". Co-located Jaribu runfiles (`source/container-apps/**/*-tests.cs`) keep one path opt-out naming task 565-004: standalone `dotnet run` compiles each file as its own application, and the tree silence was what had been covering them. `.timewarp/suppression-baseline.json` drops the two removed lines and records the new ones (`.editorconfig` CA1515 count 5, plus one each on the web-spa and web-server projects). The tests-tree CA1515 line is unchanged.

`trusted-proxy-configuration-tests.cs` is not a standalone runfile (no `#if !JARIBU_MULTI`). CI runs it. The type it calls stayed public.

Review round 1 M1: `kanban/to-do/565-004-test-projects-prove-whether-jaribu-discovers-internal-test-classes-then-act-on-it/task.md` `### What` now says the co-located runfile shape is silenced by `[source/container-apps/**/*-tests.cs]` (this task), and 565-004 removes that section or rewrites its reason together with the `tests/Directory.Build.props` CA1515 line and the matching `.timewarp/suppression-baseline.json` counts. No production code and no test file changed on this pass.

### How to validate

Smoke: `./bin/dev build`, then `./bin/dev template-smoke`.

Expect: the build finishes with 0 warnings. Template smoke prints `Template smoke SUCCEEDED`. api-server, grpc-server, yarp, and the dev CLI report no CA1515 and have no project-wide opt-out. web-spa and web-server still carry theirs.

- `dotnet run --file tools/dev-cli/dev.cs -- self-install` — exit 0 (fresh `./bin/dev` after the dev CLI edit)
- `./bin/dev build` — first run exit 1, CA1852 on the five new internal grpc types; after sealing them, exit 0
- `dotnet run --file tests/common/timewarp-testing-tests/in-proc-test-ports-tests.cs` — 11 passed
- `dotnet run --file source/container-apps/web/features/admin/roles/create-role/create-role-tests.cs` — 6 passed (co-located runfile opt-out)
- `./bin/dev template-smoke` — first run exit 1, CA1515 on the three co-located runfiles; after the `**/*-tests.cs` opt-out, exit 0 (`Template smoke SUCCEEDED`)
- `ganda repo audit` — exit 0, 43 passed, 0 failed, 1 warning (`vscode-window-icon`, pre-existing advisory)
- Commit hook attest then failed `package-pin-currency` (TimeWarp.Ramani.UseCases 1.0.0-beta.26 behind 1.0.0-beta.27). Pin bumped. `./bin/dev build` again — exit 0. `architecture-start-tests` is a project, not a standalone runfile; CI runs it. The build compiled it.
- Fix pass (M1): `./bin/dev build` — exit 0. No test file added or edited, and no production code changed, so no runfile.
- Fix pass (M1): `ganda repo audit` — exit 0. Reused the recorded pass and ran the kanban checks: 5 passed, 0 failed, 1 skipped (`glossary-stale`).

### Review

- Round 1 (effort 2, roster general): 0 bug, 1 suggestion, 0 nit. M1 fixed on this pass.
- M1 (suggestion, fixed on this pass): the 565-004 card's `### What` names `[source/container-apps/**/*-tests.cs]` and tells that task to remove the section or rewrite its reason, with the `tests/Directory.Build.props` CA1515 line and the baseline counts.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.
- Round 2 (effort 1, roster general): checked the fix delta 95885aeb4. M1 fixed. No new findings.
- Final counts: bug 0, suggestion 1 fixed, nit 0. Open 0, wontfix 0.
- Review disposition: **clean** (2 rounds). Paths: `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Review

- Round 1 M1 fixed on this pass.
- Round 2: Done
