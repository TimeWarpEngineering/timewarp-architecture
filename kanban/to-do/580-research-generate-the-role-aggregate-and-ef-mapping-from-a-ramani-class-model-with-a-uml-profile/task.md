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

## Goal (implementer restatement)

Write a decision RFC, with no product code, for making a Ramani UML class model the source of
truth for a domain aggregate and generating the aggregate, its children, its store and its EF Core
mapping from that model. Role (task 473) is the pilot, so every proposal is checked against the
Role files that exist today.

Acceptance for this pass (the implement node):

- `rfc/rfc.md` exists in this task folder and covers Decisions 1 to 6 with options, trade-offs and
  an author lean, quoting real code from Ramani (master `6b9b217`) and the Role slice.
- Decision 1 follows the already-decided UML 2.5.1 profile mechanism (no XMI, C# predicates, C#
  stereotype types) and leaves only the DSL shape and first-cut spec rules open.
- Decision 3 lists every Role-slice file with a disposition: generated, hand-written, or split.
- Decision 5 names the exact 461 lines that change and the ones that stand.
- A sketch of the Role class model in the Ramani DSL with the domain profile applied, and a sketch
  of the generated output next to the 473 hand-written code, both marked as proposal code.
- No product code changes. The ballot, tally and fold-in are later steps and are not run here.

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

## Resume note (2026-12-09)

Reopened after task-work walk 20261208t144059z merged PR #775 and collected this task with three
checklist items open (ballots, tally, fold-in). That walk's implement prompt said not to run
tw-rfc-ballot, review was skipped as "no product diff", and the task closed. The RFC is not done.

This round does not rewrite the RFC. `rfc/rfc.md` and both sketches stand as authored. This round:

1. Collect ballots per `tw-rfc-ballot`, using the ballot template in `rfc/rfc.md`: at least two
   reviewers on different models, at least one adversarial (argues against the author leans and
   looks for what the RFC missed, starting with the two unverified claims it flags: analyzer
   load-context isolation for a shared generator library, and room for stereotypes in Pele's
   `RenderClass`). Write each as `rfc/<reviewer>-ballot.md` and merge them under
   **Reviewer opinions**.
2. Fill **Tally**: per decision, the votes, where reviewers agree with the author lean, and each
   point of dissent stated as a question for Steven.
3. Write the fold-in proposal: the follow-up task list per repo (timewarp-ramani and
   timewarp-architecture), each with title, scope, depends-on, and which decision it implements,
   revised by the ballots. Do not file the tasks. Steven approves the list first.
4. Stop for Steven's ruling. Leave "Tally and Steven resolves dissent" and "Fold-in" unchecked
   until he rules. Do not mark this task done.

why: Steven 2026-12-09, 580 closed with the RFC half done

## Checklist

- [x] RFC authored: `rfc/rfc.md` with Decisions 1 to 6, options, and real code quoted from Ramani and Role
- [x] Sketch the Role class model in the Ramani DSL with the proposed profile applied (proposal code, marked)
- [x] Sketch the generated Role output next to the 473 hand-written files (proposal code, marked)
- [ ] Ballots collected (tw-rfc-ballot; at least one adversarial reviewer)
- [ ] Tally and Steven resolves dissent
- [ ] Fold-in: list follow-up tasks per repo (Ramani profile support, Ramani model-reader API, architecture generator, Role pilot), for Steven to approve before filing

## Results

Research only: this pass adds the decision RFC for task 580 and its two proposal sketches under
`rfc/`, with no product code. `rfc/rfc.md` covers Decisions 1 to 6. It quotes Ramani master
`6b9b217` and the 473 Role files. It lists five Ramani gaps that Role hits before a profile
helps: navigability, `isDerived`, stereotype application on properties, untyped operations, and
`isStatic`. Author leans: profile stereotypes are C# records whose tagged values are
primary-constructor parameters, so the defaults are in metadata (1A). Ramani ships its reader as a
source package, and the model file compiles into each layer that generates from it (2B + 2E).
The pilot generates only the Role structure, the two value objects and the EF mapping (3C).
`Invariants` stay hand-written (4B). Decision 5 is a line-by-line table of what changes and what
stands in 461's final resolution. Decision 6 is the pilot proof: an unchanged public surface,
`has-pending-model-changes`, TWA0039 to TWA0043 clean, existing tests unchanged, and a checked-in
golden. `rfc/role-class-model-sketch.md` and `rfc/role-generated-output-sketch.md` hold the
proposal code. Ballots, the tally, Steven's resolution and the fold-in are later steps and are not
done here.

No product change: research task; the deliverable is the RFC and sketches under this task's `rfc/` folder.

Gates:

- `./bin/dev build`: PASS, 0 errors, 0 warnings (no product file changed).
- Tests: none run; no test file was added or edited and no production code changed.

### How to validate

Smoke: read `rfc/rfc.md`, then `rfc/role-class-model-sketch.md` and `rfc/role-generated-output-sketch.md`.

Expect:

- Decisions 1 to 6 each have an options table and an author lean. Decision 1 does not reopen
  XMI or the spec-conformance choice.
- Decision 3 has one row per Role-slice file with a disposition.
- Decision 5 quotes the 461 final-resolution lines and marks each changes or stands.
- Every code block in the sketches is marked PROPOSAL CODE, and the generated EF mapping matches
  `role-entity-type-configuration-infrastructure.cs` statement for statement.
- `git diff $(git merge-base HEAD origin/master) --stat` shows only files under this task's kanban folder.

## References

- architecture: 461 (rfc/rfc.md, Final resolution), 473, 474, 475, 476, backlog 118
- ramani: 001, 003, 004, 021, 023
- jenzi: 012
- `skills/tw-aggregate-pattern/SKILL.md`

## Session

- Created: 688f3c55-a290-4dc9-a5b1-87e5393345b6 (2026-12-07), filed from a timewarp-jenzi session
- Implement (RFC authored): ganda task work walk, 2026-12-08
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 9368d998-481f-4953-a028-f3a0f1aea636, max-turns 500, Done — 2026-12-08T14:51:25Z

## Notes

Survey done read-only on 2026-12-07: architecture master `d27b77e12`, ramani master `6b9b217`.
