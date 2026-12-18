# Task 637 work log

## Goal (implementer restatement)

- Goal: update `skills/tw-architecture-start/SKILL.md` so the person creating an app chooses a template configuration that fits both the first version and the features they expect to add; a Hello World or prototype request describes immediate scope and does not authorize disabling any template feature.
- Present all five flags (`web`, `api`, `grpc`, `yarp`, `postgres`) before scaffolding, with what each includes, its default, and its prerequisites or dependencies.
- Verify defaults and behavior against the template sources (all five currently default to enabled).
- Ask about the immediate app and the person's roadmap, including capabilities they may want later; if they are unsure, recommend keeping the template defaults.
- Summarize the proposed values for all five flags and wait for explicit confirmation before invoking `dotnet new timewarp-architecture` or otherwise generating the app; a minimal feature request alone cannot confirm a configuration or justify turning flags off.
- Add a skill regression eval for the prompt "Create a Hello World app" that requires all five options to be presented and requires confirmation before any generation.
- Checklist: verify flags/defaults/prerequisites/dependencies against the template; update the option discussion and pre-generation confirmation; add the Hello World eval; run `./bin/dev lint-skills`.

## Review

- Round 1: Changes requested — M1 open
- Round 2: Done
- Round 3: Done
## Notes

Flag facts checked against the template sources:

- `.template.config/template.json` `symbols`: `web`, `api`, `grpc`, `yarp`, `postgres` are all `bool` with `defaultValue` `"true"`.
- `web` off excludes `source/container-apps/web/**`, the AppHost `web-server-resource.cs` and `postgres-resources.cs`, and (condition `!postgres || !web`) the `dev db` commands. The AppHost wires Postgres only inside `#if web` (`program.cs`), so `postgres` needs `web`.
- `api` off excludes `source/container-apps/api/**` (FastEndpoints server with Scalar, weather forecast demo) and the web SPA weather page. `grpc` off excludes `source/container-apps/grpc/**` (superhero, greeter, hello) and the SPA superhero page.
- `yarp` off excludes the yarp project and `ingress-resource.cs`; the AppHost then publishes `web-server` as the Container Apps edge (`WebServerResource.PublishAsContainerAppsEdge`). With it on, `ingress-resource.cs` routes each `WebServerApiRoutePrefixes` prefix (`/api/<segment>/*`), `/api`, and `/api/health` to web-server, the remaining `/api/{**catch-all}` to api (only with `api` on), `/grpc/*` (`IngressPaths.GrpcPathPrefix`) to grpc, and the pathless catch-all to web-server. Corrected in fix pass 2 (review round 1 M1).
- `postgres` off excludes the EF Core stores, `platform/postgres`, and the feedback feature; `web-server/program.cs` registers the in-memory stores either way and adds `PostgresDbModule` and `FeedbackModule` only under `#if postgres`. Postgres needs a container runtime (skill step 2 already says so).

Use case model: the old `ChooseFlags` extend had the condition "the request names feature flags", which this task makes wrong (flags are always presented and confirmed). `ChooseFlags` is now an include of `CreateApp`, between `InstallTemplate` and `GenerateApp`, in `tests/tools/architecture-start-tests/architecture-start-use-cases.cs`, its tests, and the checked-in `use-case-diagram.mmd` (the `PeleDiagram` test proves the diagram equals the model's emit).

The eval adds an explicit `scoring.threshold: 1.0`, so every grader must pass; without it vally lint warns `scoring-defaults-applied` (same binary verdict, now stated).

## Results

`tw-architecture-start` now makes the agent present all five template flags (`web`, `api`, `grpc`, `yarp`, `postgres`) with what each includes, its default (`true`), and its prerequisites and dependencies, all checked against `.template.config/template.json` and the AppHost wiring. The agent asks what the first version does and what the person may add later, recommends the defaults when the person is unsure, shows the five proposed values with the exact command, and waits for an explicit yes before `dotnet new timewarp-architecture`. A Hello World, minimal, or prototype request is stated not to be that confirmation and not a reason to turn a flag off. A new vally eval (`skills/tw-architecture-start/evals/eval.yaml`) runs the prompt "Create a Hello World app" and requires the skill to load, all five `--flag` names in the reply, a confirmation request, no `dotnet new timewarp-architecture` tool call, and an LLM-judged rubric for the same behavior. The use case model now makes flag choice an include of every app creation instead of a conditional extend, and the checked-in diagram matches.

The flag table's ingress sentences follow `ingress-resource.cs`: with `yarp` on, `web-server` owns each hosted `/api/<segment>/*` prefix in `WebServerApiRoutePrefixes` plus `/api` and `/api/health`, the remaining `/api/*` catch-all goes to `api`, `/grpc/*` goes to `grpc`, and other paths go to `web-server`; with `yarp` off and `web` on, the published `web-server` is the Container Apps edge. The documents test now requires that wording and rejects "routes `/api/*` to".

### How to validate

Smoke: read `skills/tw-architecture-start/SKILL.md` step 4 and run `./bin/dev lint-skills`.
Expect: step 4 lists all five flags with default, contents, and dependencies, and requires confirmation of all five before generation; lint reports `tw-architecture-start` passed and `skills/tw-architecture-start/evals/eval.yaml is valid`.

Smoke: `./bin/dev test tests/tools/architecture-start-tests/architecture-start-use-cases-tests.cs tests/tools/architecture-start-tests/architecture-start-documents-tests.cs`.
Expect: 6 passed, including `PeleDiagram_Given_` (diagram equals the model with `ChooseFlags` included).

Gates run on this tree:

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test tests/tools/architecture-start-tests/architecture-start-use-cases-tests.cs`: PASS (4 classes: Definition, SkillMap, PeleDiagram, SdkProbe). Test project file, not a standalone runfile.
- `./bin/dev test tests/tools/architecture-start-tests/architecture-start-documents-tests.cs`: PASS (2 classes: Skill, Readme). Test project file, not a standalone runfile. Both files ran in one call: 6 passed, 0 failed.
- `./bin/dev lint-skills`: PASS, 17 skills linted, both eval specs valid, no warnings.
- `ganda repo audit --fix`: PASS, 47 passed, 0 failed, 0 warnings; `--fix` changed nothing.

Fix pass 2 (review round 1 M1: the api and yarp rows said `/api/*` routes to `api`). Rewrote both cells from `ingress-resource.cs` and `program.cs`, corrected the same sentence in Notes, and extended `Skill_Given_.Text_Should_StateTheBootstrapFlow`. Gates on this tree:

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test tests/tools/architecture-start-tests/architecture-start-documents-tests.cs`: PASS, 2 passed (Skill, Readme), 0 failed. Test project file, not a standalone runfile.
- `./bin/dev lint-skills`: PASS, skill specs linted successfully.
- `ganda repo audit --fix`: PASS, 47 passed, 0 failed, 0 warnings; `--fix` changed nothing.

Fix pass 3 (CI red, `ci (fast)` run 50216668093). `SkillSpecLint_.Arguments_Given_.Repo_Should_FindTheContractsEvalSpec` in `tests/tools/dev-cli-tests/skill-spec-lint-tests.cs` pinned the repo's eval specs to `tw-web-api-contracts` only, and this task added `skills/tw-architecture-start/evals/eval.yaml`. Renamed it `Repo_Should_FindEveryEvalSpec` and changed it to expect both specs in ordinal order. Gates on this tree:

- `./bin/dev build`: PASS, 0 errors, 0 warnings.
- `./bin/dev test tests/tools/dev-cli-tests/skill-spec-lint-tests.cs`: PASS, 5 passed, 0 failed. This is a test project file, not a standalone runfile.
- `ganda repo audit --fix`: PASS, 46 passed, 0 failed, 1 warning (kanban-landed info: task 636 is held off origin-home by another session and this worktree does not land it). `--fix` changed nothing.

### Review

Round 1, effort 2, roster general. Raised 1 bug (M1). Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.

Round 2, effort 1, roster general. Re-reviewed the fix delta (`7ff7aeeb7`) against `ingress-resource.cs` `ConfigureRoutes` and `program.cs` lines 92–97. M1 is fixed. No new findings. Paths: `review/round-2/general.md`, `review/round-2/merged.md`. Gates in the implementer record above were read and not re-run. The implementer restatement matches the task; no misread. No screenshots were listed under evidence/.

Round 3, effort 1, roster general. Re-reviewed the fix delta since round 2 (`caa5fe0a6`: `Repo_Should_FindEveryEvalSpec`). `EvalSpecRelativePaths` orders every `skills/<name>/evals/eval.yaml` with `StringComparer.Ordinal`. The tree has those two specs, and the assertion expects them in that order. The pin stays an exact sequence. M1 stays fixed. No new findings. Final counts: bug 0 open, 1 fixed, 0 wontfix; suggestion 0; nit 0. Disposition: clean (`review/disposition.md`). Paths: `review/review-framework.md`, `review/round-3/general.md`, `review/round-3/merged.md`, `review/disposition.md`. Fix-pass 3 gates in the record above were read and not re-run. The implementer restatement matches the task; no misread. No screenshots were listed under evidence/.

## Session

- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 91f0ae09-c629-49b0-aa30-97d50d3ece62, max-turns 500, Done — 2026-12-18T03:05:36Z
- Review oracle: general, effort 2, round 1, this walk. No separate vendor session id. 2026-12-18. M1 open.
- Review oracle: review by reviewer-grok (grok, vendor xai, model grok-4.7, response model grok-4.7-build), session 01a2871d-76fe-7432-a069-5d2641c93dba, max-turns 120, artifacts general.md, merged.md — 2026-12-18T03:10:26Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session f7f3cc6e-41ee-4c40-b8af-6164425e5d5b, max-turns 500, Done — 2026-12-18T03:17:54Z
- Review oracle: general, effort 1, round 2, this walk. No separate vendor session id. 2026-12-18. M1 fixed. Disposition clean.
- Implement oracle: implement-fix-3 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session ee43c977-91d5-465c-9af8-e6ec2bac3269, max-turns 500, Done — 2026-12-18T03:46:03Z
- Review oracle: general, effort 1, round 3, this walk. No separate vendor session id. 2026-12-18. M1 stays fixed. No new findings. Disposition clean.
