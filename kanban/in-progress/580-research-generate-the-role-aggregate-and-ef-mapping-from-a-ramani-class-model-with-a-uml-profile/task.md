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

Acceptance for the ballot round (2026-12-09, per the resume note):

- Ballots from at least two reviewers on different models, at least one adversarial. Each ballot
  is in `rfc/<reviewer>-ballot.md` and summarized under **Reviewer opinions**.
- The ballots' falsifiable claims are re-checked against the code before they are tallied.
- **Tally** has a row for every decision, and each dissent is stated as a question for Steven.
- A fold-in proposal lists follow-up tasks per repo, with title, scope, depends-on and the
  decision each implements. It is not filed.
- The walk stops for Steven's ruling and does not mark the task done.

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

## Resume note (2026-12-09, after the ruling)

Steven resolved Q1 to Q4 (`rfc/rfc.md` **Steven's resolution**) and approved the fold-in list,
and the seven follow-up tasks are filed (see Checklist). Nothing is left to research or decide.
This round only confirms the card is complete: every checklist item is checked, Results names
the filed task ids, and the task finishes. Do not reopen the RFC or file more tasks.

why: Steven 2026-12-09, "create them and relaunch 580"

## Checklist

- [x] RFC authored: `rfc/rfc.md` with Decisions 1 to 6, options, and real code quoted from Ramani and Role
- [x] Sketch the Role class model in the Ramani DSL with the proposed profile applied (proposal code, marked)
- [x] Sketch the generated Role output next to the 473 hand-written files (proposal code, marked)
- [x] Ballots collected (tw-rfc-ballot; at least one adversarial reviewer): `rfc/sonnet-ballot.md` (Claude Sonnet 5.5, standard) and `rfc/grok-ballot.md` (Grok, adversarial), 2026-12-09
- [x] Tally written with dissent as questions Q1 to Q4 for Steven (`rfc/rfc.md` **Tally**), 2026-12-09
- [x] Fold-in proposal written (`rfc/rfc.md` **Fold-in proposal**, 7 entries across ramani and architecture), not filed, 2026-12-09
- [x] Tally and Steven resolves dissent: Q1 (i), Q2 (a), Q3 and Q4 confirmed (`rfc/rfc.md` **Steven's resolution**), 2026-12-09
- [x] Fold-in: Steven approved the list 2026-12-09; filed timewarp-ramani 042 (profiles), 043 (navigability, isDerived, configure lambdas), 044 (reader source package, record opt-out); timewarp-architecture 584 (grammar include-list), 585 (domain profile and generators), 586 (Role pilot), 587 (post-pilot evaluations)

## Results

Ballot round for the task 580 RFC (research, no product code). Two reviewers on two vendors cast
ballots. Claude Sonnet 5.5 (`rfc/sonnet-ballot.md`) agreed with every author lean and added two
pilot checks. Grok (`rfc/grok-ballot.md`, adversarial) agreed on 1A, 2B, (a), 3C and 4B. It also
showed that 2E as written fails: the filename grammar maps one suffix to one project, a `file`
holder is invisible to the `Definition()` test, and a normal Ramani reference would ship in the
server. Grok disputed generating operation signatures and the 461 goldens row, and it closed both
claims the RFC had flagged as unverified. The implementer re-checked the ballots' falsifiable
claims against the code. All held except Grok's claim that web-infrastructure cannot see the
attributes project: it sees it transitively through web-application and web-domain.
`rfc/rfc.md` now holds the reviewer summary, a vote table, the agreed refinements, and four
questions for Steven:

- Q1: how one model file reaches two projects (grammar include-list, or 2D carrier attributes).
- Q2: whether operations go in the pilot model.
- Q3: confirm the 461 goldens-row change.
- Q4: confirm the first-cut rules.

It also holds a fold-in proposal of seven follow-up tasks: three in timewarp-ramani and four in
timewarp-architecture. Steven ruled on 2026-12-09 (`rfc/rfc.md` **Steven's resolution**): Q1 (i)
the grammar include-list, Q2 (a) operations stay hand-written and out of the pilot model, Q3 and
Q4 confirmed. He approved the fold-in list, and it is filed as timewarp-ramani 042 (UML 2.5.1
profiles), 043 (navigability, isDerived, configure lambdas) and 044 (reader source package,
record opt-out), and timewarp-architecture 584 (feature filename grammar include-list), 585
(domain profile and generators on a throwaway model), 586 (Role pilot) and 587 (post-pilot
evaluations). Every checklist item is checked and the research is complete.

No product change: research task; this round adds ballots, the tally and the fold-in proposal under this task's `rfc/` folder.

Gates:

- `./bin/dev build`: PASS, 0 errors, 0 warnings (completion pass 2026-12-09; no product file changed).
- Tests: none run; no test file was added or edited and no production code changed.

### How to validate

Smoke: read `rfc/rfc.md` from **Reviewer opinions** to the end, then `rfc/sonnet-ballot.md` and `rfc/grok-ballot.md`.

Expect:

- Two ballots on different models, and the Grok ballot is marked adversarial.
- Every decision has a tally row, and each dissent is a numbered question (Q1 to Q4) with options and a revised author lean.
- The re-verification table lists each checked claim with holds or does not hold.
- The fold-in proposal lists, for each entry, the repo, title, scope, depends-on and the decision it implements, and says it is not filed.
- `git diff $(git merge-base HEAD origin/master) --stat` shows only files under this task's kanban folder.
- `rfc/rfc.md` **Steven's resolution** answers Q1 to Q4, and the **Fold-in proposal** heading says approved and filed, naming ramani 042 to 044 and architecture 584 to 587.
- Every checklist item in this card is checked.

## References

- architecture: 461 (rfc/rfc.md, Final resolution), 473, 474, 475, 476, backlog 118
- ramani: 001, 003, 004, 021, 023
- jenzi: 012
- `skills/tw-aggregate-pattern/SKILL.md`

## Session

- Created: 688f3c55-a290-4dc9-a5b1-87e5393345b6 (2026-12-07), filed from a timewarp-jenzi session
- Implement (RFC authored): ganda task work walk, 2026-12-08
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 9368d998-481f-4953-a028-f3a0f1aea636, max-turns 500, Done — 2026-12-08T14:51:25Z
- Ballot round (implement oracle, claude-opus-5-5), 2026-12-09: ballots from Claude Sonnet 5.5 (subagent) and Grok (bridge run run-mxf2m2jl-xtjznr, session 3ecfba2d-dd90-41f3-8d79-33ca9b79bdc9); tally and fold-in proposal written; parked Blocked for Steven's ruling on Q1 to Q4 and approval of the fold-in list
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 0455bf40-3efa-4510-ac70-8647a1c42bc0, max-turns 500, Blocked — 2026-12-08T19:30:30Z
- Completion pass (implement oracle, claude-opus-5-5), 2026-12-09: confirmed the ruling and the filed follow-ups (ramani 042 to 044, architecture 584 to 587 on origin/master); Results and the RFC fold-in heading updated
- Installed ganda changed during this walk: was 12288 bytes 27e28fe65f6bfec274a9943c19848e3f96097203bae5ac82017c27b96b79e600; now 12288 bytes 776b12501ae23c56759e9a11efcc4e7f3c3301c200c784a5b062767f08f4cdf4
- Implement oracle: implemented by implementer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 50cd1d41-b525-4e91-b4aa-b177bd6dccd9, max-turns 500, Done — 2026-12-08T19:47:47Z

## Notes

Survey done read-only on 2026-12-07: architecture master `d27b77e12`, ramani master `6b9b217`.

## Blocked

Resolved 2026-12-09: Steven answered Q1 to Q4 and approved the fold-in list; the follow-ups are filed.

2026-12-08: Steven answers Q1 to Q4 under Tally in rfc/rfc.md (task 580), resolves the dissent, and approves the Fold-in proposal list before any follow-up task is filed. The task must not be marked done until then.

## Parked

2026-12-08 at implement: Steven answers Q1 to Q4 under Tally in rfc/rfc.md (task 580), resolves the dissent, and approves the Fold-in proposal list before any follow-up task is filed. The task must not be marked done until then.

No failing command output.
