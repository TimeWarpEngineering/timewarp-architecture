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
- Emit `public partial void Name(<parameters>);` from the bound parameter `TypeName` (not
  Ramani's `TypeOf` rewrite). No return type when the model omits `Returns`. Role's setters stay
  `IEnumerable<string>`.
- Declare `UpdateDetails`, `SetPermissions`, `SetAgentScopes`, and `EnsureRemovable` on
  `RolesModel`. Mark those four methods `partial` in `role-domain.cs` and keep their bodies.
  `Create` stays hand-written. `partial` is not part of the metadata signature.
- Generator tests on a throwaway model: a declaration with no body is CS8795; a `Pre` is TWE021.
  Role is the product switch in this same task.

Acceptance: Role's member metadata is unchanged (including the four methods); existing Role tests
are unedited; `RolesModel.Definition()` reports the four operations; `dev build` is 0 warnings
(TWA0040 still sees the public mutations); the class-model golden is regenerated;
`has-pending-model-changes` is clean.

## Checklist

- [x] Ramani pins at the release that ships 047 (1.0.0-beta.30, already pinned; groom 2026-12-12)
- [ ] TWE021 lifted for plain operations; `Pre`, `Post` and guarded operations stay TWE021
- [ ] Generator emits `public partial void Name(<parameters>);` from the bound `TypeName`
- [ ] Four operations on `RolesModel`; `partial` added to the four methods in `role-domain.cs`
- [ ] Throwaway-model generator tests: missing body fails, `Pre` gets TWE021
- [ ] Proof: Role metadata diff unchanged; existing Role tests unedited; golden regenerated;
      `has-pending-model-changes` clean; `dev build` 0 warnings

## Session

- Implement oracle: implemented by implementer-cursor (cursor, vendor unknown, model cursor-grok-4.6-high), session 1c1414b1-bd8c-4c8f-9f99-8e8214a82ac4, max-turns uncapped (no --max-turns flag; bound 500), Blocked — 2026-12-11T23:44:32Z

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
