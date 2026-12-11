# Follow-ups after the model-sourced Role pilot

## Executive Summary

The Role pilot (task 586) did what task 580 asked: Role's structure and EF mapping come from
`roles-model.cs`, behavior stays in `role-domain.cs`, and the public surface and the EF model
did not change. Of the five follow-ups that pilot deferred, one is worth filing and four should
stay as they are.

File two tasks, in order. Ramani gains an untyped operation, so a model with records off can name
an operation without an `IModelRecord`. Architecture then emits Role's four existing operations as
`public partial` declarations. The class diagram's operations compartment fills in, and a missing
body fails the build. That is Q2 (b), which Steven already accepted as the follow-up once G4 lands.

Leave the store base classes, the generated invariants, FeedbackItem, and identity persistence.
The three aggregate stores do not share a shape a base class could own. Class invariants still
have a name and a predicate and no message, and Column tags already do the structural work they
are allowed to do. FeedbackItem's mapping and its status rules are outside what the generator and
Ramani's state machines express. Principal and Credential are not aggregate roots, and the
identity library stays EF-free.

## Scope

The five items in task 580's fold-in entry 7, evaluated against the code task 586 merged and
against Ramani `1.0.0-beta.29` (the pin in `Directory.Packages.props`, and the version in the
local timewarp-ramani tree). This note does not implement any of them.

| Item | Note | Recommendation |
|---|---|---|
| Operations as generated partial signatures (Q2 (b), needs Ramani G4) | [operations.md](operations.md) | File two tasks |
| 3B foundation store base classes | [store-bases.md](store-bases.md) | Leave |
| 4C generated structural invariants, and invariant messages | [structural-invariants.md](structural-invariants.md) | Leave |
| FeedbackItem, and Ramani state machines | [feedback-item.md](feedback-item.md) | Leave |
| Identity package persistence from the model | [identity-persistence.md](identity-persistence.md) | Leave |

## Methodology

Read task 580 `rfc/rfc.md` (Decisions 3 and 4, Q2, Steven's resolution, the fold-in). Read the
Role model, the hand-written Role partial, both Role stores, the domain-profile stereotypes, and
the domain and EF emitters, including the TWE021 that refuses operations. Compared the Profile
and Feedback stores and ports. Read FeedbackItem, FeedbackActivity, and AgentHumanLink, and their
EF configurations. Read Principal, Credential, and the host mappings. In Ramani, read
`ClassBuilder.Operation<T>`, `ClassInvariant`, the operation emitter, the class-diagram writer,
and `StateMachineBuilder`.

## Findings

The findings live in the five notes. The short form:

- `Operation<T>` requires `IModelRecord<T>`. Records are off on a domain-profile model, so the
  call does not compile. Ramani's own reader readme says to keep operations out until an untyped
  form exists. The architecture reader reports TWE021 on any operation. Pele already draws an
  operations compartment when the model has operations, which is why Q2 (a) left that compartment
  empty.
- `InMemoryRoleStore` copies through Role's public API. `InMemoryProfileStore` stores the
  caller's instance. `EfFeedbackStore.UpdateAsync` returns `bool`, attaches a detached graph, and
  inserts only new activity rows. Feedback has no in-memory store. A base class would be hooks
  around three different contracts.
- `ClassInvariant` is a name and a predicate string. `«Column»` `{NonBlank}` and `{MaxLength}`
  already run in a value object's constructor, and `{MaxLength}` already becomes `HasMaxLength`.
  The entity constructor does not check them, and `Invariants` is still the rule set. Role's
  `Name` and `Description` carry no `«Column»`.
- An owned part is keyed by the owner id plus every value attribute. FeedbackActivity is keyed
  by `(FeedbackItemId, Sequence)`. The emitter stores enums as EF's default and emits no index
  and no `HasDefaultValue`. Feedback stores kind, status, and severity as strings and has three
  indexes. `ChangeStatus` accepts every defined status except `New` and the current one, and it
  appends an activity row. Ramani's machine owns a context and runs entry, exit, and do
  behaviors. FeedbackItem has none of those.
- The identity library is EF-free. Principal and Credential document that `IAggregateRoot` was
  left for a later task. The generator emits `IAggregateRoot` and `base(id)`. Identity
  rehydrates with `base(id, version)` and store-owned `EntityVersion.Next`.

## Recommendations

Steven approves this list before either task is filed. The briefs below are the whole list.

### 1. timewarp-ramani — Untyped operations (G4)

**Title:** Untyped operations on a class model whose records are off.

**Depends on:** none. Task 044 shipped the reader and the record-emission opt-out and left G4 out
on purpose.

**Scope:**

- `ClassBuilder.Operation(string name, Action<…> configure)` that does not need `IModelRecord`.
  The configure lambda allows `Parameter(name, typeName, multiplicity)` and `Returns(typeName,
  multiplicity)`. It has no `Pre`, `Post`, or `Guarded`. Those need the generated record.
- Legal only when the chain is `.Records(RecordEmission.Off)`. A records-on model keeps
  `Operation<T>`. An untyped operation on a records-on model is a CM diagnostic, so the record
  emitter never has to guess whether `typeName` or multiplicity wins.
- The source-package reader (task 044) reads the new calls. `Parameter.TypeName` is stored as
  written. Pele already prints `name : type [multiplicity]` from that, so the diagram needs no
  new slot.
- A test: a records-off model declares an operation, `Definition()` returns it, and a `Pre` on
  that builder does not exist.

**Out of scope:** emitting C# for the operation. Architecture owns that. Typed conditions on a
domain entity stay out, as the RFC said, until some aggregate has a condition worth generating.

### 2. timewarp-architecture — Role operation signatures from the model

**Title:** Generate Role's four operation signatures as partial declarations.

**Depends on:** the Ramani task above, released, and the `TimeWarp.Ramani.Classes` and
`TimeWarp.Ramani.Classes.Generators.Sources` pins moved to that release in the same change.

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

## References

- Task 580, `rfc/rfc.md`: Decision 3C, Decision 4B, Q2, Steven's resolution (2026-12-09), fold-in
  entry 7.
- Task 586 results: Role switched; the model is the source of structure, not of the rule set.
- `skills/tw-aggregate-pattern/SKILL.md`, section "Model-sourced aggregate".
- Ramani `class-builder.cs` (`Operation<T>`), `uml/class-invariant.cs`,
  `timewarp-ramani-classes-generators-sources/readme.md` (records off, operations),
  `timewarp-ramani-classes-pele/class-diagram-writer.cs` (operations compartment),
  `state-machine-builder.cs`.
