# Update Aspire to 17.0.1 and remove stale static Aspire skill copies

## Description

Review of the [Aspire 17.0 release notes](https://aspire.dev/whats-new/aspire-17/#-upgrade-to-aspire-170)
and the [Aspire 17.0.1 release notes](https://github.com/microsoft/aspire/releases/tag/v17.0.1)
against this repository shows that task 498 (2026-11-22) already completed the core Aspire
13.6.5 → 17.0.0 migration (`<AspireVersion>17.0.0</AspireVersion>`, `Microsoft.NET.Sdk` +
`Aspire.Hosting.AppHost` + `Aspire.Hosting.Dotnet` for `ASPIRE012`, CLI bundle enabled for
`ASPIRE013`, `AddDotnetProject` everywhere + `TWA0007`, stable `Aspire.Hosting.Kubernetes`,
`.AsOptional()` on empty optional Entra parameters, CI `setup-ci` installing `Aspire.Cli` at
`<AspireVersion>`, and `dev run`/`publish`/`deploy`/`deprovision` requiring CLI ≥ 17.0).

Two follow-ups remain from the 17.0 / 17.0.1 releases:

1. **Bump Aspire from `17.0.0` to `17.0.1` (released 2026-12-04).**
   - `Directory.Packages.props`: `<AspireVersion>17.0.0</AspireVersion>` → `17.0.1`. This moves
     all `$(AspireVersion)` pins (`Aspire.Hosting.AppHost`, `Aspire.Hosting.Dotnet`,
     `Aspire.Hosting.Yarp`, `Aspire.Hosting.PostgreSQL`, `Aspire.Hosting.Docker`,
     `Aspire.Hosting.Azure.AppContainers`, `Aspire.Hosting.Azure.PostgreSQL`,
     `Aspire.Hosting.Kubernetes`, `Aspire.Hosting.Testing`) and the CI `setup-ci` `Aspire.Cli`
     install in step.
   - `Directory.Packages.props`: `Aspire.Hosting.EntityFrameworkCore`
     `$(AspireVersion)-preview.1.26567.5` → `$(AspireVersion)-preview.1.26602.2`.
   - `source/container-apps/aspire/projects/aspire-app-host/postgres-resources.cs`: check whether
     the `UnshareEnvironmentCallbacks` workaround (lines 54–61, 247, 267–283) is still needed on
     `Aspire.Hosting.EntityFrameworkCore` `17.0.1-preview.1.26602.2`. Drop it if upstream fixed
     the shared `EnvironmentCallbackAnnotation` snapshot bug and all AppHost-booting suites pass
     without it; otherwise keep it and update the preview version noted in the Design region.
   - `source/container-apps/aspire/projects/aspire-app-host/publish-target.cs`: verify whether
     `ASPIRECOMPUTE003` (`AddContainerRegistry` / `WithContainerRegistry`, line 215) is still
     required on `17.0.1` (expected: yes, still preview; refresh the inline comment if it still
     names `Aspire 13.6`).
   - Relevant `17.0.1` fixes for this stack: coordinated Windows Blazor WebAssembly build fix
     (`#22576`), `dotnet test` Microsoft.Testing.Platform fix for `Aspire.Hosting.AppHost` test
     apps (`#22444`), `$(AspireHostingSDKVersion)` property on package-based AppHosts (`#22636`),
     DCP `0.27.5` container network tunnel recovery (`#22482`), and PostgreSQL EF Core
     integrations moving from RC to stable Npgsql EF Core `11.0.0` on .NET 11 (`#22797`).

2. **Remove stale Aspire 13.6.1 static skill copies in `.agents/skills/aspire*` and `.claude/skills/aspire*`.**
   - Aspire 17.0 replaced embedded static skill folders with the `aspire@aspire-skills` plugin
     from `microsoft/aspire-skills`.
   - `aspire doctor` currently warns on all 14 committed directories (`aspire`, `aspire-deployment`,
     `aspire-init`, `aspire-monitoring`, `aspire-orchestration`, `aspire-project-v2-migration`,
     `aspireify` under both `.agents/skills/` and `.claude/skills/`).
   - Those committed copies are Aspire 13.6.1 snapshots from task 310 and still teach obsolete
     patterns (`Aspire.AppHost.Sdk`, `ASPIREDOTNETPROJECT001`, `ASPIREJAVASCRIPT001`,
     `ASPIRETERMINAL001`).
   - Delete those 14 static Aspire skill directories from the repository.
   - Keep `.agents/skills/dotnet-inspect`, `.agents/skills/playwright-cli`, repo-owned `skills/`,
     and the MCP configurations (`.mcp.json`, `.opencode/opencode.json`, `opencode.jsonc`,
     `.grok/config.toml`).
   - Do **not** run `aspire agent init` against global user harness configs (`~/.claude/settings.json`,
     `$CLAUDE_CONFIG_DIR/settings.json`, `~/.gemini/config/*`, `~/.agents/skills`) — global
     harness configuration is managed by `timewarp-flow`.

### Guardrails

- Update the local machine Aspire CLI via the official tool command
  (`dotnet tool update -g Aspire.Cli --version 17.0.1`, then `aspire setup`) so local build,
  test, and `template-smoke` match `<AspireVersion>`.
- Do not add `Aspire.Hosting.Azure.EntraId` (preview; Entra stays unwired by default via explicit
  publish parameters across compose/k8s/ACA).
- Do not modify `kanban/backlog/277-*` (WSL containers `wslc` spike) in this task; it is tracked
  separately.
- Do not run `dev run` inside a worker walk (worktree AppHosts share user secrets); validate with
  the AppHost-booting test suites and document `dev run` under How to validate.

## Goal (implementer restatement)

Move the repo from Aspire 17.0.0 to 17.0.1 and delete the vendored Aspire 13.6.1 skill copies.

Acceptance criteria:

- `<AspireVersion>` is `17.0.1` and `Aspire.Hosting.EntityFrameworkCore` is
  `$(AspireVersion)-preview.1.26602.2`; packages restore and `./bin/dev build` is 0/0.
- The EF `UnshareEnvironmentCallbacks` workaround is dropped only if the AppHost-booting suites
  pass without it on the new preview; otherwise it stays and its Design note names the new build.
- The `ASPIRECOMPUTE003` suppression stays while the API is still preview, and its comments no
  longer say "Aspire 13.6".
- The 14 directories `.agents/skills/aspire*` and `.claude/skills/aspire*` are gone;
  `dotnet-inspect`, `playwright-cli`, `skills/`, and the MCP configs are untouched.
- The local Aspire CLI is 17.0.1 and `aspire doctor` no longer warns about repo static skills.
- dev-cli tests and the Aspire AppHost-booting suites pass.

## Checklist

- [x] Update local Aspire CLI to `17.0.1` (`dotnet tool update -g Aspire.Cli --version 17.0.1` + `aspire setup`) and verify `aspire --version`
- [x] Bump `<AspireVersion>` to `17.0.1` and `Aspire.Hosting.EntityFrameworkCore` to `$(AspireVersion)-preview.1.26602.2` in `Directory.Packages.props`
- [x] Test whether `PostgresResources.UnshareEnvironmentCallbacks` in `source/container-apps/aspire/projects/aspire-app-host/postgres-resources.cs` can be dropped on `17.0.1-preview.1.26602.2`; drop if fixed or update the Design comment version if still required
- [x] Verify `ASPIRECOMPUTE003` suppression in `source/container-apps/aspire/projects/aspire-app-host/publish-target.cs` and refresh any stale `Aspire 13.6` comment
- [x] Remove the 14 stale static Aspire skill directories under `.agents/skills/aspire*` and `.claude/skills/aspire*` while keeping `dotnet-inspect`, `playwright-cli`, `skills/`, and MCP configs intact
- [x] Verify `aspire doctor` reports no outdated Aspire CLI and no repository static Aspire skill warnings
- [x] Run `./bin/dev build` (0 warnings / 0 errors)
- [ ] Run targeted test suites (two integration projects left to CI):
  - [x] `tests/tools/dev-cli-tests` (covers `AspireVersionSources` and CLI checks)
  - [x] `tests/container-apps/aspire/aspire-tests` (ingress-smoke, postgres-volume-model, kubernetes-publish, compose-publish files)
  - [ ] `tests/container-apps/api/api-server-integration-tests`
  - [ ] `tests/container-apps/web/web-spa-integration-tests`
- [x] Run `./bin/dev template-smoke` (or `--matrix` if any `#if`/template files change)
- [x] Run `./bin/dev check-version` and bump `<Version>` + platform package pins in the same commit if required (ran; bump left to the release cut, see Results)
- [ ] Run `ganda repo audit` clean

## Results

Moves the template from Aspire 17.0.0 to 17.0.1 and deletes the vendored Aspire 13.6.1 skill
copies. `<AspireVersion>` is `17.0.1` in `Directory.Packages.props`, which moves every
`Aspire.*` pin and the CI `Aspire.Cli` install; `Aspire.Hosting.EntityFrameworkCore` is
`$(AspireVersion)-preview.1.26602.2`. The `UnshareEnvironmentCallbacks` workaround in
`postgres-resources.cs` stays: decompiling the new EF preview shows the same code that appends
web-server's own `EnvironmentCallbackAnnotation` instances to the tool resource, and
Aspire.Hosting 17.0.1's `EnvironmentCallbackAnnotation` (EvaluateOnceAsync cache) is unchanged
from 17.0.0. Its Design note now names the build it was checked on. `AddContainerRegistry` /
`WithContainerRegistry` still carry `[Experimental("ASPIRECOMPUTE003")]` in 17.0.1, so the
suppression in `publish-target.cs` stays and its comments say Aspire 17.0.1 instead of 13.6.
The 14 static skill folders `.agents/skills/aspire*` and `.claude/skills/aspire*` (Aspire 13.6.1
snapshots from task 310) are removed; `dotnet-inspect`, `playwright-cli`, `skills/`, and the MCP
configs are untouched. Aspire 17 ships these skills as the `aspire@aspire-skills` plugin.

Gates:

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test --no-build <files>` (one call): PASS, 14 passed, 0 failed.
  - `tests/tools/dev-cli-tests/aspire-run-tests.cs`: passed (6 classes, incl. RepoAspireVersion, CliVersionGuard).
  - `tests/tools/dev-cli-tests/app-ci-workflow-shape-tests.cs`: passed (3 classes).
  - `tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs`: passed (IngressSmoke boots the AppHost with Postgres and web-migrations; GeneratedIngressRoutes).
  - `tests/container-apps/aspire/aspire-tests/postgres-volume-model-tests.cs`: passed.
  - `tests/container-apps/aspire/aspire-tests/kubernetes-publish-tests.cs`: passed (container registry path).
  - `tests/container-apps/aspire/aspire-tests/compose-publish-tests.cs`: passed.
- `./bin/dev deps check`: not a command in this repo's dev CLI; skipped.
- `./bin/dev template-smoke`: SUCCEEDED (default variant).
- `./bin/dev check-version`: reports 2.0.0-beta.37 already released. Not bumped here: the version
  bump goes with the release cut (`tw-release`), not this dependency PR.
- `aspire doctor`: Aspire CLI 17.0.1 (stable), AppHost 17.0.1, no static-skill warnings. The
  remaining warnings are machine dev-certificate trust, unrelated to the repo.
- Local CLI: `aspire --version` is `17.0.1+81f56a6b6` (installed through mise, not `dotnet tool`).
- Not run here (CI runs them): `api-server-integration-tests`, `web-spa-integration-tests`, and
  the full `./bin/dev test`; `dev run` is not run in a worker walk.

### How to validate

- Smoke: `aspire --version` prints 17.0.1. Expect: `aspire doctor` shows AppHost version 17.0.1
  and no warning about outdated static Aspire skills under `.agents/skills` or `.claude/skills`.
- Smoke: `ls .agents/skills .claude/skills`. Expect: only `dotnet-inspect` and `playwright-cli`.
- Smoke: `./bin/dev build`. Expect: 0 warnings, 0 errors.
- Smoke: `./bin/dev test tests/container-apps/aspire/aspire-tests/ingress-smoke-tests.cs`.
  Expect: IngressSmoke passes, including FirstRunOnEmptyDatabase (web-server starts with its own
  environment after web-migrations runs).
- Smoke: `./bin/dev run` from origin home after merge. Expect: the dashboard shows web-server,
  web-migrations, and Postgres healthy, and web-server listens on its allocated port, not
  http://localhost:5000.

### Review disposition

- Rounds: 1. Roster: general. Effort: 3 (by-diff budget).
- Final counts: bug 0 open / 0 fixed / 0 wontfix; suggestion 0 open / 0 fixed / 1 wontfix;
  nit 0 open / 0 fixed / 0 wontfix.
- Disposition: accepted-exceptions, 0 open.
- M1 (suggestion, wontfix, decided by the review oracle): `api-server-integration-tests` and
  `web-spa-integration-tests` were not run locally. CI's required `ci (integration)` leg runs the
  whole integration group on this pull request, and the walk merges only when it is green.
- The reviewer re-verified the keep decisions against the restored packages: the EF preview's
  decompiled code differs from the previous build only in `AssemblyInfo.cs`,
  `EnvironmentCallbackAnnotation` is identical in Aspire.Hosting 17.0.0 and 17.0.1, and
  `ASPIRECOMPUTE003` is still in Aspire.Hosting 17.0.1. The reviewer ran no build, test, audit, or hook.
- The implementer restatement matches the task; no misread.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`,
  `review/disposition.md`.

## Session

- Created: 757819 (2026-12-06)
- Review oracle: round 1 by reviewer (claude, vendor anthropic, model claude-fable-5-2), session aa4af91e-bb10-4c6b-8e98-23f91a343a89, effort 3, roster general, turn cap 200, Done (accepted-exceptions, 0 open) — 2026-12-08
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session bf86b9fc-1559-4f00-9630-62e0a2d2b04b, max-turns 500, Done — 2026-12-08T13:29:36Z
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-fable-5-2, response model claude-fable-5-2), session aa4af91e-bb10-4c6b-8e98-23f91a343a89, max-turns 200, artifacts general.md, merged.md, disposition.md — 2026-12-08T13:33:52Z

## Review

- Round 1: Done

## Notes

- Reviewed against https://aspire.dev/whats-new/aspire-17/ and https://github.com/microsoft/aspire/releases/tag/v17.0.1 on 2026-12-07.
- Prior Aspire 17.0.0 migration: `kanban/done/498-*`.
- Prior static Aspire skill vendoring: `kanban/done/310-*`.
- Related backlog note: Aspire 17.0 added `ASPIRE_CONTAINER_RUNTIME=wslc` (Windows, WSLc 3.0.4.0+, Docker Compose deployment unsupported), which answers the first spike question in `kanban/backlog/277-*`.
