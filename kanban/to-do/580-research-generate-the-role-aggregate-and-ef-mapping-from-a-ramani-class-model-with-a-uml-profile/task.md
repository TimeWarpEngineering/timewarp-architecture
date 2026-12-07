# Research: generate the Role aggregate and EF mapping from a Ramani class model with a UML profile

## Description

Research task (proposal only, no product code). Goal: define domain entities as UML class models in
TimeWarp.Ramani. That gives one correct UML model and a domain diagram. Generators downstream of
that model then emit the aggregate, typed id, and Entity Framework Core mapping. The aim is to
reduce variation: hand-write only what cannot be generated.

Steven, 2026-12-07:

- The Ramani model is the source of truth. Generators are consumers down the pipeline. Ramani's
  current record generator (`TimeWarp.Ramani.Classes.Generators`) is an example with no real
  consumer. The intent is one or more generators reading the same model.
- Domain markers come from a UML Profile: stereotypes («AggregateRoot», «Entity», «ValueObject»,
  «Id») with tagged values (table, schema, max length, precision, owned vs. separate table) and
  profile constraints.
- Operation bodies stay hand-written. Behavior may attach to Ramani state machines, whose entry,
  exit and do behaviors are also hand-written.
- Pilot on Role, because task 473 already hand-wrote it, so generated output can be compared with
  existing code.
- The identity package's persistence may use the model later. Look at Role first before expanding.

## Relation to task 461

461 (resolved 2026-11-05) rejected generating the entity **from the contracts**: "The domain is
built domain-first (UML, aggregates, Profile style); contracts are built UI-first." This task
keeps that split. The source is a domain-first UML model, not the contracts. Contracts stay
UI-first, and the 474 contract-agreement analyzer (TWA0039 to TWA0043) still proves the generated
aggregate satisfies its operation group. 461's line "No aggregate generator ... The domain is
hand-written" is in scope to supersede for model-sourced generation. Steven decides in this RFC.

## What exists today (survey 2026-12-07)

Ramani (`timewarp-ramani`, tasks 001, 003, 004, all 2026-11-06):

- The `ClassModel.Named(...)` DSL covers classes, abstract classes, enumerations, attributes with
  multiplicity, association, aggregation, composition, generalization, string invariants, and
  operations with Pre/Post/Guarded. Object models (instance specifications) serve as fixtures.
- The generator (`source/timewarp-ramani-classes-generators/`, `emitters/class-model-emitter.cs`,
  `operation-emitter.cs`) emits `partial record` types plus enums, `Violations()`, and operation
  wrappers over `private partial XCore`. Composition, aggregation and association emit identically.
- No stereotype, key, id, table or EF concept exists in the DSL or the emitter.
- Open from 001: required back-reference "shells" with immutable records. An id-instead-of-object
  reference was one candidate.
- A Pele class-diagram renderer exists (`timewarp-ramani-classes-pele`, Blazor demo `/classes`).

Architecture:

- Role was hand-written in 473: `role-domain.cs` (155 lines), `role-id-ids.cs` (22),
  `role-entity-type-configuration-infrastructure.cs` (88), EF and in-memory stores, plus
  `i-role-store-application.cs`. That is about 800 lines in total under
  `source/container-apps/web/features/admin/roles/`. The golden pattern is Profile
  (`skills/tw-aggregate-pattern/SKILL.md`).
- The only domain generator is typed ids (`typed-id-source-generator.cs`). Nothing generates EF
  configuration.
- 476: projection and mutation glue in handlers stays hand-written (Steven, 2026-11-05).

Jenzi 012 (to-do) researches DSL + fluent builder + source generation as a cross-repo software
factory pattern, and compares the Ramani generators. Reference it. Do not duplicate it.

## Decisions for the RFC

1. **UML Profile support in Ramani: conform to the UML 2.5.1 profile mechanism.** Decided
   (Steven, 2026-12-07): Ramani implements the spec's profiles, not a Ramani-specific marker
   scheme. The ballot argues details, not whether to follow the spec.
   - In: Profile (a Package of stereotypes), Stereotype (including generalization and abstract
     stereotypes), Extension to a metaclass with `isRequired`, typed stereotype properties with
     defaults (UML 2's form of tagged values), ProfileApplication (with `isStrict`), and constraints
     on stereotypes.
   - Extension targets are only the metaclasses Ramani models: Class, Property (attribute and
     association end), Association, Operation, Enumeration, Generalization.
   - Constraints are C# predicates, the same as Ramani invariants and Pre/Post. No OCL.
   - Stereotypes are C# types, so property values are compile-time checked and a downstream
     generator gets a typed view. No string-keyed lookup.
   - Validation: new CM diagnostics for a stereotype on the wrong metaclass, a missing required
     stereotype, a missing or mistyped property value, and a failed constraint.
   - Notation: Pele renders `«Stereotype»` and `{name = value}` per the spec.
   - **No XMI. Not now, not later** (Steven, 2026-12-07). We are not importing or exporting; the
     Ramani model is the model.
   - The TimeWarp domain/EF profile (AggregateRoot, Entity, ValueObject, Id, table/schema, storage
     kind and so on) is an ordinary profile built on this mechanism. It lives with its consumer, not
     in Ramani's public packages.
   - Open for the ballot: the DSL shape for declaring and applying profiles, and which spec rules
     (for example `isStrict`, metaclass restrictions on the profile) are worth implementing in the
     first cut.
2. **How a downstream generator reads the model.** Options include: Ramani ships its
   locator/interpreter/model as a library that other generator assemblies reference; or each
   generator re-parses the `ClassModel` chain; or an emitted intermediate (for example generated
   JSON or AdditionalFiles). Cover incrementality, packaging (analyzer assemblies referencing each
   other), and turning Ramani's record emitter off for models another generator owns.
3. **What is generated vs. hand-written for Role.** Candidates to generate: `RoleId`, the `Role`
   partial on `Entity<RoleId>, IAggregateRoot` (fields, private child lists, the parameterless
   constructor EF needs), owned children, `IRoleStore`, the in-memory store, and
   `RoleEntityTypeConfiguration` (table, schema, key, id converters, `OwnsMany`, lengths). Hand-written:
   operation bodies and anything that takes the principal or clock. List each Role file with its
   disposition.
4. **Invariants.** Generate them from Ramani invariant predicates, or keep them hand-written (461
   Decision 4B, 3 to 0). Note that predicates are strings today with no error codes or messages.
5. **Supersede 461 for model-sourced generation.** State exactly which 461 lines change and which
   stand (no generation from contracts).
6. **Pilot proof.** Generated Role compared with the 473 hand-written Role. TWA0039 to TWA0043 stay
   clean. `dotnet ef migrations add` shows no model diff. Existing Role tests pass unchanged.

## Out of scope

- Implementation (follow-ups are proposed by the RFC, then filed).
- XMI import or export, in any form.
- Identity package persistence. Record it as a follow-up to evaluate after Role.
- Handler projection and mutation glue (476 stands unless the RFC argues otherwise).

## Checklist

- [ ] RFC authored: `rfc/rfc.md` with Decisions 1 to 6, options, and real code quoted from Ramani and Role
- [ ] Sketch the Role class model in the Ramani DSL with the proposed profile applied (proposal code, marked)
- [ ] Sketch the generated Role output next to the 473 hand-written files (proposal code, marked)
- [ ] Ballots collected (tw-rfc-ballot; at least one adversarial reviewer)
- [ ] Tally and Steven resolves dissent
- [ ] Fold-in: list follow-up tasks per repo (Ramani profile support, Ramani model-reader API, architecture generator, Role pilot), for Steven to approve before filing

## References

- architecture: 461 (rfc/rfc.md, Final resolution), 473, 474, 475, 476, backlog 118
- ramani: 001, 003, 004, 021, 023
- jenzi: 012
- `skills/tw-aggregate-pattern/SKILL.md`

## Session

- Created: 688f3c55-a290-4dc9-a5b1-87e5393345b6 (2026-12-07), filed from a timewarp-jenzi session

## Notes

Survey done read-only on 2026-12-07: architecture master `d27b77e12`, ramani master `6b9b217`.
