# Generate Role's four operation signatures as partial declarations from the model

## Description

From task 587, which evaluated the follow-ups to the Role pilot. Steven approved this on 2026-12-11. The Role class model (task 586) holds
structure only. This task adds Role's four operation signatures to the model and generates them as
`partial` declarations, so the class diagram shows them and a missing body fails the build.

Timewarp-ramani task 047 (untyped operations, G4) shipped in `TimeWarp.Ramani.Classes` 1.0.0-beta.30, and `Directory.Packages.props` already pins `TimeWarp.Ramani.Classes` and `TimeWarp.Ramani.Classes.Generators.Sources` at 1.0.0-beta.30, so no pin change is needed.

**Scope:**

- Lift the TWE021 in `domain-class-reader.cs` that refuses every operation. An operation is
  allowed on a domain-profile class. `Pre`, `Post`, and a guarded operation stay TWE021, because
  G4 does not carry them and this generator must not invent bodies.
- Emit `public partial void Name(<parameters>);` on the generated class partial. The parameter
  type is the bound `TypeName`, not Ramani's `TypeOf` rewrite (`0..*` becomes
  `IReadOnlyList<T>` there). Role's setters take `IEnumerable<string>`, and the partials have to
  match the methods that already exist. No return type when the model omits `Returns`.
- Put the four operations on `RolesModel`: `UpdateDetails(string, string)`,
  `SetPermissions(IEnumerable<string>)`, `SetAgentScopes(IEnumerable<string>)`,
  `EnsureRemovable()`. Add `partial` to those four methods in `role-domain.cs`. The bodies stay.
  `Create` stays hand-written. `partial` is not part of the metadata signature.
- A throwaway model in the generator tests covers a missing body (the declaration alone does not
  satisfy the partial) and a `Pre` (TWE021). Role is the switch, in the same task, because the
  proof is that Role's surface does not change.

**Proof:** metadata diff of `Role` unchanged, including the four methods; existing Role tests
unedited; `RolesModel.Definition()` reports the four operations; `dev build` 0 warnings
(TWA0040 still sees the public mutations); golden regenerated; `dotnet ef migrations
has-pending-model-changes` clean, since a method is not a column.

**Out of scope:** operation bodies, preconditions, postconditions, factories, and any other
aggregate.

## Goal (implementer restatement)

Put Role's four named mutations on the class model and generate them as public `partial`
declarations, so the diagram shows them and a missing body is a compile error, without changing
Role's metadata or schema.

- Allow a plain operation on a TimeWarp-domain class: lift the TWE021 that refuses every
  operation. Still refuse `Pre`, `Post`, and `Guarded` (G4 does not carry them; this generator
  does not invent bodies).
- Emit `public partial void Name(<parameters>);`. A single-valued parameter is its bound
  `TypeName`; a multi-valued parameter (upper bound greater than 1) is `IEnumerable<T>` of that
  type. Ramani CM009 rejects `IEnumerable<string>` as a `TypeName`, so `SetPermissions` and
  `SetAgentScopes` are modelled as `string` with multiplicity `0..*`. That is not Ramani's
  `TypeOf` rewrite (`IReadOnlyList<T>`). No return type when the model omits `Returns`.
- Fix pass (review round 1 M1): every operation multiplicity is emitted or refused, never ignored.
  A parameter or return of `1` is the bound type and `0..1` is that type with `?` (the attribute
  rule). A many-valued parameter is `IEnumerable<T>`. A many-valued return, or any other parameter
  multiplicity, is TWE021 naming the rule. Generator tests cover a single-valued `Returns`, a `0..1`
  parameter and return, and the many-valued return refusal.
- Declare `UpdateDetails`, `SetPermissions`, `SetAgentScopes`, and `EnsureRemovable` on
  `RolesModel`. Mark those four methods `partial` in `role-domain.cs` and keep their bodies.
  `Create` stays hand-written. `partial` is not part of the metadata signature.
- Generator tests on a throwaway model: a declaration with no body is CS8795; a `Pre` is TWE021;
  a multi-valued parameter emits `IEnumerable<T>`. Role is the product switch in this same task.

Acceptance: Role's member metadata is unchanged (including the four methods); existing Role tests
are unedited; `RolesModel.Definition()` reports the four operations; `dev build` is 0 warnings
(TWA0040 still sees the public mutations); the class-model golden is regenerated;
`has-pending-model-changes` is clean.

## Checklist

- [x] Ramani pins at the release that ships 047 (1.0.0-beta.30, already pinned; groom 2026-12-12)
- [x] TWE021 lifted for plain operations; `Pre`, `Post` and guarded operations stay TWE021
- [x] Generator emits `public partial void Name(<parameters>);`; many-valued parameters are `IEnumerable<T>`
- [x] Four operations on `RolesModel`; `partial` added to the four methods in `role-domain.cs`
- [x] Throwaway-model generator tests: missing body fails, `Pre` gets TWE021, many-valued param emits `IEnumerable<T>`
- [x] Proof: Role metadata diff unchanged; existing Role tests unedited; golden regenerated;
      `has-pending-model-changes` clean; `dev build` 0 warnings

## Session

- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high), session 1c1414b1-bd8c-4c8f-9f99-8e8214a82ac4, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-11T23:44:32Z
- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high), session 63372eaf-184d-4d46-a9cc-b925b26b2e5f, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-12T00:20:26Z
- Review oracle round 1: claude (Opus 5.5), effort 2, roster general, turn cap 120 — 2026-12-12. Findings M1 (bug, open), M2 (nit, open); fix pass requested. Ledger: `review/round-1/merged.md`.
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session cd4dfcd0-0cd5-4223-b70e-5f0b30bb63ea, max-turns 120, artifacts general.md, merged.md — 2026-12-12T00:22:10Z
- Implement oracle: implement-fix-2 by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 897f3d42-266d-4432-b4b1-2cf28b69e270, max-turns 500, Done — 2026-12-12T00:36:33Z
- Review oracle round 2: claude (Opus 5.5), effort 2, roster general, turn cap 120 — 2026-12-12. M1, M2 re-verified fixed; no new findings; disposition clean. Ledger: `review/round-2/merged.md`.

## Blocked

2026-12-11: Ramani CM009/ModelTypes rejects IEnumerable<string> on untyped operation parameters (scalars and model classifiers only). Unblock: TimeWarp.Ramani.Classes accepts IEnumerable<string> (or any C# type, matching attributes) as Parameter TypeName, released and pinned here. https://github.com/TimeWarpEngineering/timewarp-ramani Uncommitted claim worktree changes: M skills/tw-aggregate-pattern/SKILL.md M source/analyzers/timewarp-architecture-analyzers/AnalyzerReleases.Unshipped.md M source/analyzers/timewarp-architecture-analyzers/generators/domain-class-reader.cs M source/analyzers/timewarp-architecture-analyzers/generators/domain-model-emitter.cs M source/analyzers/timewarp-architecture-analyzers/generators/domain-model-model.cs M source/analyzers/timewarp-architecture-analyzers/generators/domain-model-reader.cs M tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs

- https://github.com/TimeWarpEngineering/timewarp-ramani

## Parked

2026-12-11 at implement: Ramani CM009/ModelTypes rejects IEnumerable<string> on untyped operation parameters (scalars and model classifiers only). Unblock: TimeWarp.Ramani.Classes accepts IEnumerable<string> (or any C# type, matching attributes) as Parameter TypeName, released and pinned here. https://github.com/TimeWarpEngineering/timewarp-ramani Uncommitted claim worktree changes: M skills/tw-aggregate-pattern/SKILL.md M source/analyzers/timewarp-architecture-analyzers/AnalyzerReleases.Unshipped.md M source/analyzers/timewarp-architecture-analyzers/generators/domain-class-reader.cs M source/analyzers/timewarp-architecture-analyzers/generators/domain-model-emitter.cs M source/analyzers/timewarp-architecture-analyzers/generators/domain-model-model.cs M source/analyzers/timewarp-architecture-analyzers/generators/domain-model-reader.cs M tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs

No failing command output.

## Resume note (2026-12-12): option A for the IEnumerable<string> parameters

The first implement pass blocked: Ramani CM009 accepts only model classifiers and the `ModelTypes` scalars as operation parameter types, so `IEnumerable<string>` cannot be written as a parameter `TypeName`. Steven chose option A (2026-12-12); no Ramani change.

- Model `SetPermissions` and `SetAgentScopes` parameters as `string` with multiplicity `0..*` (Ramani accepts parameter multiplicities, CM001).
- This replaces the card's rule "the parameter type is the bound `TypeName`, not Ramani's `TypeOf` rewrite". New rule for this generator: a single-valued parameter is its bound `TypeName`; a multi-valued parameter (upper bound > 1) is `IEnumerable<T>` of that type, so the generated partials match Role's existing `IEnumerable<string>` methods. Record the rule and why in the generator's Design region and in `tw-aggregate-pattern`.
- Add a generator test for a multi-valued parameter (emits `IEnumerable<T>`) and keep the missing-body and `Pre` (TWE021) tests.
- The proof is unchanged: `Role` metadata diff is empty, existing Role tests unedited, golden regenerated, `has-pending-model-changes` clean (note `dev db add-migration` / EF design time may fail on the Ramani assembly; that is task 607, not this task).

The first pass's uncommitted generator, test, skill and analyzer-release edits were committed as a WIP commit on this branch so the resume keeps them; continue from them.

## Results

Role's four mutations are now on the class model as untyped operations and generated as public
`partial` declarations, so the diagram shows them and a missing body is CS8795. Collection
parameters are modelled as `string` with multiplicity `0..*` and emitted as `IEnumerable<T>`
(option A: Ramani CM009 still rejects `IEnumerable<string>` as a `TypeName`). Role's member
metadata is unchanged; TWA0040 still sees the public setters; the class-model golden includes
the four signatures; EF reports no pending model change. Operation multiplicities follow the
attribute rule: `1` is the bound type, `0..1` is `T?` for a parameter or a return, a many-valued
parameter is `IEnumerable<T>`, and a many-valued return (or any other parameter multiplicity) is
TWE021 naming the rule, so a signature never disagrees with the model.

### How to validate

Smoke: `./bin/dev build`, then `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs tests/container-apps/web/web-domain-tests/domain-model/roles-model-definition-tests.cs tests/container-apps/web/web-domain-tests/role-tests.cs`, then `dotnet ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build`, then `./bin/dev regenerate-generated` and `git diff -- goldens/domain-model/roles`. Template output: `./bin/dev template-smoke` (expect "Template smoke SUCCEEDED").

Expect: the build is 0 warnings; the three test files pass (generator: goldens, compile, second model, layer switches, TWE021 Pre/Guarded, CS8795 missing body, IEnumerable emit, body compiles, Returns emits the bound type, `0..1` parameter and return emit `T?`, many-valued return TWE021; Definition reports the four operations with `string [0..*]` on the two setters; Role Create/UpdateDetails/SetPermissions/SetAgentScopes/product-role/Invariants unchanged); EF reports no pending model change; the regenerate leaves only `role.g.cs` with the four `public partial void` signatures (`IEnumerable<string>` on the setters). `goldens/domain-model/roles/role.g.cs` shows those four declarations after `AgentScopes`. None of these test files has a `#if !JARIBU_MULTI` guard (they are project-based); `./bin/dev test <file>` ran each file's classes.

- `./bin/dev build`: PASS, 0 errors, 0 warnings. First run failed RCS1163 unused `ensureRemovable` on the empty configure lambda; rerun after `static _ => { }` passed in 263.7s.
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs`: PASS (3 classes: throwaway goldens, layer switches, unsupported shapes including Pre TWE021, Guarded TWE021, CS8795 missing body, IEnumerable emit, body compiles).
- `./bin/dev test tests/container-apps/web/web-domain-tests/domain-model/roles-model-definition-tests.cs`: PASS (`Definition_Given_RolesModel`: four operations, `permissionIds`/`scopes` are `string` `[0..*]`).
- `./bin/dev test tests/container-apps/web/web-domain-tests/role-tests.cs`: PASS (6 classes: Create, Update_details, Set_permissions, Set_agent_scopes, Product_role, Invariants). Existing Role tests unedited.
- Combined `./bin/dev test` of those three files: PASS 10 passed, 0 failed in 99.9s.
- Proof, member dump (System.Reflection.Metadata, all declared members) of `Role`, `PermissionGrant`, `AgentScopeGrant`, `RoleEntityTypeConfiguration` from Release `web-domain.dll` / `web-infrastructure.dll`: `UpdateDetails(string name, string description)`, `SetPermissions(IEnumerable<string> permissionIds)`, `SetAgentScopes(IEnumerable<string> scopes)`, `EnsureRemovable()` are ordinary public instance methods (`partial` is not metadata). Private constructor `(RoleId id, string name, string description)`, `PermissionList`, `AgentScopeList`, and every configuration constant unchanged. Compiler-generated `<SetPermissions>b__22_0` / `<>c__DisplayClass22_0` and `<SetAgentScopes>b__23_0` / `<>c__DisplayClass23_0` remain.
- Proof, EF model: `dotnet ef migrations has-pending-model-changes --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj --startup-project source/container-apps/web/projects/web-server/web-server.csproj --context PostgresDbContext --configuration Release --no-build`: "No changes have been made to the model since the last migration."
- Golden: `./bin/dev regenerate-generated` wrote `goldens/domain-model/roles/role.g.cs` with the four operation declarations; the other three role goldens were rewritten identically.
- `./bin/dev lint-skills`: PASS (tw-aggregate-pattern 2/2).
- Fix pass round 1 (M1, M2), on the fix tree:
  - `./bin/dev build`: PASS, 0 errors, 0 warnings in 166.5s.
  - `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs`: PASS 3 passed, 0 failed in 36.2s (adds `OperationReturns_Should_EmitBoundReturnType`, `OperationOptionalParameterAndReturn_Should_EmitNullable`, `OperationManyValuedReturn_Should_ReportTwe021`; each emit case compiles against a hand-written body). Role's multiplicities (`1`, `0..*`) emit as before, so the Role test files and the golden are not touched and were not rerun.
  - `./bin/dev template-smoke`: PASS, "Template smoke SUCCEEDED" (default variant; no `#if` flag or template symbol changed, so no `--matrix`).
  - `./bin/dev lint-skills`: PASS, 17 skills linted, 17 passed.
- `./bin/dev deps check`: not run; no package reference changed and this dev CLI has no `deps` command.
- No UI change, so no screenshot evidence.

### Review disposition

- Rounds: 2. Roster: general. Effort 2.
- Final counts: bug 0 open / 1 fixed / 0 wontfix; suggestion 0; nit 0 open / 1 fixed / 0 wontfix.
- Disposition: **clean** (M1 and M2 fixed in `b3edb6f98`, re-verified in round 2, no new findings).
- Paths: `review/review-framework.md`, `review/round-2/merged.md` (last ledger), `review/disposition.md`.

## Review

- Round 1: Blocked — open M1, M2
- Round 1 fix pass: M1 fixed (multiplicity rule in `domain-class-reader.cs`, Design regions, `tw-aggregate-pattern`, three generator tests); M2 fixed (`dev template-smoke` run and recorded).
- Round 2: Done
