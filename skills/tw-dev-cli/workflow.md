# Dev CLI — CI/CD Workflow Convention

How TimeWarp repos wire CI/CD. The pipeline logic lives in C# (the `dev workflow` command); the
GitHub Actions YAML is a thin trigger. This is the shape every TimeWarp repo follows
(timewarp-nuru, timewarp-amuru, timewarp-terminal, timewarp-architecture, timewarp-ganda).

> `ganda repo audit` scaffolding of `.github/workflows/workflow.yml` is optional org tooling.
> Consumers keep the filename `workflow.yml` and the YAML in this skill. They do not need ganda.

why: timewarp-flow task 235 (2026-12-02)

## The two layers

| Layer | Where | Shared? |
|-------|-------|---------|
| `workflow.yml` (the trigger) | `.github/workflows/workflow.yml` | YAML in this skill; a ganda scaffold is optional org tooling |
| `workflow` command (the pipeline) | `tools/dev-cli/endpoints/workflow-command.cs` | **Per-repo, NOT shared** — each repo builds/packs/publishes different things |

The `workflow` command is deliberately **not** a shared `TimeWarp.Nuru.DevCli` endpoint (unlike
`clean` / `check-version` / `self-install`), because what each repo packs and pushes differs.

## Mode-aware pipeline

`dev workflow` auto-detects the mode from `GITHUB_EVENT_NAME` (override with `--mode pr|merge|release`):

| Event | Mode | Pipeline |
|-------|------|----------|
| `pull_request` | Pr | `clean → build → test` |
| `push` | Merge | `clean → build → test` |
| `release` (`types: [published]`) | Release | `clean → build → pack → push` |
| `workflow_dispatch` | Release | `clean → build → pack → push` |

**Key rule: the Release path does NOT run tests.** Tests are the gate on PR/merge — they already ran
on the merge that produced `master`. A **release publishes as long as it builds**. So a repo with
known-red-but-shippable tests still publishes when you cut a GitHub Release. (A `needs: build`
publish job where `build` runs tests would wrongly block on red tests — don't do that.)

## Publishing = OIDC Trusted Publishing

No stored API-key secret. The YAML does an OIDC `nuget/login@v1` step gated to the release event and
passes the short-lived key to the command.

```yaml
permissions:
  contents: read
  id-token: write            # required for OIDC Trusted Publishing

# ...
- name: NuGet login (OIDC Trusted Publishing)
  if: github.event_name == 'release'
  id: nuget-login
  uses: nuget/login@v1
  with:
    user: TimeWarp.Enterprises

- name: Run CI Pipeline
  run: |
    if [ "${{ github.event_name }}" == "release" ]; then
      dotnet run tools/dev-cli/dev.cs -- workflow --api-key "${{ steps.nuget-login.outputs.NUGET_API_KEY }}"
    else
      dotnet run tools/dev-cli/dev.cs -- workflow
    fi
```

Agents on a development machine use `./bin/dev` (see [SKILL.md](SKILL.md)). A clean GitHub Actions checkout has no `./bin/dev`. Where the repository has the composite action `.github/actions/setup-ci` (the architecture template and every app generated from it), that action compiles the dev CLI once per content hash, keeps it in the Actions cache, and puts it on `PATH` as `dev`, so each job runs `dev workflow …` without compiling the runfile. A repository without that action uses the `dotnet run` lines in this YAML. Do not copy either CI form into the local build and test loop. `dev self-install` and `dotnet publish` of `PublishAot=true` projects stay on the deploy path. `dev build-ganda` exists only in the `timewarp-ganda` repository.

why: task 200, 2026-11-12
why: timewarp-flow task 235 (2026-12-02)
why: task 548, setup-ci puts the cached dev CLI on PATH (2026-12-06)

The package IDs being published must have Trusted Publishing configured on nuget.org for the
`TimeWarp.Enterprises` account. Without a key, the command packs only (skips push).

## Command implementation notes

- **Invoke step handlers directly** (`new BuildCommand.Handler(Terminal).Handle(...)`), not via
  `./bin/dev` — so the pipeline runs in a clean CI checkout with no pre-installed binary.
  That in-process call is the CI pipeline. An agent running build or test still uses `./bin/dev`.
  The `timewarp-ganda` repository runs `self-install` first, as an end-to-end test of its scaffold.
- **Pack/push with Amuru**: `DotNet.Pack(proj).WithConfiguration("Release").WithOutput(dir)` then
  `DotNet.NuGet().Push(glob).WithApiKey(key).WithSource(...).WithSkipDuplicate()`. `--skip-duplicate`
  makes re-runs idempotent (only a not-yet-published version actually pushes).
- **Mode enum** `Pr | Merge | Release`; stop the pipeline on the first step that sets a non-zero
  `Environment.ExitCode`.
- Upload `artifacts/packages/*.nupkg` as a build artifact (`if: always()`).

why: timewarp-flow task 235 (2026-12-02)

## Reference implementations

- `timewarp-nuru/tools/dev-cli/endpoints/workflow-command.cs`
- `timewarp-amuru/tools/dev-cli/endpoints/workflow-command.cs`
- `timewarp-architecture/tools/dev-cli/endpoints/workflow-command.cs` (packs 6 `TimeWarp.Foundation.*`
  packages + the `dotnet new` template)

## Related

- Shared endpoints + per-repo config: see `SKILL.md` and `TimeWarp.Nuru.DevCli`.
