---
name: tw-dev-cli
description: >-
  Use the repository dev CLI for build, test, and other development tasks.
  Prefer ./bin/dev build and ./bin/dev test over raw dotnet build or dotnet test.
  If ./bin/dev is missing, or after changing tools/dev-cli/, self-install, then use the binary.
  Discover commands with --capabilities.
---

# Dev CLI Skill

Each repository may have a `dev` CLI tool that provides project-specific development commands. The dev CLI is built with TimeWarp.Nuru and follows a consistent pattern across repositories.

## Upgrade a generated application

Run `dev sync status` from the generated app root. See `sync.md` there for the
release feed, preview, selective ports and verification. On a fresh clone use
`sh .sync/dev sync status`. This launcher also works when app restore fails.

<!-- why: task 670 review M7, sync bypasses endpoint discovery -->

## Prefer the installed binary

Build and test with the installed CLI:

```bash
./bin/dev build
./bin/dev test
```

`dev build` and `dev test` are the same commands when `dev` on `PATH` is this repository's CLI (direnv). A shell without that `PATH` entry, including an AI agent, uses `./bin/dev`. A clean CI checkout has no cached binary; there `.github/actions/setup-ci` puts a CI-built `dev` on `PATH`, and a repository without that action runs `dotnet run` of the workflow command (see [workflow.md](workflow.md)).

When `./bin/dev` is missing, or after changing `tools/dev-cli/`, publish it, then use the binary. The consumer loop is:

```bash
dotnet run --file tools/dev-cli/dev.cs -- self-install
./bin/dev build
./bin/dev test
```

`self-install` AOT-compiles the CLI to `./bin/dev`. Do not run `dotnet run tools/dev-cli/dev.cs -- build` or `-- test` on every compile. That invocation can hit the file-based runfile cache and is slower than the cached binary. Do not substitute raw `dotnet build` or `dotnet test` for `./bin/dev build` and `./bin/dev test`.

`dev self-install` and `dotnet publish` of `PublishAot=true` projects are the deploy path, not the test loop. `dev build-ganda` exists only in the `timewarp-ganda` repository. Other repositories do not have that command.

why: task 200, agents compiled through the dev-cli runfile and raw `dotnet` on every build (2026-11-12)
why: timewarp-flow task 235 (2026-12-02)

## Build and test output

`dev build` and `dev test` print little by default, and the last line is always the verdict:

```text
dev build: PASS 0 Error(s), 0 Warning(s) in 61.7s; full log: <repo>/artifacts/dev-logs/build.log
dev build: FAIL 2 Error(s), 0 Warning(s) in 12.3s; full log: <repo>/artifacts/dev-logs/build.log
dev test: PASS 6 passed, 0 failed in 32.6s; full log: <repo>/artifacts/dev-logs/test.log
dev test: FAIL 1 passed, 1 failed in 17.2s; full log: <repo>/artifacts/dev-logs/test.log
```

- One pattern matches every verdict: `^dev (build|test): (PASS|FAIL) `. Test counts are test runs (a project, a project filtered to one class, or a runfile).
- Above the verdict: one line per build step, each error line of a failed build step (each once), and for `dev test` a start and result line per run, the failed tests of a failed run (message and the source line of the stack), and a summary table. When a failed step has no error line, its last 40 lines print instead.
- The whole tool output goes to `artifacts/dev-logs/build.log` or `test.log` on every run, pass or fail. Read that file for detail. Do not run the command again to see more.
- The exit code is non-zero on failure.
- `--verbose` (`-v`) also prints the whole tool output live. `--quiet` names the default.
- On GitHub Actions a failed command also prints the whole log inside a collapsed group.

Do not pipe `dev build` or `dev test` through `grep`, `tail`, or `head`. The output is already short, and a pipe hides the exit code.

why: task 570, agents filtered `dev build` output, lost the verdict, and built again (2026-12-06)

## Discovery

First, discover what commands are available in the current repository:

```bash
./bin/dev --capabilities
```

This returns JSON with all available commands, their descriptions, parameters, and options.

## Shared Endpoints (TimeWarp.Nuru.DevCli)

TimeWarp provides a NuGet package with shared dev-cli endpoints that can be used across all TimeWarp repositories:

| Command | Purpose | Dependencies |
|---------|---------|--------------|
| `clean` | Clean solution and build artifacts | `IRepoCleanService` (TimeWarp.Amuru.Tools) |
| `self-install` | AOT compile dev CLI to ./bin | None (standalone) |
| `check-version` | Verify version is ready to release | `IRepoCheckVersionService` (TimeWarp.Amuru.Tools) |

> **Note:** As of TimeWarp.Amuru `1.0.0`, the repo service implementations (`RepoCleanService`,
> `RepoCheckVersionService`) live in the separate **`TimeWarp.Amuru.Tools`** package, not in
> `TimeWarp.Amuru` itself. Consuming repos must reference `TimeWarp.Amuru.Tools` in addition to
> `TimeWarp.Nuru.DevCli`. (`IRepoConfigService`/`RepoConfigService` ship with the DevCli content
> package.) The types stay in the `TimeWarp.Amuru` namespace, so `using` directives are unchanged.

### Adding Shared Endpoints to a Repository

1. Add the NuGet packages to your dev-cli project:

```bash
dotnet add tools/dev-cli/dev.csproj package TimeWarp.Nuru.DevCli
dotnet add tools/dev-cli/dev.csproj package TimeWarp.Amuru.Tools
```

2. Register the required services in your dev-cli:

```csharp
NuruApp app = NuruApp.CreateBuilder(args)
  .ConfigureServices(services =>
  {
    services.AddSingleton<IRepoCleanService, RepoCleanService>();
    services.AddSingleton<IRepoCheckVersionService, RepoCheckVersionService>();
    services.AddSingleton<IRepoConfigService, RepoConfigService>();
  })
  .Build();
```

The shared endpoints will be automatically discovered and included.

## Common Commands

While each repository's dev CLI is different, common commands include:

| Command | Purpose |
|---------|---------|
| `build` | Build the project |
| `clean` | Clean build artifacts (shared) |
| `test` | Run tests |
| `self-install` | AOT compile dev CLI to ./bin (shared) |
| `check-version` | Verify version ready to release (shared) |
| `workflow` | Run full CI/CD pipeline (mode-aware) — see [workflow.md](workflow.md) |

## CI/CD Workflow

The `workflow` command drives CI/CD. The GitHub Actions `workflow.yml` is a thin trigger; the
pipeline logic is C#. It is **mode-aware** (auto-detected from `GITHUB_EVENT_NAME`): PR/merge run
`clean → build → test`, while a **release** runs `clean → build → pack → push` with **no test gate**
(a release publishes as long as it builds). Publishing uses OIDC Trusted Publishing — no stored API
key. The `workflow` command is per-repo (not a shared endpoint). Consumers keep the filename
`workflow.yml` and the YAML in [workflow.md](workflow.md). Scaffolding that file with
`ganda repo audit` is optional org tooling; consumers do not need ganda.

why: timewarp-architecture task 560 review M2 (2026-12-02)

See **[workflow.md](workflow.md)** for the full convention (mode table, OIDC YAML, implementation
notes, reference repos).

## Usage

```bash
# Show help
./bin/dev --help

# Show capabilities as JSON (for AI agents)
./bin/dev --capabilities

# Run a command
./bin/dev <command> [options]
```

## Installation

Re-run self-install when `./bin/dev` is missing or after changing `tools/dev-cli/`. The command is in **Prefer the installed binary**:

```bash
dotnet run --file tools/dev-cli/dev.cs -- self-install
```

That AOT-compiles the CLI to `./bin/dev`. Later build and test commands use `./bin/dev`, not another `dotnet run` of the dev-cli runfile.

## Environment

With direnv configured, `dev` is available directly in your terminal:

```bash
dev --help
```

In non-interactive shells (scripts, AI agents), use the full path:

```bash
./bin/dev --help
```

## AI Agent Integration

The `--capabilities` flag provides structured JSON for programmatic discovery:

```json
{
  "name": "dev",
  "version": "0.0.1+<commit>",
  "description": "Development CLI for <project>",
  "commands": [
    {
      "pattern": "<command>",
      "description": "<description>",
      "options": [...]
    }
  ]
}
```

Use this to understand available commands before executing them.
