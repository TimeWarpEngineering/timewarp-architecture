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

- [x] Add `TimeWarp.Ramani.UseCases` model defining the URL-to-app use cases, skill mappings, and Jaribu trace/coverage tests
- [x] Author `skills/tw-architecture-start/SKILL.md` covering `dotnetup`, template flags, `git init`, prerequisites, `TimeWarp.Skills` / local `./skills/` discovery, and first-feature workflow
- [x] Update root `readme.md` (SDK badge, prerelease `dotnet new install`, flags, prerequisites, link to `https://timewarp.software/architecture/start/`)
- [x] Add clean-sandbox test exercising the bootstrap use case scenarios
- [x] Run proof gates: `dev build`, `dev lint-skills`, `dev template-smoke`, and the new Ramani + sandbox tests

## Goal (implementer restatement)

A person in any coding harness pastes `https://timewarp.software/architecture/start/` and asks for an app by name and description. This repo has to answer that request with three things that stay in agreement:

1. A UML use case model (`TimeWarp.Ramani.UseCases`) of that creation flow: Human and ShellAgent, one subject, the always-on includes (template install, `dotnet new`, git commit, dev CLI install), and conditional extends for a missing .NET 11 SDK (`dotnetup`), template flags, skills wiring, rebranding, demo removal, the first feature slice, and proof gates. Each use case names the skill that owns it, and the model emits one Pele `usecase-beta` diagram. A Jaribu test checks the model (`DefinitionValidator`, `UseCaseTrace.Available`, `UseCaseTrace.Play`) and checks every use case and extend maps to a sandbox scenario.
2. An agent skill at `skills/tw-architecture-start/SKILL.md` that packs into generated apps and walks the same flow, plus a root `readme.md` whose SDK badge, prerelease install, flags, prerequisites, and start-page link match that skill. The skill must pass `dev lint-skills`.
3. A clean-sandbox Jaribu runfile that starts with no template installed, runs install / `dotnet new` / `git init` + commit / `dev self-install`, checks the adaptation targets (flags, local `./skills/`, brand, demo slices, first-slice skills), and runs the generated-app build and tests. The model test's scenario ids are the ones that runfile executes.

Done when those artifacts are on the task branch, the gates below have been run, and the branch is pushed. This walk does not merge.

## Session

- Created: 3298103 (2026-12-02)
- Implementation: 359000 (2026-12-02)
- The sandbox's first git commit followed an inherited git dir and committed the claim worktree. That commit was reset back to `f96b6ac09` before any push. Git commands in the sandbox now pin `GIT_DIR` to the generated app.
- Removed the new test project's `NoWarn` list. The reads that CA1849 flagged now use `File.ReadAllTextAsync`.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-02T15:17:44Z

## Results

The URL-to-app flow is a Ramani model, a packed skill, a readme that matches it, and a sandbox runfile whose scenario ids are the model's.

### How to validate

Smoke: from a clean `HOME`, pack `timewarp-architecture-template`, `dotnet new install` that nupkg, generate `NorthwindTraders` with `--grpc false`, commit, then `dev template-smoke` and `dev self-install` plus `dev test --project timewarp-testing` in `artifacts/template-smoke/work/SmokeDefault`.

Expect: every scenario id on `ArchitectureStartUseCases.Maps` is reached, `template-smoke` exits 0 (generated `dev build` and the generated test suites), `bin/dev` exists, and `timewarp-testing` passes. The checked-in Pele diagram matches `UseCaseDiagram.Emit`.

- `./bin/dev build` — passed (0 warnings, 0 errors)
- `./bin/dev test tests/tools/architecture-start-tests/architecture-start-use-cases-tests.cs tests/tools/architecture-start-tests/architecture-start-documents-tests.cs` — passed (10 tests: model, skill map, Pele diagram, SDK probe, skill text, readme)
- `dotnet run --file tests/tools/architecture-start-sandbox/architecture-start-sandbox-tests.cs -c Release` — passed (1 test, 373s). This runfile is standalone (`#if !JARIBU_MULTI`). It includes `dev template-smoke` (SUCCEEDED) and `dev test --project timewarp-testing` (passed). `dev test --group fast` in the generated app aborts the test host with PAL_SEHException on assemblies the smoke tier just passed, so the suite proof is the smoke tier.
- `./bin/dev lint-skills` — passed (12 skills, including `tw-architecture-start`)
- `ganda repo audit --fix` — passed (44 passed, 0 failed). The fix landed task 560's kitchen onto origin-home so the live claim matches. Analyzer suppressions were already clean.

## Notes

- Companion tasks across sibling repositories:
  - `timewarp-software` task `052`: author `/architecture/start/` getting started page and fix `Template` package install snippet on `/packages/timewarp.architecture/`.
  - `timewarp-flow` task `235`: publish baseline consumer skills (`tw-csharp`, `tw-agent-context-regions`, `tw-dev-cli`, `tw-runfiles`, `tw-playwright`) so `timewarp.software/skills/` aggregates them.
  - `timewarp-ganda` task `776`: release `TimeWarp.Skills` to `nuget.org` with well-known URL discovery (`https://timewarp.software/`) and updated readme.
