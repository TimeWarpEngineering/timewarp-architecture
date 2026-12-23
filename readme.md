[![Dotnet](https://img.shields.io/badge/dotnet-11.0-blue)](https://dotnet.microsoft.com)
[![Stars](https://img.shields.io/github/stars/TimeWarpEngineering/timewarp-architecture?logo=github)](https://github.com/TimeWarpEngineering/timewarp-architecture)
[![Discord](https://img.shields.io/discord/715274085940199487?logo=discord)](https://discord.gg/7F4bS2T)
[![workflow](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/workflows/workflow.yml/badge.svg)](https://github.com/TimeWarpEngineering/timewarp-architecture/actions/workflows/workflow.yml)
[![NuGet](https://img.shields.io/nuget/v/TimeWarp.Architecture.svg)](https://www.nuget.org/packages/TimeWarp.Architecture/)
[![NuGet](https://img.shields.io/nuget/dt/TimeWarp.Architecture.svg)](https://www.nuget.org/packages/TimeWarp.Architecture/)

[![Twitter](https://img.shields.io/twitter/follow/StevenTCramer.svg)](https://twitter.com/intent/follow?screen_name=StevenTCramer)
[![Twitter](https://img.shields.io/twitter/follow/TheFreezeTeam1.svg)](https://twitter.com/intent/follow?screen_name=TheFreezeTeam1)

# TimeWarp Architecture

## timewarp-architecture



### Documentation

Purpose/Design regions plus `skills/` are the documentation of record. `AGENTS.md` is the short
core for agents in this repo and is not packed into the template. Generated apps include
`skills/` in their template output.

### Installation

The template is prerelease. Install that feed. Without `--prerelease`, `dotnet new install` takes
the latest stable, `1.0.15` (`1.0.15+6.0.402`), which is the .NET 6 template.

```console
dotnet new install TimeWarp.Architecture --prerelease
```

Pin a repeatable install with `TimeWarp.Architecture::<version>` (a prerelease that exists on
nuget.org). The agent walkthrough is
[https://timewarp.software/architecture/start/](https://timewarp.software/architecture/start/)
(`skills/tw-architecture-start`).

Prerequisites:

- .NET SDK `11.0.101` (`global.json`, `rollForward` `latestFeature`). An installed `11.0.` SDK
  satisfies that pin only at `11.0.101` or later; `11.0.100` does not. A missing or older SDK:
  `dotnetup sdk install 11.0.101`.
- `git init` and an initial commit before `dev`. The dev CLI finds the repo with `Git.FindRoot()`.
- Aspire CLI matching `<AspireVersion>` in `Directory.Packages.props`, then `aspire setup`.
- Docker or Podman when the app runs containers.
- `dotnet dev-certs https --trust`

### Usage

Flags default to true: `--api`, `--grpc`, `--web`, `--yarp`, `--postgres`.

```console
dotnet new timewarp-architecture -n MyTimeWarpApp --api true --grpc true --web true --yarp true --postgres true
```

### Initialize PostgreSQL

After the initial Git commit, CLI bootstrap and any pre-launch slice removals, run
`./bin/dev db init` when both web and postgres are enabled. It restores the startup
project and scaffolds from the app's current model without opening a database.
Commit the migration, designer and `PostgresDbContextModelSnapshot.cs` in
`source/container-apps/web/platform/postgres/migrations/`. Repeating the command
keeps existing history. Use `dev db add-migration AddOrders` for later changes,
review the SQL effects and commit the new pair and updated snapshot.

Run initialization before tests, `dev run` or `dev publish`. Aspire applies the
compiled migrations locally. Publish generates idempotent SQL from the same files,
so deployment needs no earlier local run. Skip this step without web or postgres.

### What a generated app contains

- `source/` and `tests/`: the container apps for the flags you chose, and their test projects.
- `msbuild/` and the root build files (`*.slnx`, `Directory.Build.props`, `Directory.Packages.props`,
  `global.json`, `.editorconfig`).
- `skills/`: the agent skills the app's own code follows.
- `kanban/`: an empty board.
- `tools/dev-cli/`: the dev CLI, with `.tools/timewarp/dev-cli/dev.jsonc` (its settings) and `.envrc` (puts
  `bin/` on `PATH`). Bootstrap it once with `dotnet run tools/dev-cli/dev.cs -- self-install`, then
  `dev --help`. It has the app commands: `build`, `test`, `run`, `db` (with postgres and web),
  `publish`, `deploy` (and `deploy migrate`), `open`, `deprovision`, `entra`, `workflow`, `clean`,
  `audit`. This repository's own template, release and skill-lint commands are not in it. In an app
  generated without a feature, a command that needs it (`entra` without web; `deploy` without web;
  `open` and `deploy` to compose or kubernetes without yarp, while aca and aca-neon serve web-server;
  `deploy migrate` without postgres or web) stops and names the flag that is off.
- `.github/`: CI. `workflows/workflow.yml` runs on every pull request and on pushes to `master`,
  `main` and `feature/**`. Its jobs are classify, then `ci (fast)`, `ci (integration)` and
  `ci (publish)` (each one `dev workflow` phase; publish runs `dev publish all` and its
  production-safety suites and deploys nothing), then `ci`, the one check over them.
  `actions/setup-ci/action.yml` installs .NET from `global.json`, the NuGet cache and the pinned
  Aspire CLI. A push or pull request whose tree already passed (a merge of a green pull request, a
  kanban-only change) skips the CI groups through a green-key marker; the trailer
  `Green-Key: full-run` on the head commit, or a manual run of the workflow, runs them anyway.

  To configure the repository on GitHub:
  - Make `ci` a required status check on the default branch (a ruleset or branch protection).
    `ganda pr merge` waits for it.
  - Runners are `ubuntu-latest`. To run classify, `ci (fast)` and `ci (publish)` on self-hosted
    runners, set the repository variable `CI_RUNNER_LABELS` to a JSON array of labels, such as
    `["self-hosted", "linux"]`. `ci (integration)` stays hosted: it needs Docker. Fork pull
    requests always run hosted.

### Inspect a running web app

With `web` enabled, run `dev run` and open **TimeWarp DevTools** on the
`timewarp-dev-tools` resource in the Aspire dashboard. Keep this unauthenticated
development tool local. Aspire omits it from publish.

- **State** shows server and Debug browser actions and state snapshots. Try the counter.
- **Repo Explorer** lets you follow a route to its request and handler or browse projects and types.
- **Diagrams** opens on a Ramani class model. Edit a `-model.cs` file to see its
  drawing update. If you change only the shared domain profile or avatar limits,
  select **Reload**. Choose **Observed packages** to see the solution's project
  dependencies update as you edit project references.
- **About** lists the loaded plugins and their versions.

Both repository views start at the app's root solution. To inspect another trusted solution,
set `RepoExplorer__RepositoryRoot` to the absolute directory containing its `.slnx` before
starting Aspire. Set `Diagrams__RepositoryRoot` to override that location for Diagrams alone.

### User secrets

web-server and the Aspire AppHost each have a `UserSecretsId` in their csproj. Generation gives
every app two new ids, so an app does not read or write the template's secret stores or another
app's. The web-server id also appears in `AiChatDefaults.UserSecretsId`
(`source/container-apps/web/features/agent-chat/ai-chat-contracts.cs`) and
`AiPreflight.UserSecretsId` (`tools/dev-cli/services/ai-preflight.cs`). The AppHost id also
appears in `PasskeyHostDefaults.AppHostUserSecretsId`
(`source/container-apps/web/features/identity/passkey-host-contracts.cs`) and
`PublicUrlPreflight.AppHostUserSecretsId` (`tools/dev-cli/services/public-url-preflight.cs`).
Generation replaces both ids there too. The `--id` in the commands below is this template repository's own id. In an app, use
the id in its `web-server.csproj`, or copy the command `dev run` or Ask prints.

An app generated from `TimeWarp.Architecture` `2.0.0-beta.41` or earlier has the template's own
ids. Give it its own by hand:

1. Make two new GUIDs (`uuidgen` or `[guid]::NewGuid()`).
2. Replace the old web-server id with the first one in `web-server.csproj` and the two constants,
   and the old AppHost id in `aspire-app-host.csproj` with the second. Search the app for both old
   ids afterwards; nothing should still name them.
3. List the old stores with `dotnet user-secrets list --id <old id>`. Set only this app's values
   in the new stores with `dotnet user-secrets set "<key>" "<value>" --id <new id>`. Do not copy
   the template's own values (Entra client and secret, `Authentication:Entra:PublicOrigin`,
   `WebAuthnOptions:AllowedRpIds`, payment settings, `Parameters:postgres-password`, Neon
   connection strings, the Azure subscription and resource group). `dev deploy` copies user
   secrets into the deploy environment.

### Put a public name in front of `dev run`

A fresh app needs nothing here: `dev run` serves `https://localhost:63610`, and passkeys work at
`localhost`. To share a running app at a public name (for example `https://myapp.example.com`)
through a reverse proxy, set one value, the public URL, in the AppHost user secrets:

```pwsh
dotnet user-secrets set "Ingress:PublicUrl" "https://myapp.example.com" --id a3d4de92-958f-4e04-b927-9d7605bee60e
```

The `--id` is the AppHost's `UserSecretsId` (`aspire-app-host.csproj`), so the command works from
any directory. Restart `dev run` after setting it. The AppHost then allows passkeys at that host
as well as at `localhost`, and the dashboard links the ingress to the public URL. `dev run`
prints a line with the public name and the proxy target, or this command when it is unset.

The proxy needs three things:

1. Target the pinned ingress http port: `http://localhost:<Ingress:HttpPort>`, the `HttpPort`
   value in `source/container-apps/aspire/projects/aspire-app-host/appsettings.Development.json`
   (63620 in this repository).
2. Terminate https at the proxy. The browser talks https to the proxy; the proxy talks http to
   the ingress.
3. Send `X-Forwarded-Proto` and `X-Forwarded-Host`. The ingress honors them only from a trusted
   proxy, which is loopback unless the yarp project's `TrustedProxy` section says otherwise, so
   run the proxy on the same machine or list its address there.

A complete Caddy site block. Caddy gets the certificate and sends both forwarded headers by
default. Swap `myapp.example.com` for your host and `63620` for your `Ingress:HttpPort`:

```caddy
myapp.example.com {
	@myapp host myapp.example.com
	handle @myapp {
		reverse_proxy localhost:63620
	}
}
```

Under a wildcard site such as `*.example.com { … }`, add only the `@myapp` matcher and its
`handle` block inside it, one pair per app. The same three facts hold for any other proxy:
nginx (`proxy_pass http://localhost:63620;` with `proxy_set_header X-Forwarded-Proto $scheme;`
and `proxy_set_header X-Forwarded-Host $host;`), IIS with Application Request Routing on Windows,
or a cloud tunnel. Point it at the pinned http port, end https at the proxy, and forward the two
headers.

When the value is missing, a passkey sign-in at the public name says the host is not set up for
passkeys; in Development it prints the command above with that host. Admin → Setup (open it at
`localhost`, where passkeys work) lists the host until it is allowed. Deployed targets use the
`passkey-rp-host` parameter instead (`skills/tw-deploy/references/passkey-hosts.md`).

### In-app Ask

Ctrl-K **Ask** calls one OpenAI-compatible chat-completions API through web-server. The host
(deployment) chat target is three keys set together: `AI:Endpoint`, `AI:Model`, and `AI:ApiKey`.
They have no defaults. The key stays in user-secrets and is never sent to the browser. Set them
with:

```pwsh
dotnet user-secrets set "AI:Endpoint" "https://api.x.ai/v1" --id 0e53fdd3-6f93-4d5a-9c86-040621f7929e
dotnet user-secrets set "AI:Model" "grok-4.7" --id 0e53fdd3-6f93-4d5a-9c86-040621f7929e
dotnet user-secrets set "AI:ApiKey" "<your-api-key>" --id 0e53fdd3-6f93-4d5a-9c86-040621f7929e
```

The `--id` is web-server's `UserSecretsId`, so the commands work from any directory. The endpoint
and model above are an example: any OpenAI-compatible base URL works, for example
`https://api.openai.com/v1` with an OpenAI model id, or a local `http://localhost:11434/v1`.
`dev run` still starts when the keys are missing and prints those commands. In Development, Ask
stays visible and shows the same commands until the keys are set. Any other environment names
`AI__Endpoint`, `AI__Model`, and `AI__ApiKey` (environment variables or container-app secrets)
and does not show the user-secrets id. A partial triplet is a configuration error: when
`AI:ApiKey` is set without `AI:Endpoint` or `AI:Model`, web-server fails at startup and names
the missing keys, and `dev run` warns that web-server will not start. When the host target is
set it wins. When it is unset, a site admin (Admin → AI) and a signed-in user (Profile) can each
store their own endpoint, model, and key.

## Content

The template creates the distributed app projects and their corresponding test projects.
