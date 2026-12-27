# Run the template smoke for every file that ships

## Description

The template package decides which files ship to generated apps. Two hand-kept lists decide when CI tests the template, and they miss some of those files. A change to one of them can merge without the template smoke. Pull request 885 changed only `.editorconfig` (besides its kanban files) and ran no smoke.

Findings: RR-template-03, from the repository review in task 663 (candidate T42).

## Propagation

template-only

## Evidence

The cited code was read on master at `201bac505` (2026-12-25), and the problem is still there.

- `timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj:24-94` is the real list of what ships.
- `.github/workflows/workflow.yml:77-94` (push filter) misses `.editorconfig`, `Directory.Build.targets`, `global.json`, `BannedSymbols.txt`, `aspire.config.json`, `.gitattributes`, `.gitignore`, `.envrc`, `unlicense.md`, `.tools/timewarp/dev-cli/dev.jsonc` and `.github/app-workflows/**`.
- `tools/dev-cli/services/workflow-path-classes.cs:110-114` (pull request smoke) misses `.editorconfig`, `Directory.Build.targets`, `global.json`, `BannedSymbols.txt`, `aspire.config.json`, `.gitattributes`, `.gitignore` and `unlicense.md`.
- Six excludes in `.template.config/template.json` match nothing in the package: `artifacts/**`, `goldens/domain-model/**`, `.github/workflows/**`, `tools/agent-identity-cli/**`, `tools/fix-analyzer-debug.reg` and `documentation/**`.

Read first: `kanban/to-do/663-repository-review-of-timewarp-architecture/repo-review/challenge/round-1/rr-template-03.md`. Each gives the full reasoning and the counterexamples already ruled out.

## Requirements

- Every file that ships starts the template smoke on a pull request and starts a run on a push to master.
- Two exceptions stay: a change that touches only skills runs no smoke, and a change that touches only `kanban/` starts no run.
- A test reads the package's items and fails when either list misses one, apart from those two exceptions. Generate a list from the package instead if that is simpler.
- Delete the six excludes. The generated app stays the same.

## Checklist

- [ ] Complete both lists and add the test. Show that it fails when one entry is removed.
- [ ] Delete the six excludes, and compare a generated app before and after. The file lists must match.
- [ ] Add a case to `tests/tools/dev-cli-tests/workflow-path-classes-tests.cs` for a change to `.editorconfig` alone.
- [ ] Run `dev template-smoke`.
- [ ] `dev build` has 0 warnings and 0 errors, the affected suites pass, and `ganda repo audit` passes.

## Notes

The stamped `.editorconfig` and `Directory.Packages.props` are added by build targets, not by plain items. The test has to include them.

## Session

- Created: 3410188 (2026-12-25)
