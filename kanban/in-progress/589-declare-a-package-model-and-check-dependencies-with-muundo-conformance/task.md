# Declare a package model and check dependencies with Muundo conformance

## Description

Make dependencies in this repo flow the way the architecture says they should, and fail a
test when they do not.

Two libraries do this together:

- `TimeWarp.Ramani.Packages` (timewarp-ramani 038) is a UML package model. The repo states
  which dependencies are allowed: `PackageModel.Named(...).Package(...).BoundTo(...)
  .Depends(...)`, `IsolateChildren`, and merge for source-only packages.
- `TimeWarp.Muundo` (Swahili for "structure") reads what the code really references.
  `TimeWarp.Muundo.Conformance` joins the two:
  `SolutionConformance.Check(model, "timewarp-architecture.slnx").ThrowIfFailed()`. A
  refused edge names the two packages, the rule, and the file and line.

Muundo was built for this and has had no consumer until now. `1.0.0-beta.3` is its first
published version, on the org GitHub Packages feed
(`https://nuget.pkg.github.com/TimeWarpEngineering/index.json`), released 2026-12-09. Its
readme in timewarp-muundo shows each call.

This repo already enforces slice isolation with the TWA0009 analyzer. This task adds the
layer and project direction rules a per-file analyzer does not see, and finds out how the
two fit together.

## Requirements

- Pin `TimeWarp.Muundo.Conformance` `1.0.0-beta.6` (it brings `TimeWarp.Muundo`,
  `TimeWarp.Muundo.Roslyn`, and `TimeWarp.Ramani.Packages` `1.0.0-beta.29`, all now public on
  `nuget.org` as of 2026-12-09) in a test project only. Product projects do not reference it.
  Restore from `nuget.org` only — do **not** add a GitHub Packages `nuget.config`,
  `tools/dev-cli/services/github-packages-restore.cs`, `#if templateRepository` hook in
  `tools/dev-cli/dev.cs`, or GitHub Packages credentials in `.github/workflows/workflow.yml`.
  (Remove those first-pass additions from this branch and verify `./bin/dev template-smoke`
  passes — the `dev.cs` `#if templateRepository` block also caused `SmokeDefault` `IDE2000`.)
- Declare one package model for `timewarp-architecture.slnx` in that test project. Derive
  the allowed directions from what the repo already documents (the solution folders
  `foundation`, `libraries`, `analyzers`, `container-apps`; the slice rules behind TWA0009;
  the architecture docs). Do not invent rules the docs do not state. Where the docs are
  silent, write the question in Notes for Steve and leave that edge allowed.
- Start at project level (assembly names). Add namespace-level rules only where a documented
  rule is about namespaces, such as slices inside one project.
- One test runs the check on this solution. It passes on master. Every edge the code has
  today that the documented rules refuse is either fixed here when the fix is small, or
  listed in Notes with file and line and allowed in the model with a comment naming the
  follow-up. Do not hide a violation by leaving its package out of the model.
- Record in Notes: how long the check takes (the namespace reader compiles the solution),
  whether it fits the normal test run or needs its own, and what TWA0009 already covers so
  the model does not restate it.
- Record in Notes what was awkward or missing in Muundo or Ramani.Packages. Those become
  tasks in timewarp-muundo or timewarp-ramani; do not work around a defect silently.
- `timewarp-templates/timewarp-templates.slnx` is out of scope.
- The repo's build, test, and `ganda repo audit` pass.

## Goal (implementer restatement)

Add one test project that pins TimeWarp.Muundo.Conformance 1.0.0-beta.6, restored from nuget.org
only (no nuget.config, no GitHub Packages credential in the dev CLI or CI). In it, declare a Ramani
package model of `timewarp-architecture.slnx` at project level, built only from what the repo
documents, and a test that runs `SolutionConformance.Check` on the solution and passes on
today's code. Where the docs are silent, the edge stays allowed and the question goes to Notes.
Leave slices to TWA0009 unless a documented namespace rule needs the model.

Done when: the build is clean, the conformance test passes on this solution, no project is left
out of the model, every current edge a documented rule refuses is fixed or listed with file and
line, and Notes record the check's run time, where it should run, the TWA0009 overlap, the open
questions, and the Muundo and Ramani friction. `timewarp-templates.slnx` is out of scope, and a
generated app ships none of this.

## Checklist

- [x] Conformance package pinned in a test project; restores from nuget.org (1.0.0-beta.6)
- [x] Package model declared from documented rules; open questions in Notes
- [x] Conformance test passes on this solution
- [x] Existing violations fixed or listed with a follow-up (none found)
- [x] Run time and TWA0009 overlap recorded
- [x] Muundo and Ramani friction recorded
- [ ] PR open, CI green

## Review

- Round 1: Done
- Round 2: Done
- Round 3: Done
## Notes

- Why: Steve 2026-12-09, "I am sure we intended to use it in timewarp-architecture. To
  ensure dependencies flow properly."
- timewarp-muundo 010 lets the check run from a csproj or a directory with no `.slnx`. This
  repo has a `.slnx`, so this task does not wait on it.

### What was built (task 589)

- `tests/architecture/architecture-conformance-tests/` is monorepo-only. template.json excludes
  it, and the slnx lists it inside the template's `#if (false)` region.
  `architecture-package-model.cs` is the model. `architecture-conformance-tests.cs` has the tests.
- The model has one package per slnx project, bound to its assembly name: the project file name,
  except `web-spa`, which is `Web.Spa`. Parents follow the solution folders: Foundation,
  Libraries, Analyzers, ContainerApps (Api, Grpc, Web, Aspire, Yarp), and Tests. ThirdParty
  binds one NuGet id, `Microsoft.Extensions.AI.OpenAI`, because a documented rule names it.
- Ramani's model is an allow-list. Every allowed edge carries a basis string. The basis is either
  a documented rule or one of the questions below (Q1 to Q3). `Refusals` holds the edges a
  documented rule refuses, with the source, and a test checks that the built model refuses each
  one:
  - contracts → domain, in foundation, api, grpc, and web (`skills/tw-aggregate-pattern`)
  - web-ids → anything but the [TypedId] generator (`skills/tw-feature-placement`)
  - aspire-app-host → api-server, grpc-server, web-server, or yarp (aspire-app-host.csproj)
  - any project but web-server → `Microsoft.Extensions.AI.OpenAI` (web-server.csproj)
- No edge in today's code breaks a documented rule, so nothing had to be fixed or listed.
- Mutation check: deleting the `WebApplication -> WebDomain` allowance made the test fail with
  `WebApplication -> WebDomain refused by PK010 at
  source/container-apps/web/projects/web-application/web-application.csproj:26`.

### Run time and where it runs

- Reading the solution takes 0.15 s. The full `SolutionConformance.Check` took 139 to 155 s
  across four runs here, nearly all of it in the namespace reader, which opens and compiles
  about 55 projects in an MSBuildWorkspace. The three model-only tests take about 5 s.
- It runs in the normal test run (`tests/architecture/` is outside `tests/container-apps/`, so
  the fast group). It needs the Release build that `dev test` and CI's fast leg do first.
  The project takes about 2.5 min and runs beside the other fast projects. If the fast leg's
  wall time suffers, the fix is the project-only mode in M4, which would take the check under a
  second, not a separate job. See also Q9.

### What TWA0009 already covers

TWA0009 enforces slice isolation by namespace under SliceRoot inside one compilation: product A
must not reference product B, and platform or substrate must not reference product. A reference
into another assembly is free by design (`skills/tw-slice-isolation`). The model binds no
namespace and does not restate those rules. It covers the project (assembly) direction that
TWA0009 leaves free. No other documented rule is about namespaces.

### Questions for Steve (edges allowed as the code has them)

- Q1. Layer direction. No doc states it. `skills/tw-feature-placement` says layer direction is
  compiler-enforced and names the layers, but not their order. The allowed edges are
  application → contracts and domain, infrastructure → application, server → infrastructure and
  contracts (foundation, api, grpc, web), generators → attributes, identity → foundation-domain,
  attributes, and generators, and 402 → identity. If this is the rule, one sentence in
  tw-feature-placement makes these documented.
- Q2. Host wiring: each server → aspire-service-defaults, and web-server → web-spa (the server
  hosts the WASM client).
- Q3. What may a test project reference? For example, timewarp-testing → api-server,
  web-server, and yarp.
- Q4. Allow-list or refusal list. Ramani refuses every undeclared edge, so a new
  ProjectReference fails this test until the model gets an AllowedEdge with a basis. Is that what
  you want, or should only documented refusals fail the test?
- Q5. Family isolation. Should api, grpc, and web reach each other only through contracts
  (`IsolateChildren("ContainerApps")` plus explicit allowances)? The cross-family edges today are
  web-spa → api-contracts and grpc-contracts, yarp and aspire-app-host → web-contracts and
  api-contracts, and timewarp-testing → the servers.
- Q6. web-domain → web-contracts. tw-feature-placement says web-ids exists "so neither layer has
  to reference the other". That is not a ban, so it is not in Refusals. It is still refused,
  because no edge allows it.
- Q7. web-contracts → timewarp-identity → foundation-domain. Contracts reach a domain assembly
  through a library that carries Principal entities. Is "contracts must not reference domain"
  only about the app's own domain?
- Q8. Resolved 2026-12-09. The Muundo ids (1.0.0-beta.6) and TimeWarp.Ramani.Packages
  (1.0.0-beta.29) are public on nuget.org, so the first pass's GitHub Packages wiring (root
  nuget.config, the dev CLI credential service, the CI `packages: read` and credential) is gone.
  The first PR's CI failed restore with 401 on that feed.
- Q9. Platform packages (foundation, libraries, analyzers) never reference container apps or
  tests. That follows from them shipping as NuGet packages, but no doc states it, so it is not in
  Refusals. Undeclared edges are refused anyway.

### Muundo friction (proposed timewarp-muundo tasks, not filed)

- M1. MSBL001 at the consumer. Muundo.Roslyn's Microsoft.Build.Locator dependency brings
  buildTransitive targets. Those refuse the runtime copy of Microsoft.Build.Framework that
  Workspaces.MSBuild pulls in. Every consumer has to add Microsoft.Build.Framework and
  Microsoft.NET.StringTools with `ExcludeAssets="runtime" PrivateAssets="all"`. The readme does
  not say so.
- M2. The build host is missing. Muundo.Roslyn takes Workspaces.MSBuild with
  `exclude="Build,Analyzers"`, so `BuildHost-netcore` is not copied, and the check throws "The
  build host could not be found". The consumer has to add a direct
  Microsoft.CodeAnalysis.Workspaces.MSBuild reference. The readme does not say so.
- M3. There is no way to pass MSBuild properties. NamespaceReader and SolutionConformance.Check
  create the workspace with none, so it evaluates Debug. This repo builds Release, so the source
  generators from analyzer ProjectReferences were missing, and 25 projects failed to compile
  (`ProjectFailures` are always errors). Workaround, documented in the test's Design region: the
  test sets the `Configuration` environment variable to its own build configuration before the
  check. Wanted: global properties on NamespaceReadOptions and on Check.
- M4. There is no project-only mode. Check always runs the namespace reader (about 140 s here),
  even when the model binds no namespace. Wanted: skip it when no package binds a namespace, or
  offer a project-level check.
- M5. MSBuild Conditions are ignored. Dual-mode references show both the ProjectReference and the
  package-mode PackageReference (for example api-application → TimeWarp.Foundation.Application).
  The root props' convention-analyzer reference is reported for every project, including a
  self edge `timewarp-architecture-convention-analyzers → itself` that the Condition excludes
  (Directory.Build.props:145). Both are harmless here: package ids are unclaimed, and Ramani
  allows a self edge.
- M6. `UnclaimedNamesAreErrors` is all or nothing. It would turn 770 namespaces and NuGet ids
  into errors. Wanted: errors for unclaimed projects only. The test checks that every project is
  covered on its own.
- M7. The project-to-assembly name map (`AssemblyNames`) is internal, so the model keeps its own
  `web-spa` → `Web.Spa` override. Wanted: a public map, or graph nodes named by assembly.

### Ramani.Packages friction (proposed timewarp-ramani tasks, not filed)

- R1. A package has one bound name. A project and its package-mode NuGet id
  (foundation-application and TimeWarp.Foundation.Application) cannot share a package without a
  second package and a Merge.
- R2. Depends carries no reason. The model keeps each edge's basis in its own records. Wanted:
  an optional reason on Depends, shown with a refusal.
- R3. Bound names match exactly, and there is no namespace-subtree binding (such as
  `…Features.*`). A slice rule would need one package per namespace. That is one more reason the
  slice rules stay with TWA0009.
- R4. A Depends on a parent does not cover the parent's children, and allow sets are not
  transitive. "A container app may use any platform package" cannot be one line, so every edge is
  listed.

## Results

The new monorepo-only test project `tests/architecture/architecture-conformance-tests` holds the
repo's first package model: a TimeWarp.Ramani.Packages model of `timewarp-architecture.slnx`, with
one package per project, bound to its assembly name. A test runs
`SolutionConformance.Check(model, "timewarp-architecture.slnx").ThrowIfFailed()` from
TimeWarp.Muundo.Conformance 1.0.0-beta.6, which restores from nuget.org with the rest of the
solution (no nuget.config, no GitHub Packages credential). Every allowed edge carries its basis: a
documented rule, or an open question in Notes, where it stays allowed as the code has it. The edges
a documented rule refuses are listed with their source: contracts → domain, web-ids → anything but
the [TypedId] generator, aspire-app-host → the servers, and any project but web-server → the xAI
client. A test checks that the model refuses each one, and a mutation check showed a refused edge
reported with rule, file, and line. The current code breaks no documented rule. The solution check
takes about 2.5 min; almost all of that is Muundo's namespace reader compiling the solution. Notes
cover the run time, the TWA0009 overlap, the open questions, and the Muundo and Ramani friction.
Reading `UnlistedProjects` (new since beta.4) is task 590.

The `audit --fix` commit took TimeWarp.State* to 12.0.0-beta.22. TimeWarp.State.DevTools.Wasm
beta.22 asks for Microsoft.AspNetCore.Components.WebAssembly >= 11.0.1, and web-spa takes it in
Debug only. So the Release `dev build` passed, but every Debug restore failed with NU1605. That
broke template-smoke and the EF migration-script step of `ci (publish)`. The Components.WebAssembly
family (WebAssembly, .Server, .Authentication, .DevServer) now moves to 11.0.1 together in
`Directory.Packages.props`.

Gates (restart pass, after merging origin/master and moving to nuget.org beta.6):
- `./bin/dev build`: PASS, 0 errors, 0 warnings (78.5 s)
- `./bin/dev test tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs tests/tools/dev-cli-tests/app-features-tests.cs tests/tools/dev-cli-tests/app-ci-workflow-shape-tests.cs`: PASS, 6 class runs, 0 failed (181.2 s)
  - `architecture-conformance-tests.cs`: PASS (Model_Given_ 3.7 s, Solution_Given_ 144.9 s; `Conformance check: 141.8s, 0 refused, 770 unclaimed names (warnings).`)
  - `app-features-tests.cs`: PASS (reads the edited template.json)
  - `app-ci-workflow-shape-tests.cs`: PASS (3 classes)
- `./bin/dev template-smoke`: PASS (`Template smoke SUCCEEDED`; the first PR's `IDE2000` in the generated `dev.cs` is gone with the `#if templateRepository` block)
- `./bin/dev deps check`: not run; this dev CLI has no `deps` verb

Gates (fix pass 2026-12-10, after merging origin/master and the Components.WebAssembly 11.0.1 pins):
- `dotnet restore timewarp-architecture.slnx -p:Configuration=Debug`: before the fix, NU1605 in web-spa, web-server, and 8 test projects; after it, clean
- `./bin/dev build`: PASS, 0 errors, 0 warnings (158.5 s)
- `dotnet build timewarp-architecture.slnx -c Debug`: PASS, 0 errors, 0 warnings
- `./bin/dev workflow --mode pr --phase publish`: Pipeline SUCCEEDED (aspire publish 9/9 steps, including `web-migrations-generate-migration-script`; aspire-tests 47/47)
- `./bin/dev template-smoke`: PASS (`Template smoke SUCCEEDED`)
- `./bin/dev test tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs`: PASS (Model_Given_ 5.9 s, Solution_Given_ 152.8 s)

### How to validate

Smoke:
1. `./bin/dev build`
2. `./bin/dev test tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs`
3. Mutation: delete the `new("WebApplication", "WebDomain", LayerQuestion),` line from
   `architecture-package-model.cs`, then run step 2 again.
4. `./bin/dev template-smoke`
5. `dotnet restore timewarp-architecture.slnx -p:Configuration=Debug`, then `./bin/dev workflow --mode pr --phase publish`
6. In the PR's CI, check that ci (fast) restores TimeWarp.Muundo.Conformance from nuget.org.

Expect:
1. The build is clean, with 0 warnings.
2. Model_Given_ (3 tests) and Solution_Given_ (1 test) pass. The log prints
   `Conformance check: ~140s, 0 refused, 770 unclaimed names (warnings).`
3. Solution_Given_ fails with `WebApplication -> WebDomain refused by PK010 at
   source/container-apps/web/projects/web-application/web-application.csproj:26`.
4. `Template smoke SUCCEEDED`, with no `IDE2000` in the generated app's `tools/dev-cli/dev.cs`.
5. The Debug restore has no NU1605, and the publish phase prints `Pipeline SUCCEEDED`.
6. Restore succeeds with no GitHub Packages source or credential, and template-smoke and ci (publish) are green.

### Review

Round 1, effort 3, roster general (grok session `01a25a48-1d7c-7623-abcc-75519a20853d`). Counts: bug 0, suggestion 0, nit 0, all statuses 0. That round reviewed the GitHub Packages pass.

Round 2, effort 2, roster general (grok session `01a25b89-a4c6-7883-b26f-4676b1d9ab37`). Counts: bug 0, suggestion 0, nit 0, all statuses 0. Disposition: clean. No wontfix and no escalation. The restatement matches the updated Requirements (1.0.0-beta.6, nuget.org only). Paths: `review/review-framework.md`, `review/round-2/merged.md`, `review/disposition.md`.

Round 3, effort 2, roster general (grok session `01a25d2a-69be-7af3-9a74-a4832c9dfd27`). Counts: bug 0, suggestion 0, nit 0, all statuses 0. Disposition: clean. No wontfix and no escalation. Re-checked the branch after the Components.WebAssembly 11.0.1 pin. The restatement still matches the updated Requirements. Paths: `review/review-framework.md`, `review/round-3/merged.md`, `review/disposition.md`.

## Session

- Created: b1db3890-f0c7-446c-8e70-d40ea6d46ad0 (2026-12-09)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 3d6b8d7b-307a-4ded-866c-1d05eba70909, max-turns 500, Done — 2026-12-09T10:10:01Z
- Review oracle: grok session 01a25a48-1d7c-7623-abcc-75519a20853d (2026-12-09), effort 3, roster general, round 1, disposition clean
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25a48-1d7c-7623-abcc-75519a20853d, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-09T10:18:48Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session a02f003f-6eed-46ac-bc8f-ba13585f298a, max-turns 500, Done — 2026-12-09T16:01:14Z
- Review oracle: grok session 01a25b89-a4c6-7883-b26f-4676b1d9ab37 (2026-12-09), effort 2, roster general, round 2, disposition clean
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25b89-a4c6-7883-b26f-4676b1d9ab37, max-turns 120, artifacts review/round-2/general.md, review/round-2/merged.md, review/disposition.md — 2026-12-09T16:07:36Z
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25b89-a4c6-7883-b26f-4676b1d9ab37, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-09T16:08:20Z
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 74b82bcb-bc0a-4bec-a3ce-9a3402d7bbea, max-turns 500, Done — 2026-12-09T23:36:27Z
- Review oracle: grok session 01a25d2a-69be-7af3-9a74-a4832c9dfd27 (2026-12-10), effort 2, roster general, round 3, disposition clean
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7), session 01a25d2a-69be-7af3-9a74-a4832c9dfd27, max-turns 120, artifacts review/round-3/general.md, review/round-3/merged.md, review/disposition.md — 2026-12-10
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25d2a-69be-7af3-9a74-a4832c9dfd27, max-turns 120, artifacts general.md, merged.md, disposition.md — 2026-12-09T23:41:58Z

## Parked

2026-12-09 at merge: PR #782 CI is red; refusing merge. check 'template-smoke' (run 48345937792) concluded failure.

### Restart note (2026-12-10 — fix Debug NU1605 and `ci (publish)` after `audit --fix`)

- `TimeWarp.Muundo.Conformance` `1.0.0-beta.6` restored cleanly from `nuget.org` in CI, and the `dev.cs` `IDE2000` issue is gone.
- Commit `17fb38331` (`chore(audit): apply ganda repo audit fixes`) bumped `TimeWarp.State*` (including `TimeWarp.State.DevTools.Wasm`) from `12.0.0-beta.21` → `12.0.0-beta.22`.
- `TimeWarp.State.DevTools.Wasm` `12.0.0-beta.22` requires `Microsoft.AspNetCore.Components.WebAssembly >= 11.0.1`, while `Directory.Packages.props` still pins `Microsoft.AspNetCore.Components.WebAssembly` (and `Microsoft.AspNetCore.Components.WebAssembly.Server`, etc.) at `11.0.0`.
- Because `web-spa.csproj` references `TimeWarp.State.DevTools.Wasm` in **Debug** only, Release `./bin/dev build` did not catch it, while CI failed on both:
  1. `template-smoke` (run `48345937792`, job `148454422731`): `error NU1605: Detected package downgrade: Microsoft.AspNetCore.Components.WebAssembly from 11.0.1 to 11.0.0` in `web-spa.csproj` and `web-spa-playwright-tests.csproj`.
  2. `ci (publish)` (run `48345937792`, job `148454422968`): `web-migrations-generate-migration-script` (`ef-tool-web-migrations` exited with code 1 during `aspire publish (compose)`).
- Fix pass scope: keep the `audit --fix` baseline (`TimeWarp.State*` `12.0.0-beta.22`), lift `Microsoft.AspNetCore.Components.WebAssembly` (and `.Server` / any matching `11.0.0` → `11.0.1` pins needed so Debug restore, `template-smoke`, and `ci (publish)` / `aspire publish` all pass cleanly), and verify:
  - `./bin/dev build` (Release) and Debug restore/build (`dotnet build timewarp-architecture.slnx -c Debug`)
  - `./bin/dev template-smoke`
  - `./bin/dev workflow --phase publish` (or `aspire publish` compose leg)
  - `./bin/dev test tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs`
  - `ganda repo audit` clean.
- Done 2026-12-10: the Components.WebAssembly family is pinned at 11.0.1. All of the gates above passed; the host audit step runs `ganda repo audit`. See ## Results.
