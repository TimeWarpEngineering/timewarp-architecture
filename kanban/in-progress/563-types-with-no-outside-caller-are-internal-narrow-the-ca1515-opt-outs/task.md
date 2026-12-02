# Types with no outside caller are internal: narrow the CA1515 opt-outs

## Description

### Summary

CA1515 ("consider making public types internal") is on at the root and silenced for whole
trees. Measure which public types need to be public, make the rest internal, and narrow each
opt-out to the cases that need it.

### Why

Steven 2026-12-02: "if a class has no consumer shouldn't it be internal?" A type marked
`public` should mean another assembly or a framework uses it.

### Current opt-outs

- `source/container-apps/Directory.Build.props`: `NoWarn` CA1515, reason "Public types in the
  SPA/host — template surface, not a single-file app".
- `tests/Directory.Build.props`: `NoWarn` CA1515, reason "must be public for test discovery".
- `tools/dev-cli/Directory.Build.props`: CA1515 in a long `NoWarn` list with no reason of its
  own.
- Three single suppressions recorded in `.timewarp/suppression-baseline.json`.

### What

- **Measure first.** With the opt-outs lifted locally, count CA1515 reports per project and
  sort each into: used by another assembly in the solution; required public by a framework
  (name the framework and the mechanism: Razor components, FastEndpoints discovery, EF Core,
  mediator handlers, Jaribu discovery, source-generated partials); neither. Put the table in
  the task notes before changing code.
- Make the "neither" types internal.
- Replace each tree-wide `NoWarn` with the narrowest form that covers what the table shows is
  needed, and give each a one-line reason that names the mechanism. Where a whole project
  must stay public, say why.
- Check the tests claim. If Jaribu discovers internal test classes, drop that opt-out.
- If the count is too large for one change, stop after the measurement, record the table,
  and propose the split in the notes.

## Goal (implementer restatement)

A public type means another assembly in this solution uses it, or a framework requires it to be public. CA1515 is already on, but three trees silence it for every project: container apps, tests, and the dev CLI. I will lift those opt-outs, count the reports per project, and sort each type into one of three buckets: referenced from another assembly, required public by a named framework mechanism, or neither. Types in the last bucket become internal. Any opt-out that remains is the smallest scope that still builds, and its reason names the mechanism. `./bin/dev build` is clean and `./bin/dev template-smoke` passes. If the report count is too large for one change, I stop after the table and write the split in the notes.

## Checklist

- [x] The per-project table is in the notes
- [ ] Types with no outside caller are internal — deferred; 1,438 reports is too large for one change (see Notes)
- [ ] Each remaining opt-out is the narrowest that works and names its mechanism — deferred with the split
- [ ] `dev build` 0 warnings; `dev template-smoke` passes — build rechecked after the opt-outs were restored; template-smoke waits on the product change

## Notes

### Measurement

CA1515 was lifted in the three `NoWarn` sites, then the solution was built with warnings kept as warnings (`dotnet build timewarp-architecture.slnx -c Release -p:TreatWarningsAsErrors=false -p:CodeAnalysisTreatWarningsAsErrors=false`). Projects `dev build` compiles outside the solution were built the same way: `tools/dev-cli/dev.cs`, `api-jaribu-tests`, `web-jaribu-tests`, and `timewarp-testing-tests`. Repeated ANSI-colored lines were dropped. The three opt-outs were put back after the count. This walk does not change product code.

The rule text is "unlike a class library, an application's API isn't typically referenced publicly." That matches the build: every class library under `source/container-apps` rebuilt and reported 0. So did `aspire-app-host` (an exe that already has no public types) and `timewarp-testing` (a library). The `.timewarp/suppression-baseline.json` entries are these same three `Directory.Build.props` files, one `CA1515` each. There is no fourth, per-type suppression.

Solution build: 1,329 reports (1,253 classes, 42 records, 21 enums, 13 interfaces). Outside the solution: 109 more. Total: 1,438.

### Per-project table

`Bucket` is the project-level sort. Per-type sort for web-spa, web-server, and the test hosts is the follow-up; doing it here is the change that is too large.

| Reports | Project | Bucket |
| ---: | --- | --- |
| 539 | web-spa | Application. 36 reports sit on `.razor.cs` files (Blazor component partials; the component class has to be public). The other 503 are not a `.razor` code-behind and still need a per-type sort. |
| 158 | web-server-integration-tests | Test host. Public test types. Jaribu discovery of internal types is not proven. |
| 139 | web-spa-integration-tests | Test host. Same as above. |
| 115 | dev-cli-tests | Test host. Same as above. |
| 94 | web-jaribu-tests (not in the solution) | Test host. Co-located `*-tests.cs` runfiles. Same discovery question. |
| 71 | timewarp-identity-tests | Test host. Same as above. |
| 54 | web-server | Application. Referenced by `timewarp-testing`, the web integration tests, and the Playwright tests, so some of these types have an outside caller. Not sorted type by type. |
| 37 | web-spa-playwright-tests | Test host. |
| 33 | timewarp-architecture-analyzers-tests | Test host. |
| 31 | web-infrastructure-tests | Test host. |
| 28 | web-contracts-tests | Test host. |
| 27 | timewarp-architecture-sourcegenerator-tests | Test host. |
| 18 | foundation-domain-tests | Test host. |
| 15 | aspire-tests | Test host. |
| 15 | web-domain-tests | Test host. |
| 8 | architecture-start-tests | Test host. |
| 8 | timewarp-402-tests | Test host. |
| 6 | timewarp-testing-tests (not in the solution) | Test host. |
| 6 | dev-cli (runfile, not in the solution) | Four Nuru route-group bases (`DbGroup`, `DeployGroup`, `EntraGroup`, `PublishGroup`; their commands are already internal) plus `InProcTestPorts` and `BaseSource`. Those two are the same file the dev CLI links in from `timewarp-testing`, whose other assemblies call them, so they stay public. |
| 5 | foundation-contracts-tests | Test host. |
| 5 | grpc-server | Application. `Program`, `ProtobufGenerationHostedService`, `GreeterService`, `HelloService`, `SuperheroService`. |
| 5 | api-server | Application. `Program`, `GenericPipelineBehavior`, `AgentTokenDefaults`, `AgentCallerContext`, `AgentTokenAuthenticationHandler`. |
| 4 | foundation-application-tests | Test host. |
| 4 | yarp-integration-tests | Test host. |
| 3 | api-jaribu-tests (not in the solution) | Test host. |
| 3 | foundation-infrastructure-tests | Test host. |
| 3 | agent-identity-cli-tests | Test host. |
| 2 | api-server-integration-tests | Test host. |
| 2 | yarp | Application. `Program` (`IAspNetProgram`) and `TrustedProxyForwardedHeaders`. |
| 0 | api-application, api-contracts, api-domain, api-infrastructure | Library. CA1515 does not apply. The tree opt-out is unused here. |
| 0 | grpc-application, grpc-contracts, grpc-domain, grpc-infrastructure | Library. Same. |
| 0 | web-application, web-contracts, web-domain, web-infrastructure | Library. Same. |
| 0 | aspire-service-defaults | Library. Same. |
| 0 | aspire-app-host | Exe, already no public types. |
| 0 | timewarp-testing | Library. Public types are the shared test API other assemblies call. The tests opt-out does not apply to it. |

Test projects do not reference each other. They reference libraries and hosts. The shared test API lives in `timewarp-testing`, which is not in this warning set.

### Why this stops here

1,438 reports is too large to sort type by type and edit in one change. The opt-outs stay so `dev build` stays green. The product work splits like this:

1. **Test hosts (827 reports).** Prove whether Jaribu discovers an internal test class, on one project. If it does, make the test types internal and delete the tests `CA1515` opt-out. The old reason ("must be public for test discovery") is unchecked. If discovery requires public, keep one tests-tree opt-out and name Jaribu discovery in the reason. Every MTP test project is an application, so a narrower project list does not help until the types change.
2. **web-spa (539).** Keep the 36 `.razor.cs` component partials public (Blazor). Sort the other 503: another assembly, a named framework mechanism (mediator, JSON source generation, JS interop), or neither.
3. **web-server (54).** Sort against the test assemblies that reference this host.
4. **Small application surface (18).** api-server (5), grpc-server (5), yarp (2), dev-cli (6). One change. `InProcTestPorts` and `BaseSource` stay public because `timewarp-testing` callers use them.
5. **Drop the container-apps tree opt-out** only after 2–4 have their own narrow opt-outs or no reports. Deleting it first makes `dev build` fail. Libraries and `aspire-app-host` already need nothing.

## Session

- Created: b4084b5f-e70f-48de-a646-6fb19da165f7 (2026-12-02)
- Measurement: opt-outs lifted, counted, restored (2026-12-03). No product change.
- Implement oracle: implemented by implementer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session dfda49e1-66b6-4728-bbec-7b10944e17ee, max-turns 500, Done — 2026-12-02T17:56:23Z

## Results

No product change: 1,438 CA1515 reports is too large for one change. The per-project table and the five-way split are in Notes. The three tree opt-outs are restored.

### How to validate

Smoke: `./bin/dev build` after the three `CA1515` opt-outs are restored.

Expect: the build finishes with 0 warnings. `template-smoke` is not part of this walk; no host or template source changed.

Gates:

- `./bin/dev build` — passed, 0 warnings (105.2s, exit 0). Warnings are errors in this repo, so a green build is a clean build.
- no test file added or edited
- `ganda repo audit` — passed, exit 0 (42 passed, 0 failed, 1 pre-existing warning: vscode-window-icon)
