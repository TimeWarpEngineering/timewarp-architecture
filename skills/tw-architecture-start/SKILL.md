---
name: tw-architecture-start
description: Create a TimeWarp Architecture app from https://timewarp.software/architecture/start/. Use when a person pastes that URL, or asks to create an app that does a described job, or to install the TimeWarp.Architecture template, pick its flags, and reach a first green dev build.
---

# Architecture start

The person named an app and what it does. You create that app from the
`timewarp-architecture` template, then rebrand, drop the demos that are not the product, and
scaffold the first slice. The page for this skill is
https://timewarp.software/architecture/start/. The use case diagram for the same flow is
`use-case-diagram.mmd` beside this file.

Do the steps in order. A step that already holds is a check, not a repeat install. Ask the
step 4 questions at the start: the answers decide prerequisites (Postgres needs a container
runtime), and nothing is generated until the person confirms them.

## 1. .NET SDK

The template pins SDK `11.0.101` with `rollForward` `latestFeature`. That policy accepts an
installed SDK in the `11.0.` band only at `11.0.101` or later (`11.0.102`, `11.0.200`, and so
on). `11.0.100` does not satisfy the pin. Check that before the template is installed; there is
no `global.json` on disk yet.

```bash
dotnet --list-sdks
```

When no line is an `11.0.` SDK at `11.0.101` or later, install that SDK. That includes the case
where `11.0.100` is the only `11.0.` line:

```bash
dotnetup sdk install 11.0.101
```

`dotnetup` is the user-level .NET installer.

After step 4, read the generated app's `global.json`. Install its `version` when it differs
from `11.0.101`.

## 2. Other prerequisites

- **Git.** `git init` and an initial commit before any `dev` command. `tools/dev-cli` finds the
  repo with `Git.FindRoot()`, and `TimeWarp.Build.Tasks` expects a git checkout. A folder with no
  commit is not enough.
- **Aspire CLI.** Install the version in `<AspireVersion>` in `Directory.Packages.props`.
  `aspire --version` must report that version. Then run `aspire setup` once so the CLI extracts
  its bundle. An older bundle left in `~/.aspire/bundle` wins over a CLI whose bundle is not
  extracted yet. Detail: `tw-deploy`.
- **Container runtime.** Docker or Podman. Required when `postgres` is on, and for any other
  container the AppHost starts. `dev run` talks to that runtime.
- **HTTPS dev cert.** `dotnet dev-certs https --trust`

## 3. Install the template

The package is prerelease. Without `--prerelease`, `dotnet new install` takes the latest stable,
`1.0.15` (`1.0.15+6.0.402`), which is the .NET 6 template.

```bash
dotnet new install TimeWarp.Architecture --prerelease
```

Pin a repeatable install with an explicit prerelease version that exists on nuget.org:

```bash
dotnet new install TimeWarp.Architecture::<version>
```

## 4. Choose flags with the person, then generate

Do not generate the app until the person confirms a value for all five flags. A request for a
Hello World app, a demo, or a prototype says what the first version does. It does not say which
template features the app needs later, and it does not authorize turning any flag off.

### The five flags

Every flag defaults to `true` (`symbols` in the template's `.template.config/template.json`). A
flag that is off removes its code from the generated app. Adding that feature later means
porting it by hand or generating again.

| Flag | Default | Includes | Prerequisites and dependencies |
|------|---------|----------|--------------------------------|
| `--web` | `true` | The Blazor web app: `web-server` (ASP.NET Core host with sign-in and passkeys, admin, profile, and settings) and `web-spa` (Blazor WebAssembly with TimeWarp.State), with the counter and analytics demo slices. | None. Postgres and the `dev db` commands are wired to `web-server`, so `--web false` drops them even when `postgres` is on. |
| `--api` | `true` | The `api` container app: a separate HTTP API server (FastEndpoints, Scalar UI) with the weather forecast demo. With `web` on, the web app's weather page calls it. | None. With `yarp` on, the ingress sends it only the `/api/*` paths that `web-server` does not own (see the `--yarp` row). |
| `--grpc` | `true` | The `grpc` container app: a gRPC server with the superhero, greeter, and hello demos. With `web` on, the web app's superhero page calls it. | None. With `yarp` on, the ingress routes `/grpc/*` to it. |
| `--yarp` | `true` | The YARP ingress: one public origin. `web-server` owns the hosted API routes: each `/api/<segment>/*` prefix its contracts declare (such as `/api/identity` and `/api/settings`, listed in `WebServerApiRoutePrefixes`), plus `/api` and `/api/health`. The remaining `/api/*` catch-all goes to `api`, `/grpc/*` goes to `grpc`, and every other path goes to `web-server` (the Blazor app). | None. With it off and `web` on, the published `web-server` is the Container Apps edge, and `api` and `grpc` have no shared front door. |
| `--postgres` | `true` | Postgres through Aspire, EF Core stores (identity, roles, profiles, settings, agent links) with migrations, the feedback feature, and the `dev db` commands. With it off, those stores are in memory and reset on restart, and feedback is removed. | Needs `web` on. Needs a container runtime (Docker or Podman) for `dev run`. |

### Ask about now and later

Ask the person two things:

1. What the first version of the app does.
2. What they expect to add later: sign-in and accounts, data that survives a restart, an HTTP API
   for other clients, gRPC clients, one public address for several services.

When the person is unsure about later, recommend the defaults: all five flags on. Propose a flag
off only when the person says they do not want that feature now or later.

### Confirm, then generate

Show the proposed value of all five flags, each with a one-line reason, and the exact command.
Ask the person to confirm. Wait for an explicit yes before you run
`dotnet new timewarp-architecture` or create the app any other way. The first request is not
that confirmation, even when it says Hello World, minimal, or prototype. When the person changes
a value, show the five values again and ask again.

Pass all five flags explicitly:

```bash
dotnet new timewarp-architecture -n <AppName> --api true --grpc true --web true --yarp true --postgres true
```

`<AppName>` is the product name (`sourceName` rewrites `TimeWarp.Architecture`). Use a dotted
name only when the product name has a dot (`Contoso.Shop`); the template derives a DNS label.

Counter and analytics are part of the web app. They are not flags. Removing them is step 8.

## 5. Git, then the dev CLI

From the generated directory:

```bash
git init
git add -A
git commit -m "Initial commit"
dotnet run --file tools/dev-cli/dev.cs -- self-install
```

`self-install` writes `./bin/dev`. After that, `dev --help` lists the app commands (`build`,
`test`, `run`, and the rest). This repository's template-only commands are not in a generated app.

## 6. Skills

Generated apps ship their skills in `./skills/`. That directory is the copy to follow for this
app. The public catalog is https://timewarp.software/skills/.

Discover more skills with `dnx TimeWarp.Skills` (the `skills` CLI) or `npx skills`. Add what this
app needs into the harness you are running. Do not assume a harness directory (`.claude/`,
`.grok/`, `.gemini/`, or anything else). Read the harness you are in and wire skills there.

Read a skill before the step that names it.

## 7. Rebrand

Follow `tw-brand`. The visual brand is the `BrandOptions` section in
`source/container-apps/web/projects/web-server/appsettings.json` plus the image files it names.
Set `ProductName` to the person's product. Do not edit shell components to change the name.

## 8. Remove demo slices

Follow `tw-slice-isolation` when the counter or analytics slices are not the product. They are
removed by deleting code, not by a template flag. `dev build` is the checklist: delete the slice,
then fix every error it reports.

## 9. First feature slice

The person's description names the first slice. Scaffold it with:

- `tw-feature-placement` for the folder and the filename grammar
- `tw-web-api-contracts` when the slice has an HTTP contract
- `tw-aggregate-pattern` when the slice has a persisted aggregate
- `tw-blazor` for the page

Stay inside one slice. `tw-slice-isolation` is the boundary.

## 10. Proof

With both web and postgres enabled, finish the model changes above, then run
`dev db init` before the first test, Aspire run or publish. This scaffolds the app's
initial migration without connecting to PostgreSQL. Commit the migration, designer
and snapshot under `source/container-apps/web/platform/postgres/migrations/`.
Repeating initialization preserves existing history. For later schema changes run
`dev db add-migration <Name>` and commit the new pair and updated snapshot.
Skip initialization when either flag is off.

<!-- why: task 668, generated apps own their migration history (2026-12-23) -->

```bash
dev build
dev test
dev run
```

`dev build` is 0 warnings and 0 errors. `dev test` is the suite. `dev run` starts Aspire. Stop
when the app serves and the first slice is reachable.

## Do not

- Do not run `dotnet new timewarp-architecture` before the person confirms the value of all five
  flags.
- Do not turn a flag off because the first version is small (Hello World, demo, prototype).
- Do not install `TimeWarp.Architecture` without `--prerelease` or an explicit prerelease version.
- Do not run `dev` before the initial commit.
- Do not invent a harness skill path. Use `./skills/` and the harness you are actually in.
