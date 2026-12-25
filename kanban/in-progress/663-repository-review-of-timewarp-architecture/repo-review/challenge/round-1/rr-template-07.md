# RR-template-07 by grok-4.7 (reviewer-grok)

I'll judge RR-template-07 against the review standard, the finding's evidence, and the cited code. Reading those sources first.

The finding bundles several leftover-file claims. I'll check each against the master tree and the review rubric.

The finding lists several leftovers. I'll check each one in the master tree, including the `.timewarp` paths and the duplicate settings.

RR-template-07 Revise
The bundle is only partly true on master at bc91c56f2. Four items are real leftovers. The remedy also deletes files and settings the build and the dev CLI still require.

These hold:

- `read-oracle-logs.txt` and `oracle-ci-fix-1-20261213t232402022z.prompt.md` were added by 148ca4fa9. The first names a log; the second is a finished CI-fix prompt for head 511361827. Neither is on the template pack list. `.gitignore` ignores `oracle-*.log` and does not ignore `oracle-*.prompt.md` or `read-oracle-logs.txt`.
- `.agent/workspace/dependency-graph.md` is still tracked. `.gitignore` ignores `.agent/workspace/*` except `overview.md`, which is the file that remains. The graph names `Common.Contracts` and `Source/Common/…`. Those projects are gone. Only old kanban cards cite the graph.
- `microsoft.dotnet-httprepl` is pinned at `.config/dotnet-tools.json:5`. Outside `kanban/`, nothing names `httprepl`.
- `PackageReleaseNotes` is `TODO` at `timewarp-templates/source/timewarp-architecture-template/Directory.Build.props:11`. That file is the template package project's props. No later property clears it, and the project sets `GeneratePackageOnBuild`. Pack writes that text into the `TimeWarp.Architecture` nuspec. The finding left this unchecked.

Counterexamples to "delete them":

- `samples/.gitkeep` is the only tracked file under `samples/`. `verify-samples-command.cs:5-7` and `:55-59` say a missing `samples/` directory is an error because the placeholder is part of the template. This repository still requires `verify-samples` (task 661). Removing the file makes that command exit 1. `spikes/overview.md` is the matching empty-folder note; it states no current fact that is wrong.
- `.github/app-workflows/workflow.yml:48` keeps `.timewarp/**`, and `app-ci-workflow-shape-tests.cs:21-28` requires that glob beside `.tools/**`. Task 641 kept the glob for existing apps. `workflow-path-classes.cs:114` lists `.timewarp/dev.jsonc`, and `workflow-path-classes-tests.cs:90` and `:394` require that path to count as a template and build path. No tracked file is `.timewarp/dev.jsonc`; the canonical file is `.tools/timewarp/dev-cli/dev.jsonc`. The smoke rejection at `template-smoke-dev-cli.cs:92-95` stops a generated app from receiving a legacy copy. It does not retire those two classifiers.
- `opencode.jsonc` and `.opencode/opencode.json` both set the Aspire MCP. OpenCode merges the root file and then `.opencode/opencode.json`, which wins on a clash. Task 576 keeps both. Deleting both removes the server. The same reason the finding already leaves `.agents/skills` and `.claude/skills` in place applies here.
- The five `logo-no-*` files and the four root SVGs have no filename reference outside `kanban/`. `logo.png` and `timewarp-templates/assets/logo.svg` are referenced and are correctly off the list. The unreferenced nine stay brand sources until someone confirms otherwise.

Corrected claim: Opportunity. Delete `read-oracle-logs.txt`, `oracle-ci-fix-1-20261213t232402022z.prompt.md`, and `.agent/workspace/dependency-graph.md`. Remove the `httprepl` pin. Remove the `DevConfigPath` fallback at `timewarp-architecture-template.csproj:21` and the matching read at `workflow-path-classes-tests.cs:214`, now that the packed file is `.tools/timewarp/dev-cli/dev.jsonc`. Replace or remove `PackageReleaseNotes` so the template package does not publish `TODO`. Ignore `oracle-*.prompt.md` and `read-oracle-logs.txt`. Leave `samples/.gitkeep`, `spikes/overview.md`, the app workflow's `.timewarp/**` path, the `WorkflowPathClasses` legacy entry, and both OpenCode configs in place. Ask before deleting the nine images.

Trigger: produced. Those four leftovers are in the tree today. Impact: search hits a dead graph and a finished oracle prompt; `dotnet tool restore` installs an unused tool; the published template package's release notes are `TODO`. Deleting the other listed items breaks `verify-samples`, the app CI shape test, or OpenCode's Aspire MCP.
ORACLE_RESULT: Done

Status: complete
