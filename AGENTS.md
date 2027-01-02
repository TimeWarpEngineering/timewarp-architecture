# AGENTS.md

Guidance for coding agents in this repository. `CLAUDE.md` includes this file (`@AGENTS.md`).

This repository is the `dotnet new timewarp-architecture` template. Root `source/` and `tests/`
are the template content (`.template.config/`). `timewarp-templates/` packs that content as a
NuGet template. A change here ships to every generated app. This file is the monorepo agent
guide and is not in the pack. Generated apps get `skills/`, the dev CLI (`tools/dev-cli/`), and CI (`.github/`: the app workflow,
whose source is `.github/app-workflows/workflow.yml`, and `.github/actions/setup-ci`).
Its template-only parts are excluded in `template.json` or sit in `templateRepository` regions,
which generation strips.

Feature flags `api`, `grpc`, `web`, `yarp`, and `postgres` are preprocessor switches. Leave
`<!--#if (flag)-->` and `#if flag` regions intact (TWA0008 / TWA0010). Counter and analytics
ship in every app. Removing one is `tw-slice-isolation`.

## Hard rules

- Never give calendar estimates (hours, days, weeks, sprints). Say scope, dependencies, and
  proof gates. Do not invent token or agent-hour budgets. Kanban tasks have no Estimate field
  (`tw-kanban`).
- `dev build` is 0 warnings and 0 errors. Warnings are errors.
- Tests are Jaribu and Shouldly. Do not add Fixie, xUnit, NUnit, MSTest, FluentAssertions,
  MediatR, or Tailwind.
- Mediator calls use TimeWarp.Mediator. A contract request implements `IQuery<…>`, `ICommand<…>`, or
  `IIdempotentCommand<…>` over `OneOf<Response, SharedProblemDetails>`. New contracts add `[Operation]` from
  the `TimeWarp.Contracts` package. Its pin in `Directory.Packages.props` is its own version line
  (TWA0035 suggests it; `tw-web-api-contracts`).
- Purpose regions are analyzer **TWA0004** (every source file; generated code is exempt).
  `tw-agent-context-regions` uses that id. Maintenance rule: that skill.
- A C# comment is allowed only inside a file's Purpose, Design, or Open Questions region, and `///` is not an exception (TWA0053, TWA0054).
- When two things must agree, generate one from the other or add a build check.
- Work that changes this repo is a kanban task (`tw-kanban`). Do not hand-number task files.

## Stack

.NET 11 (SDK pin is `global.json`), C# latest, nullable on. Blazor WebAssembly and
TimeWarp.State. FastEndpoints generated from contracts (`tw-web-api-contracts`). FluentUI v5
and plain CSS (`tw-blazor-css-strategy`). Aspire. EF Core when `postgres` is on.

## Where to look

| Question | Home |
|----------|------|
| Build, run, test, database | `dev --capabilities` and `tw-dev-cli`. A targeted test run is `./bin/dev test --project <name> --filter-class <substring>` (also `--filter-method`; never raw `dotnet test <csproj>` from the root). `dev run` starts Aspire. The Aspire CLI must match `<AspireVersion>` in `Directory.Packages.props` (`tw-deploy`). |
| Before a PR | `tw-pr`. Gates in this repo: `ganda repo audit`; `dev check-version` when shipping the template or packages (the version is set in one place, `<Version>` in `source/Directory.Build.props`, and nothing else is bumped by hand: the template package and the platform pins in root `Directory.Packages.props` read it, and the template pack writes the literal into a generated app's pins; `ci (fast)` and the release run fail on a literal pin here, and `dev template-smoke` fails on a generated app pin that is not the literal); `dev build`; `dev template-smoke` when template output changes (the PR gate runs full smoke on SmokeDefault and builds SmokeNoPostgres; add `--matrix` for `#if flag` or template-symbol changes, since CI runs the flag-off matrix nightly); `dev lint-skills` when `skills/` changes (including a skill's `evals/eval.yaml`). That verb runs the same vally lint CI runs, at the `@microsoft/vally-cli` pin in `tools/dev-cli/vally-cli.version`. `dev check-client-names` searches tracked files for the tokens in `documentation/developer/client-names.txt` (it also runs at the start of `dev build`, which CI's `ci (fast)` job runs, and at the start of `dev lint-skills`, which the skill-lint job runs for a skills-only PR). `dev check-analyzer-exceptions` checks the shipped suppression inventory, and `dev build` runs that check in every app. The search skips `documentation/`, `kanban/`, and `skills/*/analysis/`. The name list stays in `documentation/`, so it is not a hit and is not packed. Branch and merge: `tw-git`. |
| File and type names | `tw-csharp`. `.cs` kebab is **TW0001** (warning, so the build fails). Feature filenames: `tw-feature-placement`. |
| Where a file goes | `tw-feature-placement`. Slice boundaries: `tw-slice-isolation`. |
| Contracts and browser-protocol endpoints | `tw-web-api-contracts` |
| Razor, actions, outcomes | `tw-blazor`, `tw-blazor-layout` |
| Brand (name, logo, icons, colors, dark variants) | `tw-brand`. One `BrandOptions` section in web-server configuration; component CSS reads role tokens only. |
| Opt-in tenancy, organization ownership, tenant brand | `tw-tenancy`. Accepted design from task 729. The flag lands in task 729-001. why: task 729 review M7 |
| Business audit trail (who, on whose behalf, which version) | `tw-audit-trail`. Accepted design from task 749. The table lands in 749-001, role and scope replaces in 749-002, and the enqueue copy in 749-003. Logs and the job table are not the trail. why: task 749 |
| Aggregates | `tw-aggregate-pattern` |
| Tests | `tw-jaribu` for the framework. Co-located runfiles, C-create / C-share, host lanes, the shared `InteractiveHtmlRenderer` page-test host, and selecting several classes in one run (one Aspire boot): `skills/tw-feature-placement/references/co-located-jaribu-runfiles.md`. `./bin/dev test <file>` runs the test classes in one file (a Playwright test file too), and CI runs the Playwright suite only nightly. |
| Deploy | `tw-deploy` |
| Runtime performance (CPU, allocations, heap) | `tw-dotnet-diagnostics` |
| Release cut | `tw-release`. Maintainer notes: `documentation/developer/guides/` (not packed). |
| Diagnostics TWA / TWE / SG | The build message, plus `AnalyzerReleases.Unshipped.md` under `source/analyzers/timewarp-architecture-convention-analyzers/` and `source/analyzers/timewarp-architecture-analyzers/`. Retired ids are commented there. Generic style ids TWA0004, TWA0023, and TWA0038 are reported by `TimeWarp.SourceGenerators` (1.0.0-beta.13 and later; pin in `Directory.Packages.props`). The split rule and the next free TWA id are in the header of the convention analyzers' `AnalyzerReleases.Unshipped.md`. |
| Platform NuGet vs project reference | Root `Directory.Build.props`, `Directory.Packages.props`, and `msbuild/timewarp-platform-packages.props`. |

<!-- why: task 726-001 review M3, platform pin counts drift as packages are added. -->

## Generated files

`dev regenerate-generated` (or `dotnet run tools/dev-cli/dev.cs -- regenerate-generated`) rewrites
three sets of checked-in files. Commit what it writes.

- **Feature filename grammar.** From
  `source/analyzers/timewarp-architecture-convention-analyzers/feature-filename-grammar.json` it
  writes `feature-filename-grammar.g.cs` beside it and
  `source/container-apps/{web,api,grpc}/msbuild/feature-filename-grammar.g.props`. The generator is
  `tools/dev-cli/services/feature-filename-grammar-generator.cs`. The build does not run it.
- **Ingress prefixes.** `IngressRoutePrefixGenerator` emits `WebServerApiRoutePrefixes` when `yarp`
  and the Aspire AppHost compile. The checked-in copy is
  `goldens/ingress/WebServerApiRoutePrefixes.g.cs`. Ordering is in the generator Design region.

- **Class-model golden.** The domain and EF mapping generators' output for each `-model.cs` class
  model (Roles today), written from the web-domain and web-infrastructure build to
  `goldens/domain-model/<model>/` (`tw-aggregate-pattern`, Model-sourced aggregate).

`dev workflow --phase test --group fast` (CI's `ci (fast)` job) runs that command, then fails on
any diff or untracked file under `goldens/ingress`, `goldens/domain-model` or the four grammar
outputs. A failure means a file was edited by hand, or the grammar JSON, a web-contracts
`[ApiRoute]`, a class model or a domain generator changed without a regenerate: re-run the
command and commit, or fix the generator if the new text is wrong. The `[Offerable]` offer-record
generator was removed in task 282 and has nothing to regenerate.

Repo skills under `skills/` ship in generated apps. `skills/*/analysis/` does not.
`documentation/` is maintainer-only and is not packed. A live rule belongs in the skill that
owns it or in a Design region.
