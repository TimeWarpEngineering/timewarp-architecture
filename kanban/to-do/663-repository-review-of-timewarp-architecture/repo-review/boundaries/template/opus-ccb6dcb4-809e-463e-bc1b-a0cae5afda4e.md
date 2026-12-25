# Boundary review: template

- Reviewer: claude-opus-5-6 / ccb6dcb4-809e-463e-bc1b-a0cae5afda4e
- Date: 2026-12-24
- Snapshot: 030c91b60 as re-recorded by drift 1. The source checkout was clean at `HEAD` bc91c56f2, and line numbers are from
  there. The identity comparison belongs to the launcher and was not repeated.
- Rubric: `tw-review-standards` (Evidence policy, Review rubric, Finding shape)
- Independence: one reviewer. The six earlier boundaries were reviewed by the same model in other sessions. This reviewer read
  the findings index before writing.

Short paths used below:

| Short | Path |
|-------|------|
| `PK` | `timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj` |
| `TJ` | `.template.config/template.json` |
| `CI` | `.github/workflows/workflow.yml` (this repository's workflow) |
| `ACI` | `.github/app-workflows/workflow.yml` (the workflow a generated app gets) |
| `DC` | `tools/dev-cli` |

Terms: the pack is the template NuGet package. The template smoke is `dev template-smoke`, which packs the template, generates an
app, and checks it.

## Summary

8 findings: 2 Violations and 6 Opportunities. The three that matter most:

- `dev db init`, a required first step for a default app, fails in a generated app. The pack leaves out the tool manifest that
  names `dotnet-ef`. The smoke misses it because it generates the app inside this repository, where the command finds this
  repository's manifest (RR-template-01).
- A generated app publishes this template's repository URL and Unlicense license as its own, in its OpenAPI document and its
  version dialog. A private org app does this today (RR-template-02).
- An app's production deploy never checks that CI passed for the commit it deploys (RR-template-05).

The parts that held up:

- The pack writes literal platform versions into the app's `Directory.Packages.props` and fails if it finds nothing to replace.
- Every tracked EF Core file that an app without postgres must not get is covered by a `(!postgres)` exclusion in `TJ`. A script found no gap.
- The filename grammar props are generated, and the membership guard fails the build on a file no rule matches.
- The release job publishes the packages CI already tested, and it checks the commit's CI run and its place on master first.
- CI skip markers are written only by same-repository runs whose gate passed.
- The app deploy job passes secrets as environment variables, never on a command line.
- `releasing.md` matches the parts of the workflow and release code that were read.

## Checks run

Read-only, apart from one targeted command. No build, test, or audit was run, and no app was generated.

- Targeted command for RR-template-01, in a new empty folder under `/tmp` that was removed afterwards. `dotnet tool restore`
  printed "Cannot find a manifest file" and exited 0. `dotnet tool run dotnet-ef migrations list` printed "Cannot find a tool in
  the manifest file that has a command named 'dotnet-ef'" and exited 1. The first command listed every parent folder it searched.
- Scripts over tracked files compared package pins with references, `TJ` exclusions with files, paths named in skills with
  files, and merges since 2026-10-15 with the CI path lists.
- Two org apps made from this template, `Crunchitfs/crunchit` and `timewarp-dev-tools-app`, were read, not changed.

## Findings

### RR-template-01
**Violation. `dev db init` and `dev db add-migration` fail in a generated app because the tool manifest is not packed.**

- Location: `PK:24-77`; `.config/dotnet-tools.json:12`; `tools/dev-cli/endpoints/db-add-migration-command.cs:85`;
  `tools/dev-cli/services/db-ef.cs:46`; `tools/dev-cli/services/template-smoke/template-smoke-runner.cs:100`
- Evidence: both commands run `dotnet tool restore` and then `dotnet tool run dotnet-ef`. `dotnet-ef` 11.0.1 is pinned only in
  `.config/dotnet-tools.json`, which the pack list does not contain. With no manifest, restore exits 0, so the restore check
  passes and the next command fails (see Checks run). `tw-architecture-start` (`SKILL.md:170`) and `readme.md:58` make
  `dev db init` a required step, and `AppFeatures.RequireMigrationHistory` (`tools/dev-cli/services/app-features.cs:51`) refuses
  run, publish, deploy, and add-migration until it has succeeded. `skills/tw-dotnet-diagnostics/SKILL.md:11` already says that a
  generated app does not get the manifest.
- Why the smoke passes: it does run `dev db init` (`tools/dev-cli/services/template-smoke/template-smoke-dev-cli.cs:205`), but
  the app sits under `artifacts/template-smoke`. The publish smoke uses `artifacts/template-publish-smoke`. `dotnet` searches
  parent folders, so it finds this repository's manifest.
- Trigger: produced. Generate a default app (web and postgres) outside this repository and run `./bin/dev db init`. The command
  is new since the last tag, `v2.0.0-beta.46`, so the next release would ship it. `add-migration` has the same gap today:
  neither org app has a manifest.
- Impact: a new default app cannot start through `dev run` until its owner works out that a tool manifest is missing.
- Fix: pack a manifest that holds `dotnet-ef`. Consider adding the diagnostics tools that `tw-dotnet-diagnostics` asks for.
- Recurrence: generate the smoke app outside the repository tree, or put a manifest with `"isRoot": true` at the smoke root so
  the search stops there. The smoke already does the same for `.editorconfig`.

### RR-template-02
**Violation. A generated app publishes the template's repository, contact, and license as its own.**

- Location: `source/Directory.Build.props:24-40`; `msbuild/open-api-document-metadata.props:10-20`;
  `source/foundation/foundation-server/open-api-document-info.cs:80`;
  `source/container-apps/web/projects/web-spa/features/application/modals/assembly-info/assembly-info-text.cs:57`
- Evidence: `source/Directory.Build.props` ships unchanged, with the author "Steven T. Cramer", this repository's URL, and
  `Unlicense`. `TJ:236` says repository URLs are left alone on purpose. That is right for links to TimeWarp packages, but these
  values describe the app. The build copies the URL and license into web-server and api-server, and `OpenApiDocumentInfo` writes
  them to `info.contact.url` and `info.license` in the OpenAPI document. The version dialog's repository link reads the same URL.
- Also shipped: the template's own `<Version>`, so a new app starts at a version such as 2.0.0-beta.47, and `unlicense.md`.
  Line 40 packs `assets/logo.png`, which the pack leaves out. An app that later packs a project would miss that file (not
  tested).
- Trigger: produced. `crunchit` is a private repository and still declares the TimeWarp URLs and the Unlicense.
  `timewarp-dev-tools-app` changed the URLs by hand and kept the author and license.
- Impact: a private product tells API readers that its interface is under a public-domain license and sends them to the wrong
  repository. No setup step was found that tells an owner to change these lines.
- Fix: give the app its own values. Emptying them is not enough: `FromAssembly` throws at startup when the URL is empty, so the
  contact and license should become optional or come from a template parameter. Start apps at a neutral version, drop
  `unlicense.md` from the pack or make it a choice, and name these lines in `tw-architecture-start`.
- Recurrence: a smoke check that no evaluated project property in a generated app names this repository, except package
  references.

### RR-template-03
**Opportunity. The list of files that ship is kept by hand in several places, and the copies disagree.**

- Location: `PK:24-126`; `TJ:32-78`; `CI:77-94`; `tools/dev-cli/services/workflow-path-classes.cs:110-114`
- Evidence: the pack list is the real one. Three other lists repeat part of it:
  - The master push filter in `CI` omits these packed files: `.editorconfig`, `Directory.Build.targets`, `global.json`,
    `BannedSymbols.txt`, `aspire.config.json`, `.gitattributes`, `.gitignore`, `.envrc`, `unlicense.md`, `.tools/**`, and
    `.github/app-workflows/**`.
  - `TemplateRootFiles`, which decides whether a pull request runs the template smoke, omits `.editorconfig`,
    `Directory.Build.targets`, `global.json`, `BannedSymbols.txt`, and `aspire.config.json`.
  - `TJ` excludes six paths the pack never includes: `artifacts/**`, `goldens/domain-model/**`, `.github/workflows/**`,
    `tools/agent-identity-cli/**`, `tools/fix-analyzer-debug.reg`, and `documentation/**`.
- Trigger: produced. Pull request #885 (merge 88eaf0a1a, 2026-12-23) changed only `.editorconfig` outside `kanban/`, and that
  file ships. By these rules the merge got no master CI run and the pull request got no template smoke. This is inferred from
  the path rules; the Actions history was not checked.
- Impact: a change to a shipped file can merge without the check that generates an app. A release from such a commit also needs
  a manual CI run first, as `releasing.md` says.
- Fix: add the missing files to the push filter and the smoke list, and delete the six dead exclusions.
- Recurrence: a dev-cli test that reads the pack items and fails when either CI list does not cover one.

### RR-template-04
**Opportunity. Documentation drift: shipped skills send app developers to files and commands an app does not have.**

- Location: `skills/tw-feature-placement/SKILL.md:207`; `skills/tw-aggregate-pattern/SKILL.md:213`;
  `skills/tw-web-api-contracts/SKILL.md:70`; `skills/tw-dev-cli/SKILL.md:93`; `skills/tw-dev-cli/workflow.md:31`
- Evidence:

  | Named in a shipped skill | Where | In a generated app |
  |--------------------------|-------|--------------------|
  | `dev regenerate-generated`, `goldens/` | `tw-aggregate-pattern:213,235,310`; `tw-feature-placement:23,224,416`; `tw-web-api-contracts:70` | not shipped |
  | `feature-filename-grammar.json` as the file to edit | `tw-feature-placement:207,432,434` | not shipped, so an app cannot extend the grammar this way |
  | Analyzer and foundation source paths | `tw-slice-isolation:221-222`; `tw-aggregate-pattern:463` | arrive as packages |
  | `dev template-smoke` | `tw-brand:146`; `tw-feature-placement:275`; `tw-deploy/references/release-deploy.md:28`; the co-located runfiles reference | not shipped |
  | `tools/dev-cli/dev.csproj` | `tw-dev-cli/SKILL.md:93-94` | exists nowhere; the CLI is a runfile |

  `tw-dev-cli/workflow.md` also describes a release that rebuilds and pushes, and "6 `TimeWarp.Foundation.*` packages". The
  release code publishes packages CI already tested, and there are 12 with the template.
- Trigger: produced. An agent in a generated app follows one of these skills.
- Impact: the agent runs a command that does not exist, or edits a file that is not there.
- Fix: mark the monorepo-only passages or move them out of the shipped skills. `tw-dev-cli` is identical to the copy in
  `timewarp-flow`, so that correction probably belongs there first.
- Recurrence: extend `dev lint-skills` to check that every path and `dev` command named in `skills/` exists in the generated app.

### RR-template-05
**Opportunity. The app's production deploy does not check that CI passed.**

- Location: `ACI:211-279`
- Evidence: the `deploy` job has no `needs` and no step that looks up a CI result. It runs for any published release and for any
  manual dispatch with `deploy` set. A search of the deploy code found no such check either. This repository's own release job
  does check the commit's CI run and its place on master.
- Trigger: produced by an ordinary mistake: a release published from a commit whose CI failed or never ran, or a dispatch from a
  feature branch.
- Impact: untested code reaches production and `dev deploy` migrates the database. The only gate is the optional reviewer rule
  on the Production environment, which each owner must set up.
- Fix: before the Azure login, require a successful `ci` run for the commit. Give the manual dispatch an explicit override for
  emergencies.
- Recurrence: a test over the workflow file that the deploy job contains the check.

### RR-template-06
**Opportunity. Every app receives package pins only this repository uses, and comments that no longer match the pins.**

- Location: `Directory.Packages.props:40-44`; `Directory.Packages.props:164-172`; `Directory.Packages.props:196-243`
- Evidence: a script found 20 pins whose only direct references are in folders the template leaves out. They are:
  - TimeWarp: `TimeWarp.Contracts`, `TimeWarp.Ramani.UseCases`, `TimeWarp.Ramani.Classes.Generators.Sources`,
    `TimeWarp.Muundo.Conformance`
  - Build and analyzers: `Microsoft.Build.Framework`, `Microsoft.NET.StringTools`, `Microsoft.CodeAnalysis.CSharp`,
    `Microsoft.CodeAnalysis.Analyzers`, `Microsoft.CodeAnalysis.CSharp.Analyzer.Testing`
  - Data and crypto: `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.InMemory`, `NBitcoin.Secp256k1`,
    `System.Formats.Cbor`, `System.Security.Cryptography.Pkcs`
  - Web: `Microsoft.Extensions.Http`, `FastEndpoints.OpenApi`, `Microsoft.AspNetCore.OpenApi`, `Microsoft.OpenApi`,
    `Scalar.AspNetCore`, `libphonenumber-csharp`

  `CentralPackageTransitivePinning` is not set anywhere, so a pin with no reference does nothing in an app. Six comments name an
  older version than the pin beside them:

  | Package | Comment | Pin |
  |---------|---------|-----|
  | MessagePack | 4.1.1 | 4.1.2 |
  | Microsoft.Extensions.AI | 11.0.1 | 11.1.0 |
  | TimeWarp.State.DevTools.Wasm | beta.22 | beta.26 |
  | TimeWarp.SourceGenerators | beta.17 | beta.23 |
  | TimeWarp.Nuru | beta.19 | beta.30 |
  | TimeWarp.Build.Tasks | beta.2 | beta.4 |

- Trigger: produced in every generated app.
- Impact: an owner maintains and upgrades pins that do nothing, and reads reasons that describe older versions.
- Fix: put the monorepo-only pins in a `templateRepository` region, and cut version history from the comments. Check each pin
  against a generated app first, because the script looked at direct references only.
- Recurrence: a smoke check that every pin in the generated `Directory.Packages.props` is referenced in that app.

### RR-template-07
**Opportunity. Leftover files and settings to delete.**

- Location: `read-oracle-logs.txt`; `oracle-ci-fix-1-20261213t232402022z.prompt.md`; `.agent/workspace/dependency-graph.md`;
  `.config/dotnet-tools.json:5`; `PK:21`; `ACI:48`; `tools/dev-cli/services/workflow-path-classes.cs:114`
- Evidence:
  - The first two root files are leftovers from an automated task run, added by 148ca4fa9.
  - `.agent/workspace/dependency-graph.md` names projects and paths that no longer exist.
  - Nothing outside `kanban/` and the manifest mentions `httprepl`.
  - `opencode.jsonc` and `.opencode/opencode.json` hold the same setting.
  - The old `.timewarp/` config path is still accepted in three places, though no tracked file uses it and the smoke rejects an
    app that contains `.timewarp/dev.jsonc`.
  - `spikes/overview.md` and `samples/.gitkeep` sit in folders with no code.
  - Nine images are not referenced by name in any tracked file outside `kanban/`: five `logo-no-*` files in
    `timewarp-templates/assets/` and four SVG files in `assets/`. They may be kept as brand sources.
  - `PackageReleaseNotes` is `TODO` in `timewarp-templates/source/timewarp-architecture-template/Directory.Build.props:11`.
    Whether it reaches the published package was not checked.
- Trigger: produced; the files are in the tree today.
- Impact: small. Readers and search results meet files that describe nothing current.
- Fix: delete them, after asking about the images. `.agents/skills` and `.claude/skills` are identical copies, but two tools may
  each need one, so they are not on the list.
- Recurrence: ignore `oracle-*.prompt.md` and similar run files in `.gitignore`.

### RR-template-08
**Opportunity. Documentation drift: four maintainer documents disagree with the tree.**

- Location: `evals/readme.md:38`; `.vally.yaml:11`; `AGENTS.md:75`;
  `documentation/developer/guides/edit-form-details-copy.md:44`
- Evidence:
  - `evals/readme.md` (lines 38, 45, 50, 93) uses `skills/web-api-contracts/`. The folder is `skills/tw-web-api-contracts/`, so
    the commands fail when copied.
  - `.vally.yaml` calls the `nightly` suite a "Weekly comprehensive run". No workflow runs it.
  - `AGENTS.md` says the class-model golden covers "Roles today". `goldens/domain-model/` holds 13 entries.
  - `edit-form-details-copy.md` says TimeWarp.State is pinned at beta.19. The pin is beta.26.
- Trigger: produced. A maintainer or agent follows the text.
- Impact: failed commands and wrong expectations. None of these files ship in the pack.
- Fix: correct the four documents. Remove version numbers and counts that the code already states.
- Recurrence: the path check proposed in RR-template-04 would also catch the `evals/readme.md` paths if it covered `evals/`.

## Cross-boundary notes

- `dev-cli`: RR-template-01 needs a change to where the smoke generates its app, and RR-template-03 needs one in
  `workflow-path-classes.cs`. That boundary should review the rest of the smoke with the parent-folder search in mind.
- `hosts`: RR-template-02 reaches the OpenAPI documents of web-server and api-server. The flag-off shapes behind RR-hosts-02 and
  RR-hosts-03 are not covered by the pull request smoke, which generates the default app only. The flag-off variants run nightly.
- `analyzers`: the shipped `skills/tw-web-api-contracts/references/route-grammar.md` says `{Name:string}` remains valid. That is
  the input behind RR-analyzers-01 and RR-analyzers-03, so their fix should change this text too.
- `payment`: `x402-sepolia-walkthrough.md` step 3 has a standard buyer pay, which is the path RR-payment-01 covers. RR-payment-14
  already tracks drift in that document.

## Accepted risks already recorded in code

- Fork pull requests run on hosted runners by a rule in `CI`. A fork can edit that rule, and the file names the repository's fork
  approval setting as the real gate. The setting itself was not checked.
- `TJ` leaves TimeWarp repository URLs alone so that links to TimeWarp packages stay correct. RR-template-02 disputes this only
  for the values that describe the app.

## Coverage

About 75 of 168 files were opened, some in part, against a budget of 60. The rest were skipped, reason `budget`.

- Read: the template definition and package project, both workflows, the setup action, the git hooks, the root build files,
  `msbuild/`, the shared targets under `source/container-apps/`, the tool configuration files, and five guides (two in part).
- Skills: `tw-architecture-start`, `tw-dev-cli`, and one deploy reference in full. Ten others in part.
- Skipped: `tw-blazor`, `tw-blazor-css-strategy`, `tw-blazor-layout`, `tw-csharp`, most deploy and contract references, skill
  evals and `skills/*/analysis/`, `evals/` fixtures, the vendored skills, `.idea/`, image contents, the baseline scripts and SQL,
  three guides, and the audit baselines.
- Unverified: behavior of a generated app, GitHub repository settings, and Actions run history.

Status: complete
