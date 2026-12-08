# Round 1 — general
**Date:** 2026-12-08
**Scope reviewed:** `git diff master...HEAD` on `task/576-update-aspire-to-17-0-1-and-remove-stale-static` (84 files: 80 deletions, 3 product edits, `task.md`)

## Summary

The change moves `<AspireVersion>` to `17.0.1` and the `Aspire.Hosting.EntityFrameworkCore` pin to
`$(AspireVersion)-preview.1.26602.2`, keeps the `UnshareEnvironmentCallbacks` workaround and the
`ASPIRECOMPUTE003` suppression with refreshed comments, and deletes the 14 vendored Aspire 13.6.1
skill directories. The product edit is four lines of pins and comments, and every claim the keep
decisions rest on checks out against the restored packages. Risk is low. The one gap is in the
test record: two AppHost-booting suites the task names were left to CI.

The implementer restatement matches the task. No misread to record under `## Learnings`.

## What was checked

Diff scope:

- The 80 deleted files sit in exactly 14 directories: `aspire`, `aspire-deployment`, `aspire-init`,
  `aspire-monitoring`, `aspire-orchestration`, `aspire-project-v2-migration`, and `aspireify` under
  both `.agents/skills/` and `.claude/skills/`. No file outside those directories is deleted.
- `.agents/skills` and `.claude/skills` now hold only `dotnet-inspect` and `playwright-cli`.
  `skills/`, `.mcp.json`, `.opencode/`, `opencode.jsonc`, `.grok/`, and `kanban/backlog/` have no
  diff.
- `rg --hidden` over the tree (excluding `kanban/`) finds no remaining reference to the deleted
  skill paths or skill names.
- `.agents/` and `.claude/` are not in the template pack
  (`timewarp-templates/source/timewarp-architecture-template/timewarp-architecture-template.csproj`),
  so the deletion does not change a generated app. `Directory.Packages.props` and `source/**` are
  packed, and the record has `dev template-smoke` on the default variant. No `#if` region or
  template symbol changed, so `--matrix` is not called for.
- No `Aspire.Hosting.Azure.EntraId` reference was added.

Version sources:

- `Directory.Packages.props:17` is `17.0.1`; line 113 is `$(AspireVersion)-preview.1.26602.2`.
  Both versions are in the local package cache, which agrees with the recorded restore and build.
- The CI `Aspire.Cli` install reads `<AspireVersion>` (`.github/actions/setup-ci/action.yml:136-148`),
  so it follows the bump with no workflow edit. The only `17.0.0` text left outside test fixtures is
  the history note at `Directory.Packages.props:110` ("Stable since Aspire 17.0.0").

Keep decisions (read-only inspection of the restored packages; no gate was run):

- `ilspycmd -p` on `Aspire.Hosting.EntityFrameworkCore.dll` for `17.0.0-preview.1.26567.5` and
  `17.0.1-preview.1.26602.2`, then `diff -rq`: the two decompiled trees differ only in
  `Properties/AssemblyInfo.cs`. `EFResourceBuilderExtensions` still passes web-server's own
  `EnvironmentCallbackAnnotation` instances to the tool resource with `WithAnnotation(item, …)`.
- `ilspycmd -t Aspire.Hosting.ApplicationModel.EnvironmentCallbackAnnotation` on `Aspire.Hosting.dll`
  17.0.0 and 17.0.1: identical, `EvaluateOnceAsync` included.
- `rg -a -c ASPIRECOMPUTE003` on `Aspire.Hosting.dll` 17.0.1: the diagnostic id is still in the
  assembly, so the registry API is still experimental.

So the workaround is still needed and the suppression is still required, as the record says. The
new Design sentence in `postgres-resources.cs:61-62` is inside the Design region and is accurate.
The three comment edits in `publish-target.cs` are accurate. The `#pragma` at line 215 is unchanged
apart from its version text; it suppresses a preview-API diagnostic around the two calls that use
that API, and the task asked for it to stay while the API is preview.

Version bump:

- `dev check-version` reports `2.0.0-beta.37` as released and the implementer left `<Version>` alone.
  That matches earlier dependency changes: the Aspire 17 migration (`b92520f13`) and the two
  SourceGenerators pin bumps (`743b11620`, `2b3b626a8`) did not touch `source/Directory.Build.props`.
  The check runs in the release pipeline (`workflow-template-release.cs`), not on a pull request.
  Not a finding.

Local CLI:

- The task guardrail names `dotnet tool update -g Aspire.Cli --version 17.0.1` and `aspire setup`.
  The record says the CLI on this machine comes from mise and reports `17.0.1+81f56a6b6`. The
  guardrail's purpose (local build, test, and template-smoke match `<AspireVersion>`) is met, the
  deviation is written down, and it is machine state outside the diff. Not a finding.

## Issues

### Issue 1 — Severity: suggestion
- File: kanban/in-progress/576-update-aspire-to-17-0-1-and-remove-stale-static-aspire-skill-copies/task.md (`## Results`, Gates)
- Description: The task checklist names four suites to run. The record has two. `api-server-integration-tests`
  and `web-spa-integration-tests` were not run, and both boot the AppHost through
  `Aspire.Hosting.Testing`. `aspire-tests` was run as four files (ingress-smoke, postgres-volume-model,
  kubernetes-publish, compose-publish), not as the project. The restatement's last criterion says
  "the Aspire AppHost-booting suites pass" with no qualifier. The record is honest about this: the
  two boxes are unchecked and the Gates list says CI runs them.
- Suggestion: Either run the two projects and record the result, or leave them to CI's
  `ci (integration)` leg and say so. That leg runs the whole integration group
  (`*-integration-tests` and `aspire-tests`) on this pull request, because `Directory.Packages.props`
  is a host path in `tools/dev-cli/services/workflow-path-classes.cs:90`, and it is part of the
  required `ci` check.
- Status: open
