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

Add one test project that pins TimeWarp.Muundo.Conformance (GitHub Packages only, so add the
feed, its source mapping, the CI credential, and `packages: read`). In it, declare a Ramani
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

- [ ] Conformance package pinned in a test project; restore works locally and in CI
  (local restore works; CI is unproven until the PR runs, see Q8)
- [x] Package model declared from documented rules; open questions in Notes
- [x] Conformance test passes on this solution
- [x] Existing violations fixed or listed with a follow-up (none found)
- [x] Run time and TWA0009 overlap recorded
- [x] Muundo and Ramani friction recorded
- [ ] PR open, CI green

## Review

- Round 1: Done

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
- Q8. A public repo on private packages. TimeWarp.Muundo, TimeWarp.Muundo.Roslyn,
  TimeWarp.Muundo.Conformance, and TimeWarp.Ramani.Packages are private GitHub packages, linked
  to private repos. timewarp-architecture is public. CI's GITHUB_TOKEN can read them only if
  each of the four packages grants this repo Actions access (package settings → Manage Actions
  access → add timewarp-architecture with Read). I could not check that grant from the API. If
  PR CI fails restore with 401, 403, or NU1301 on those ids, that grant is the fix. Fork pull
  requests, and anyone outside the org, cannot restore the solution either, because the test
  project is in the slnx and `dev build` builds it. Is that acceptable for this public template
  repo?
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
TimeWarp.Muundo.Conformance 1.0.0-beta.3. Every allowed edge carries its basis: a documented rule,
or an open question in Notes, where it stays allowed as the code has it. The edges a documented
rule refuses are listed with their source: contracts → domain, web-ids → anything but the
[TypedId] generator, aspire-app-host → the servers, and any project but web-server → the xAI
client. A test checks that the model refuses each one, and a mutation check showed a refused edge
reported with rule, file, and line. The current code breaks no documented rule.
The Muundo and Ramani.Packages ids restore from GitHub Packages:
- the root `nuget.config` adds that source with a mapping (it is not in the template pack)
- CI's ci-group and pack-only jobs get `packages: read` and `NuGetPackageSourceCredentials_github-timewarp`
- the dev CLI fills that credential from `gh auth token` for build, test, and workflow; this runs only in the template repository

The solution check takes about 2.5 min. Almost all of that is Muundo's namespace reader compiling
the solution. Notes cover the run time, the TWA0009 overlap, nine questions, and eleven Muundo or
Ramani friction items. Risk: the four packages are private and this repo is public, so CI restore
needs each package to grant this repo Actions access (Notes Q8).

Gates:
- `./bin/dev build`: PASS, 0 errors, 0 warnings (96.6 s)
- `./bin/dev test tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs`: PASS, 2 class runs, 4 tests (Model_Given_ 5.9 s, Solution_Given_ 141.3 s; the check itself 139.4 s, 0 refused, 770 unclaimed names reported as warnings)
- `./bin/dev test tests/tools/dev-cli-tests/app-features-tests.cs tests/tools/dev-cli-tests/app-ci-workflow-shape-tests.cs`: PASS, 4 classes (these read the edited template.json)
- `./bin/dev deps check`: not run; this dev CLI has no `deps` verb
- The new dev CLI service (`github-packages-restore.cs`) has no test file. It is the same shape as timewarp-muundo's.

### How to validate

Smoke:
1. `./bin/dev build`
2. `./bin/dev test tests/architecture/architecture-conformance-tests/architecture-conformance-tests.cs`
3. Mutation: delete the `new("WebApplication", "WebDomain", LayerQuestion),` line from
   `architecture-package-model.cs`, then run step 2 again.
4. In the PR's CI, check that ci (fast) restores TimeWarp.Muundo.Conformance.

Expect:
1. The build is clean, with 0 warnings.
2. Model_Given_ (3 tests) and Solution_Given_ (1 test) pass. The log prints
   `Conformance check: ~140s, 0 refused, 770 unclaimed names (warnings).`
3. Solution_Given_ fails with `WebApplication -> WebDomain refused by PK010 at
   source/container-apps/web/projects/web-application/web-application.csproj:26`.
4. Restore succeeds. If it fails with 401, 403, or NU1301 on the Muundo or Ramani.Packages ids,
   grant timewarp-architecture Actions access on those four packages (Notes Q8).

### Review

Round 1, effort 3, roster general (grok session `01a25a48-1d7c-7623-abcc-75519a20853d`). Counts: bug 0, suggestion 0, nit 0, all statuses 0. Disposition: clean. No wontfix and no escalation. Paths: `review/review-framework.md`, `review/round-1/merged.md`, `review/disposition.md`.

## Session

- Created: b1db3890-f0c7-446c-8e70-d40ea6d46ad0 (2026-12-09)
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 3d6b8d7b-307a-4ded-866c-1d05eba70909, max-turns 500, Done — 2026-12-09T10:10:01Z
- Review oracle: grok session 01a25a48-1d7c-7623-abcc-75519a20853d (2026-12-09), effort 3, roster general, round 1, disposition clean
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a25a48-1d7c-7623-abcc-75519a20853d, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-09T10:18:48Z

## Parked

2026-12-09 at merge: PR #782 CI is red; refusing merge. check 'ci (integration)' (run 48280477845) concluded failure; check 'ci (publish)' (run 48280477845) concluded failure.

### Restart note (2026-12-09 — switched to public nuget.org packages)

- `TimeWarp.Pele` `1.0.0-beta.7`, `TimeWarp.Taratibu` `1.0.0-beta.21`, `TimeWarp.Ramani.Packages` `1.0.0-beta.29`, and `TimeWarp.Muundo` / `.Roslyn` / `.Pele` / `.Conformance` `1.0.0-beta.6` are all now public on `nuget.org` (Q8 resolved).
- PR #782 CI failed on two issues:
  1. `401 Unauthorized` restoring private `TimeWarp.Muundo.Conformance` from GitHub Packages.
  2. `template-smoke`: `SmokeDefault/tools/dev-cli/dev.cs(18,1): error IDE2000: Avoid multiple blank lines` caused by stripping the `#if templateRepository` block added in `tools/dev-cli/dev.cs`.
- Fix pass scope: bump `TimeWarp.Muundo.Conformance` → `1.0.0-beta.6` in `Directory.Packages.props`, remove root `nuget.config`, `tools/dev-cli/services/github-packages-restore.cs`, the `dev.cs` `#if templateRepository` block, its `template.json` exclusion, and the `.github/workflows/workflow.yml` GitHub Packages credential/permission edits; update `## Results` / Q8; reinstall `./bin/dev`; verify `./bin/dev build`, conformance tests, and `./bin/dev template-smoke` pass cleanly.
