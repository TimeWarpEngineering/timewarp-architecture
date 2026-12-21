# Work: task 643

## Goal (implementer restatement)

- Move this repository's TimeWarp tool config and Ganda audit baselines from `.timewarp/` to `.tools/timewarp/`, following the TimeWarp tooling path migration specification, revision 2 (timewarp-flow blob `cfcfe8af0b830cce7e33a44af5bdc19ac3c87198`).
- Follow its Procedure: save the pinned `tools-timewarp-path-migration.sh` (blob `0e503cd45e4fc1e161820052f57c73676cb2a9af`) outside the checkout, run pre-checks P1 to P9, `ttp plan`, `ttp apply`, `ttp refs` and `ttp triggers` with only the Allowed updates edits, one commit, then post-checks Q1 to Q9; record Q10 (host) and Q11 (after merge) by kind.
- Move only the six mapped files, with unchanged bytes and mode. Change no key, value, or baseline entry.
- Leave Git hooks, `core.hooksPath`, every other `.timewarp/` file, the flat pilot paths, and every path ADR-0015 keeps where they are.
- On a `divergent`, `unreadable`, or `flat-pilot` row, a stopping `paths-ignore` filter, a failed pre-check, or a stopping match under Allowed updates, change nothing and end Blocked naming each path.
- When every row is `missing` or `migrated`, record `No product change: already current under repo change spec tools-timewarp-paths`.
- No package bump and no release.
- Under `## Results`, write `### Migration evidence`: the plan lines, then one line per check id with its kind and result.
- Recheck first that the six legacy paths are missing; done when `.timewarp/dev.jsonc`, `.timewarp/ganda.jsonc`, `.timewarp/suppression-baseline.json`, `.timewarp/line-cap-baseline.json`, `.timewarp/source-comments-baseline.json`, `.timewarp/region-annotations-baseline.json` are missing on the merged default branch.

## Notes

- Recheck: `.timewarp/` tracks `dev.jsonc`, `line-cap-baseline.json`, `suppression-baseline.json`; no `.tools/` directory. The change is needed.

## Results

Blocked before `ttp apply`, so no file moved. P9 matched the Allowed updates rule "Code, a test, a build item, or a script that reads or packs a legacy path => Stop. It needs its own change before the move." Two places read `.timewarp/dev.jsonc` directly. `ttp refs` misses both because its regex does not match a backslash path or a `Path.Combine` path:

- `timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj:48`: the build item `<Content Include="..\..\..\.timewarp\dev.jsonc" PackagePath="...\.tools\timewarp\dev-cli\..." />` packs the legacy path into the template. After the move, the pack would lose the generated app's `dev.jsonc`.
- `tests/tools/dev-cli-tests/workflow-path-classes-tests.cs:212`: `RepoBuildConfig_Should_SkipSkillPathsAndBuildTheSetupAction` reads `Path.Combine(RepoRoot(), ".timewarp", "dev.jsonc")`. After the move it would throw `FileNotFoundException`.

To unblock: make a separate change first so both read `.tools/timewarp/dev-cli/dev.jsonc` with a fallback to `.timewarp/dev.jsonc`, the way `workflow-path-classes.cs:114` and `template-smoke-dev-cli.cs` already do. Either a follow-up to task 641, which moved the other template writers, or a person approves folding those two edits into this task through `task.md`. Then resume this walk.

### Migration evidence

Spec: tools-timewarp-paths revision 2, sha256 1f9d7f453f3db99d3a0913feef6f1dd1ca35f7bbe73192802b8f5ae5082f5161 (page blob cfcfe8af0b830cce7e33a44af5bdc19ac3c87198, procedure blob 0e503cd45e4fc1e161820052f57c73676cb2a9af)
Plan (read-only `ttp plan`, exit 0; `ttp apply` not run because of the P9 stop):
plan .timewarp/dev.jsonc -> .tools/timewarp/dev-cli/dev.jsonc: legacy-only => move
plan .timewarp/ganda.jsonc -> .tools/timewarp/ganda/ganda.jsonc: missing => none
plan .timewarp/suppression-baseline.json -> .tools/timewarp/ganda/audit/suppression-baseline.json: legacy-only => move
plan .timewarp/line-cap-baseline.json -> .tools/timewarp/ganda/audit/line-cap-baseline.json: legacy-only => move
plan .timewarp/source-comments-baseline.json -> .tools/timewarp/ganda/audit/source-comments-baseline.json: missing => none
plan .timewarp/region-annotations-baseline.json -> .tools/timewarp/ganda/audit/region-annotations-baseline.json: missing => none
Checks:
- P1 ran: ganda 1.0.0-beta.40+22ec1a3cceac32d267826486346bf9ffc28bad68; `merge-base --is-ancestor 23859d8d` exit 0
- P2 ran: `Directory.Packages.props:33` pins TimeWarp.Nuru.DevCli 4.0.0-beta.26 (pass)
- P3 ran: origin/HEAD fd784ef4f tracks `.timewarp/dev.jsonc` 100644 9b0bf9a10d107b7f6d98a182de56956f5783ae69, `.timewarp/line-cap-baseline.json` 100644 11a5ba33e192b986c338d379804dc83e0a03a29b, `.timewarp/suppression-baseline.json` 100644 fc260bff35b2c97eda10df5e7ea2fd539cff4a42; nothing under `.tools/`
- P4 n/a: no `ganda.jsonc` tracked
- P5 not run: stopped at P9 (dev.jsonc declares buildPaths and nonBuildPaths, so probes apply on resume)
- P6 ran: `ganda repo audit --verbose` exit 0; analyzer-suppressions PASS (771, none above baseline); source-file-line-cap PASS; source-comments SKIP (off); region-annotations PASS; vscode-window-icon FAIL (Warning, unrelated)
- P7 ran: `ttp refs` matched `.github/app-workflows/workflow.yml:47-48`, `documentation/developer/guides/releasing.md:79`, `readme.md:62`, `create-role-tests.cs:15`, `app-ci-workflow-shape-tests.cs:26-27`, `workflow-path-classes-tests.cs:9,89-90,391-392`, `timewarp-architecture-template.csproj:41`, `template-smoke-dev-cli.cs:10,34,84,86`, `workflow-path-classes.cs:114`
- P8 ran: `ttp triggers` exit 0; `.github/workflows/workflow.yml` pull_request runs for every legacy path (no-filter); push skips both legacy and canonical paths (paths filter), so there is no `=> needs` and no `=> stop`
- P9 source review: STOP. A wider search (`.timewarp[/\\"]`) found `timewarp-architecture-template.csproj:48` (build item packs the legacy path) and `workflow-path-classes-tests.cs:212` (test reads the legacy path). Other matches: `releasing.md:79`, `create-role-tests.cs:15` and `workflow-path-classes-tests.cs:9` are comments or prose (replace on resume); the `.tools/` text in `workflow.yml`, `readme.md`, the csproj comment, `template-smoke-dev-cli.cs` and the tests is left unedited; `workflow-path-classes.cs:114` and `template-smoke-dev-cli.cs:84` already name both paths (no edit); `app-ci-workflow-shape-tests.cs:27` asserts the `.timewarp/**` filter that the spec keeps (no edit). No `ganda.jsonc`, so no `worktree.onCreate`.
- Q1-Q9 not run: no migration commit (stop at P9)
- Q10 host: none, the walk parks Blocked and opens no PR
- Q11 after merge: n/a, nothing merges

### How to validate

Smoke: `git grep -n -e '\.timewarp\\dev.jsonc' -e '".timewarp", "dev.jsonc"' -- timewarp-templates tests/tools`
Expect: the two stopping readers above. `git ls-files .timewarp` still lists the three legacy files, and no product file changed.

Gates: `./bin/dev build`, test files and `ganda repo audit --fix` were not run. The commit holds only this `work.md`, with no product change. P6 (`ganda repo audit --verbose`) ran on the unchanged tree (see above).

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 1f5d28ff-19b9-43b3-9beb-432535f2d57d, max-turns 500, Blocked — 2026-12-21T08:44:54Z

## Blocked

2026-12-21: Two places must stop reading the old `.timewarp/dev.jsonc` path before the move: the template csproj build item `<Content Include="..\..\..\.timewarp\dev.jsonc">` (timewarp-architecture-template.csproj:48) and the test at tests/tools/dev-cli-tests/workflow-path-classes-tests.cs:212, which reads Path.Combine(RepoRoot(), ".timewarp", "dev.jsonc"). Change both to read `.tools/timewarp/dev-cli/dev.jsonc` in a separate change (a follow-up to task 641), or a person approves folding those edits into task.md. Then resume this walk.
