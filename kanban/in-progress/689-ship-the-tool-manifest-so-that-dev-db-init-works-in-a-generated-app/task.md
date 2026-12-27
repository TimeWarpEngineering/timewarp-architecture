# Ship the tool manifest so that dev db init works in a generated app

## Description

A new app with default options must run `dev db init` before its first start. That command needs `dotnet-ef`, and the template does not ship the tool manifest that provides it. The command fails, and `dev run`, publish and deploy then refuse to start. The template smoke does not notice, because its app is generated inside this repository and finds this repository's manifest.

Findings: RR-template-01, from the repository review in task 663 (candidate T43).

## Propagation

required

## Depends on

- 688

## Evidence

The cited code was read on master at `201bac505` (2026-12-25), and the problem is still there.

- `timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj:24-75` never packs `.config/dotnet-tools.json`, which is the only pin of `dotnet-ef`.
- `tools/dev-cli/endpoints/db-add-migration-command.cs:85-114` runs `dotnet tool restore`, which exits 0 without a manifest, and then `dotnet tool run dotnet-ef`, which fails.
- `tools/dev-cli/services/app-features.cs:51-57` refuses to continue until migrations exist.
- `tools/dev-cli/services/template-smoke/template-smoke-runner.cs:100` generates the smoke app under `artifacts/template-smoke`, below this repository's manifest.

Read first: `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-template-01.md`. Each gives the full reasoning and the counterexamples already ruled out.

## Requirements

- A generated app with web and Postgres contains `.config/dotnet-tools.json` with `dotnet-ef` pinned, and `dev db init` works from a new folder with no other setup.
- The shipped manifest does not include `httprepl`. `skills/tw-dotnet-diagnostics` says that an app adds the diagnostic tools itself; keep the skill and the manifest in agreement.
- The `dotnet-ef` version has one source, or a check fails when the shipped version differs from this repository's.
- An app without web or Postgres does not receive an unused manifest.
- The smoke app cannot see this repository's manifest, so the smoke proves what a user gets.
- `dev db init` and `dev db add-migration` name the missing manifest when there is none.

## Checklist

- [ ] First isolate the smoke app from this repository's manifest, and record that `dev db init` fails there.
- [ ] Ship the manifest, and record that the same smoke passes.
- [ ] Add the new file to the lists that 688 completes. Its test should demand this.
- [ ] Run `dev template-smoke --matrix`, because the file depends on template flags.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

- Task 662 extends the same smoke with the checkout test files. The two do not depend on each other; whichever lands second merges.
- Until this ships, a user can work around it by creating a manifest with `dotnet new tool-manifest` and installing `dotnet-ef` in it.

## Session

- Created: 3428360 (2026-12-25)
