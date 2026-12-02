# Add URL-to-app agent bootstrap skill, Ramani use case model, and sandbox test

## Description

Support the primary `timewarp-architecture` use case: a user in Claude, Grok, Antigravity (`agy`), OpenCode, or another coding harness pastes `https://timewarp.software/architecture/start/` and asks:

> "Use this to create `<appname>` app for me that does `<description>`"

Today the template and platform packages restore publicly from `nuget.org` and ship `tools/dev-cli/`, `.github/`, and 11 `skills/`, but there is no bootstrap skill orchestrating day-one setup, `readme.md` has stale/incomplete install instructions, there is no UML use case model anchoring the scenarios and skill links, and there is no clean-sandbox test verifying the flow end to end.

## Requirements

1. **Ramani Use Case model (`TimeWarp.Ramani.UseCases`)**
   - Define the URL-to-app creation use cases using `TimeWarp.Ramani.UseCases` (actors such as `Human` and `ShellAgent`, subject, use cases, `Include` and conditional `Extend` branches with `ExtensionPoint`s covering missing .NET SDK via `dotnetup`, template flags, skills wiring, rebranding, demo removal, first feature slice, and verification).
   - Map each use case to the skill(s) it points to and emit the Pele diagram representation.
   - Add a Jaribu test that validates the model (`DefinitionValidator`, `UseCaseTrace.Available`, `UseCaseTrace.Play`) and asserts every use case / extension branch in the model maps to a concrete sandbox verification scenario.
2. **Bootstrap skill (`skills/tw-architecture-start/SKILL.md`)**
   - Author an agent-ready bootstrap skill under `skills/` (so it packs into generated apps and is automatically aggregated to `https://timewarp.software/skills/`).
   - Cover `.NET 11` SDK detection (matching `global.json`) and installation via `dotnetup` when missing.
   - Cover exact template installation (`dotnet new install TimeWarp.Architecture --prerelease` while prerelease, plus version pinning) and choosing feature flags (`--api`, `--grpc`, `--web`, `--yarp`, `--postgres`).
   - Document day-one prerequisites explicitly: `git init` + initial commit (required by `tools/dev-cli` `Git.FindRoot()` and `TimeWarp.Build.Tasks`), Aspire CLI matching `<AspireVersion>` + `aspire setup`, Docker/Podman, and `dotnet dev-certs https --trust`.
   - Point the agent to where the skills live (`https://timewarp.software/skills/` via `dnx TimeWarp.Skills` / `skills` CLI or `npx skills`, plus local `./skills/` inside the generated app) so the agent adds/wires skills to fit the consumer's harness without assuming one harness directory layout.
   - Walk through the end-to-end creation sequence: `dotnet run tools/dev-cli/dev.cs -- self-install`, rebranding (`tw-brand`), trimming demo slices (`tw-slice-isolation`), scaffolding the user's first feature slice (`tw-feature-placement`, `tw-web-api-contracts`, `tw-aggregate-pattern`, `tw-blazor`), and running proof gates (`dev build`, `dev test`, `dev run`).
   - Pass `dev lint-skills`.
3. **Update root `readme.md`**
   - Fix stale `dotnet-10.0` badge to `11.0` (matching `global.json` / `Directory.Build.props`).
   - Update `dotnet new --install TimeWarp.Architecture` to modern `dotnet new install` with prerelease guidance so agents do not accidentally install the old `1.0.15+6.0.402` (.NET 6) stable.
   - Document template flags, prerequisites (`dotnetup`, `git init`, Aspire CLI, container runtime), and link to `https://timewarp.software/architecture/start/`.
4. **Clean-sandbox verification test**
   - Add a sandbox test (Jaribu runfile / test lane) that starts from a clean directory/environment without preinstalled template or skills, exercises the documented bootstrap flow (template install, `dotnet new`, `git init`, `dev self-install`, `dev build`, `dev test`, and custom app adaptation checks), and ties coverage back to the Ramani use case scenarios.

## Checklist

- [ ] Add `TimeWarp.Ramani.UseCases` model defining the URL-to-app use cases, skill mappings, and Jaribu trace/coverage tests
- [ ] Author `skills/tw-architecture-start/SKILL.md` covering `dotnetup`, template flags, `git init`, prerequisites, `TimeWarp.Skills` / local `./skills/` discovery, and first-feature workflow
- [ ] Update root `readme.md` (SDK badge, prerelease `dotnet new install`, flags, prerequisites, link to `https://timewarp.software/architecture/start/`)
- [ ] Add clean-sandbox test exercising the bootstrap use case scenarios
- [ ] Run proof gates: `dev build`, `dev lint-skills`, `dev template-smoke`, and the new Ramani + sandbox tests

## Session

- Created: 3298103 (2026-12-02)

## Notes

- Companion tasks across sibling repositories:
  - `timewarp-software` task `052`: author `/architecture/start/` getting started page and fix `Template` package install snippet on `/packages/timewarp.architecture/`.
  - `timewarp-flow` task `235`: publish baseline consumer skills (`tw-csharp`, `tw-agent-context-regions`, `tw-dev-cli`, `tw-runfiles`, `tw-playwright`) so `timewarp.software/skills/` aggregates them.
  - `timewarp-ganda` task `776`: release `TimeWarp.Skills` to `nuget.org` with well-known URL discovery (`https://timewarp.software/`) and updated readme.
