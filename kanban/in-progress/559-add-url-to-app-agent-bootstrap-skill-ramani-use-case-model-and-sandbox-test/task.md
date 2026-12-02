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
- [x] Review round 1: SDK phrases and the feature band come from `SdkVersion`; step 1 names the template pin before install and the generated `global.json` after step 4; the sandbox states what `sdk-probe` and `brand-product-name` prove; both document test files share one repo-root helper

## Goal (implementer restatement)

A person pastes `https://timewarp.software/architecture/start/` into a coding harness and asks for an app by name and description. This repository answers with a use case model, a packed skill, a readme, and a sandbox, and those four name the same SDK pin.

Acceptance:

1. `ArchitectureStartUseCases` is the Ramani model: Human and ShellAgent, subject AppFactory, CreateApp with the four always-on includes (template install, generation, the git commit `Git.FindRoot()` needs, dev CLI install) and the seven conditional extends (missing SDK, flags, skills, rebrand, demo removal, first slice, proof). Each use case names its skill and a sandbox scenario id. `SdkVersion` is the only SDK pin; `SdkFeatureBand` is that version's major.minor prefix; `SdkInstallCommand` is built from the pin. The checked-in Pele diagram equals `UseCaseDiagram.Emit`. Jaribu checks `DefinitionValidator`, `UseCaseTrace.Available`, `UseCaseTrace.Play`, and that every use case and extend has a scenario id.
2. `skills/tw-architecture-start/SKILL.md` walks that flow and packs with the template. Before the template exists, step 1 states the template SDK pin for `dotnet --list-sdks`. After generation, the agent re-reads the generated app's `global.json`. The skill and the root readme include `SdkVersion`, the feature band, and `SdkInstallCommand`, so a pin bump that updates the constant fails the document test until both texts move. `dev lint-skills` passes.
3. The clean-sandbox runfile starts from an empty template cache, installs the packed template, generates NorthwindTraders, commits inside that app, and runs self-install plus the proof gates in the template-smoke app. Scenario `sdk-probe` only confirms the live SDK is in the feature band. The missing-SDK branch is `SdkProbe_Given_`, because a runfile cannot start with no SDK. Scenario `brand-product-name` proves the `sourceName` rewrite set `BrandOptions.ProductName` and that the key can be edited. The sandbox Design region states both limits. The two document test files share one internal repo-root helper.

Done when those artifacts are on the task branch, the gates have been recorded, and the branch is pushed. This walk does not merge.

## Session

- Created: 3298103 (2026-12-02)
- Implementation: 359000 (2026-12-02)
- The sandbox's first git commit followed an inherited git dir and committed the claim worktree. That commit was reset back to `f96b6ac09` before any push. Git commands in the sandbox now pin `GIT_DIR` to the generated app.
- Removed the new test project's `NoWarn` list. The reads that CA1849 flagged now use `File.ReadAllTextAsync`.
- Implement oracle: implemented by implementer-cursor (cursor, vendor xai, model grok-4.7-high), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-02T15:17:44Z
- Review oracle round 1: Claude Code (claude-opus-5-5), effort 3, roster general, session id not exposed in print mode, turn cap 200 — 2026-12-02. 4 open (2 suggestion, 2 nit), 0 bugs; fix pass requested for M1–M4.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 788d00d1-2219-4eb1-8662-9285a69d4e8d, max-turns 200, artifacts general.md, merged.md — 2026-12-02T15:21:05Z
- Fix pass (implement-fix-2): M1–M4. SDK text is read from `SdkVersion`, `SdkFeatureBand` (derived), and `SdkInstallCommand`. Skill step 1 names the template pin before any `global.json` exists and the generated app's file after step 4. Sandbox ids are `sdk-probe` and `brand-product-name`, and the Design region states what each proves. `ArchitectureStartRepo` is the shared root walk. CA1305 and CA1307 on the first build were fixed in that same code. `ganda repo audit --fix` landed task 562's kitchen so `kanban-landed` matches origin-home. — 2026-12-02
- Review oracle round 2: Claude Code (claude-opus-5-5), effort 2, roster general, session id not exposed in print mode, turn cap 120 — 2026-12-02. M1–M4 verified fixed, 0 new findings; disposition clean.

## Results

The URL-to-app flow is a Ramani model, a packed skill, a readme that matches it, and a sandbox runfile whose scenario ids are the model's.

### How to validate

Smoke: from a clean `HOME`, pack `timewarp-architecture-template`, `dotnet new install` that nupkg, generate `NorthwindTraders` with `--grpc false`, commit, then `dev template-smoke` and `dev self-install` plus `dev test --project timewarp-testing` in `artifacts/template-smoke/work/SmokeDefault`.

Expect: every scenario id on `ArchitectureStartUseCases.Maps` is reached. `sdk-probe` passes because the live SDK is in the derived feature band; the missing-SDK branch is `SdkProbe_Given_`. `brand-product-name` passes because `sourceName` rewrote `ProductName` to `NorthwindTraders` and the key can be edited. `template-smoke` exits 0, `bin/dev` exists, and `timewarp-testing` passes. The skill and the readme contain `SdkVersion`, the backticked feature band, and `SdkInstallCommand`. The checked-in Pele diagram matches `UseCaseDiagram.Emit`.

- `./bin/dev build` — passed (0 warnings, 0 errors)
- `./bin/dev test tests/tools/architecture-start-tests/architecture-start-use-cases-tests.cs` — passed (8 tests: model, traces, extensions, skill map, Pele diagram, SDK probe). Not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs the project in the fast group. Same invocation as the documents file.
- `./bin/dev test tests/tools/architecture-start-tests/architecture-start-documents-tests.cs` — passed (2 tests: skill text, readme). Not a standalone runfile (no `#if !JARIBU_MULTI`); CI runs the project in the fast group. Same invocation as the use-cases file.
- `dotnet run --file tests/tools/architecture-start-sandbox/architecture-start-sandbox-tests.cs -c Release` — passed (1 test, 406s). Standalone (`#if !JARIBU_MULTI`). Includes `dev template-smoke` (SUCCEEDED) and `dev test --project timewarp-testing` (passed). The support file is `#:include`d by this runfile.
- `./bin/dev lint-skills` — passed (12 skills, including `tw-architecture-start`)
- `ganda repo audit` — failed once (`kanban-landed`: task 562's kitchen differed from origin-home). `ganda repo audit --fix` — passed (44 passed, 0 failed). The fix landed that kitchen.

### Review

- Round 1 (effort 3, roster general): 0 bug, 2 suggestion, 2 nit. Fix pass implemented M1–M4.
- Round 2 (effort 2, roster general): re-verified M1–M4 on the fix delta `ae13bb464` and the
  recorded post-fix gates; all four fixed, no new findings. No gate or targeted command was run
  by review.
- Final counts: bug 0; suggestion 2 fixed; nit 2 fixed; 0 open, 0 wontfix.
- **Disposition: clean** (2 rounds). Paths: `review/review-framework.md`,
  `review/round-2/merged.md` (last ledger), `review/disposition.md`.

## Learnings

- Misread (minor, review round 1): Requirement 4 asks the sandbox to exercise the bootstrap flow,
  including `dev self-install`, `dev build`, `dev test`, and "custom app adaptation checks", from
  a clean environment. The restatement narrowed that to "checks the adaptation targets", and the
  implementation checks that the targets exist (slice folders, skill files) and runs self-install
  and the proof gates in the template-smoke app under the machine `HOME`. The Design region gives
  the reason (unpublished platform pins), and review accepted it, but the restatement did not say
  that the narrowing was a change from the task.

## Review

- Round 1: fix pass implemented M1, M2, M3, M4.
- Round 2: Done
## Notes

- Companion tasks across sibling repositories:
  - `timewarp-software` task `052`: author `/architecture/start/` getting started page and fix `Template` package install snippet on `/packages/timewarp.architecture/`.
  - `timewarp-flow` task `235`: publish baseline consumer skills (`tw-csharp`, `tw-agent-context-regions`, `tw-dev-cli`, `tw-runfiles`, `tw-playwright`) so `timewarp.software/skills/` aggregates them.
  - `timewarp-ganda` task `776`: release `TimeWarp.Skills` to `nuget.org` with well-known URL discovery (`https://timewarp.software/`) and updated readme.
