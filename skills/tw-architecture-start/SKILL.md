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

Do the steps in order. A step that already holds is a check, not a repeat install.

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

## 4. Choose flags and generate

Every flag defaults to `true`. Pass each one the request needs.

| Flag | On |
|------|----|
| `--api` | API container app |
| `--grpc` | gRPC container app |
| `--web` | Blazor web app |
| `--yarp` | YARP ingress |
| `--postgres` | Postgres |

```bash
dotnet new timewarp-architecture -n <AppName> --api true --grpc true --web true --yarp true --postgres true
```

`<AppName>` is the product name (`sourceName` rewrites `TimeWarp.Architecture`). Use a dotted
name only when the product name has a dot (`Contoso.Shop`); the template derives a DNS label.

Counter and analytics ship in every app. They are not flags. Removing them is step 8.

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

```bash
dev build
dev test
dev run
```

`dev build` is 0 warnings and 0 errors. `dev test` is the suite. `dev run` starts Aspire. Stop
when the app serves and the first slice is reachable.

## Do not

- Do not install `TimeWarp.Architecture` without `--prerelease` or an explicit prerelease version.
- Do not run `dev` before the initial commit.
- Do not invent a harness skill path. Use `./skills/` and the harness you are actually in.
