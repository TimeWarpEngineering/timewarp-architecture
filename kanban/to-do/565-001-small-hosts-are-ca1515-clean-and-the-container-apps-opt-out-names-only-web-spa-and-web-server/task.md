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

## Checklist

- [ ] api-server, grpc-server, yarp and dev-cli report no CA1515 with no project-wide opt-out
- [ ] Each type left public has a named outside caller or mechanism
- [ ] The container-apps tree opt-out is gone; web-spa and web-server each carry their own
- [ ] `dev build` 0 warnings; `dev template-smoke` passes

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-03)
