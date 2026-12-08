# RFC: Generate the Role aggregate and EF mapping from a Ramani class model with a UML profile

**Status:** RESOLVED by Steven 2026-12-09 (authored 2026-12-08, ballots and tally 2026-12-09). Follow-up tasks filed: ramani 042, 043, 044; architecture 584, 585, 586, 587.
Steven answers questions Q1 to Q4 under **Tally**, then approves the **Fold-in proposal** list.
Nothing here is a rule until Steven resolves it and it is folded into follow-up tasks. Reviewers: do not treat the author lean as decided.
Decision 1's direction (conform to the UML 2.5.1 profile mechanism, no XMI) is already decided by
Steven (2026-12-07); the ballot on Decision 1 is about the DSL shape and the first-cut rule set.

Host task: `kanban/*/580-research-generate-the-role-aggregate-and-ef-mapping-from-a-ramani-class-model-with-a-uml-profile`.
Companion files (proposal code, marked):

- `role-class-model-sketch.md`: the TimeWarp domain profile and the Role model in the Ramani DSL.
- `role-generated-output-sketch.md`: what the generators would emit, matched line for line to the
  473 hand-written files.

Related work, not duplicated here: Jenzi 012 (DSL + fluent builder + source generation as a
cross-repo software-factory pattern) compares the Ramani generators in general. This RFC is the
Role-specific instance and should be cited from 012, not merged into it.

Surveyed read-only: architecture branch `task/580-…` (base `fdb31e8db`), ramani master `6b9b217`.

## Why this exists

Role was hand-written in 473 in the Profile exemplar's shape (`tw-aggregate-pattern`). Its structure
is written four times: the aggregate's fields and backing lists (`role-domain.cs`), the value
objects (`permission-grant-domain.cs`, `agent-scope-grant-domain.cs`), and the EF mapping that names
those same fields, tables, keys and lengths as strings (`role-entity-type-configuration-infrastructure.cs`):

```csharp
// role-domain.cs (473)
private readonly List<PermissionGrant> PermissionList = [];
private readonly List<AgentScopeGrant> AgentScopeList = [];

// role-entity-type-configuration-infrastructure.cs (473)
builder.Navigation(role => role.Permissions)
  .HasField("PermissionList")
  .UsePropertyAccessMode(PropertyAccessMode.Field);
```

Nothing but a test (`role-model-mapping-tests.cs`) ties `"PermissionList"` to the field. Steven
(2026-12-07): define the domain as a UML class model in TimeWarp.Ramani, so there is one correct
model and a diagram, and let generators downstream of that model emit what is mechanical.
Hand-write only what cannot be generated.

## Evidence matrix

| Claim | Where | Verified 2026-12-08 |
|---|---|---|
| The chain is the only front end of a Ramani class model; a second interpreter "would have to stay in step". | ramani `source/timewarp-ramani-classes/class-model.cs` Design | yes |
| The Ramani generator emits `partial record`s implementing `IModelRecord<T>`, plus `Violations()` and operation wrappers over `private partial XCore`. | `emitters/class-model-emitter.cs`, `emitters/operation-emitter.cs` | yes |
| Composition, aggregation and association emit identically (a role becomes a property on each end). | `class-model-emitter.cs` `AddNavigation` for both ends | yes |
| Both association ends require a role name that is a C# identifier. There is no navigability. | `class-model-builder.cs` `AddAssociation`, `uml/association-end.cs` | yes |
| `ModelAttribute` is name, type name, multiplicity. No stereotype, derived, read-only, key, table or length. | `uml/model-attribute.cs` | yes |
| Invariants are C# expression strings with a name and no message or error code. | `uml/class-invariant.cs`, `class-builder.cs` `Invariant` | yes |
| `Operation<T>` requires `T : class, IModelRecord<T>`, and `IModelRecord` says "Hand-written types do not implement it." | `class-builder.cs`, `i-model-record.cs` | yes |
| An operation parameter type must be a built-in (`ModelTypes.BuiltIn`) or a model classifier (CM009). Attribute types may be any C# type. | `model-types.cs` Design | yes |
| The generator's locator, interpreter and equatable model are `internal` to `TimeWarp.Ramani.Classes.Generators`. | `locators/class-model-chain-locator.cs`, `models/class-model-model.cs` | yes |
| `TimeWarp.Ramani.Classes` packs the generator into `analyzers/dotnet/cs`, so referencing the runtime runs the record generator on every chain. | `timewarp-ramani-classes.csproj` | yes |
| Ramani already source-links shared files into its generator (`csharp-names.cs`, `model-types.cs`). | `timewarp-ramani-classes-generators.csproj` | yes |
| Ramani CM ids in use: CM001 to CM012. | `diagnostics/class-model-diagnostics.cs` | yes |
| The Role aggregate compiles into web-domain, the store port and in-memory store into web-application, the EF mapping and EF store into web-infrastructure (filename layer suffix). | `msbuild/feature-filename-grammar.g.props` | yes |
| web-domain references foundation-domain, FluentValidation, the attributes project, web-ids and timewarp-identity. It does not reference EF Core. | `web-domain.csproj` | yes |
| `RoleId` lives in web-ids, shared by web-domain and web-contracts (task 571). | `role-id-ids.cs` Design | yes |
| The only domain generator is typed ids. Nothing generates EF configuration. | `source/analyzers/timewarp-architecture-analyzers/generators/` | yes |
| The architecture repo consumes Ramani today only through `TimeWarp.Ramani.UseCases` (tests/tools). | `Directory.Packages.props` | yes |
| TWA0039 to TWA0043 (contract agreement) run in web-application and read aggregate members from metadata. | `AnalyzerReleases.Unshipped.md`, `contract-agreement-analyzer.cs` | yes |

## Ramani gaps the pilot hits (objective, no vote)

These are not profile questions. They are UML 2.5.1 features Ramani does not model yet, and Role
needs them to be modeled faithfully. Each becomes a Ramani follow-up if the RFC passes.

- **G1. Navigability.** A composition part points back at its whole only because the DSL demands a
  role on both ends. `PermissionGrant` has no `Role` property in 473 and must not get one. UML
  2.5.1 §11.5.3.1: an end owned by the association, not the class, is not navigable. Ramani
  needs a non-navigable end. This is the 001 open question about required back-reference "shells";
  a non-navigable end answers it for aggregates.
- **G2. `isDerived` on a Property.** `IsProductRole` is computed (`RoleCatalog.IsProductRole(Id)`)
  and `Ignore`d by EF. UML writes it `/IsProductRole`.
- **G3. Stereotype application on attributes and association ends.** Today `Attribute(...)` and
  `Composition(...)` take no configure lambda, so there is nowhere to apply a stereotype to a
  Property. Part of Decision 1's DSL.
- **G4. Operations on a class whose code Ramani does not emit.** `Operation<T>` needs the generated
  record. When another generator owns the class (Decision 2), the model needs an untyped
  `Operation(name, configure)` for signature-only operations, or that generator must implement
  `IModelRecord<T>` on the entity (Decision 2, "Operations and `IModelRecord`").
- **G5. `isStatic` on an Operation.** `Role.Create(...)` is a static factory. Not needed for the
  pilot (factories stay outside the model); listed so the gap is on record.

## Decisions

### Decision 1 (profile mechanism): DSL shape and first-cut rule set

Decided (Steven, 2026-12-07): Ramani implements UML 2.5.1 profiles (clause 12.3): Profile,
Stereotype with generalization and abstract stereotypes, Extension to a metaclass with
`isRequired`, typed stereotype properties with defaults, ProfileApplication, and constraints on
stereotypes. Extension targets are only Class, Property (attribute and association end),
Association, Operation, Enumeration, Generalization. Constraints are C# predicates. Stereotypes
are C# types. No XMI. The TimeWarp domain profile is an ordinary profile that lives with its
consumer.

Open: how a profile is declared and applied in the chain, how the generator reads values, and
which spec rules ship in the first cut.

| Option | Shape | Trade-offs |
|---|---|---|
| **1A. Stereotype = record, tags = primary-constructor parameters, applied with `.Apply(new X(...))`** | `[Extends(Metaclass.Class)] public sealed record AggregateRoot(string? Table = null, string? Schema = null) : Entity(Table, Schema);` Profile = `[Profile("TimeWarpDomain")] abstract class DomainProfile : Profile`. Applied: `ClassModel.Named("roles").ApplyProfile<DomainProfile>()`, then `.Apply(new AggregateRoot(Table: "roles"))` on a class builder, and `.Attribute("Name", "string", a => a.Apply(new Column(NonBlank: true)))` on a property. | The C# compiler checks names, types and required values at the call site. Stereotype generalization is record inheritance, an abstract stereotype is an abstract record. **Defaults are optional-parameter defaults, which are in metadata**, so the generator reads them from `IParameterSymbol.ExplicitDefaultValue` without executing code. Arguments must be constants (new CM id when not). Enum-typed tags work (constant). Array-typed tags do not (no constant default but `null`). |
| **1B. Stereotype = class with `init` properties, applied with an object initializer** | `.Apply(new AggregateRoot { Table = "roles" })` | Reads well, but a property initializer default (`public string Schema { get; init; } = "dbo";`) is IL in the constructor. A generator in another compilation cannot see it, the same wall 461 hit with validator bodies. Defaults would need a second declaration (an attribute), which is two things that must agree. |
| **1C. Generic application with a per-stereotype builder** | `.Apply<AggregateRoot>(s => s.Table("roles"))` | Needs a builder type per stereotype, so Ramani or the consumer must generate builders from the stereotype types: more machinery for the same check 1A gets from the compiler. |
| **1D. C# attributes on a partial type** | `[AggregateRoot(Table = "roles")] partial class Role` | A second front end. Ramani's `class-model.cs` Design rejects that explicitly, and it puts the model back on the code it is meant to generate. Listed to be rejected. |

**Constraints.** A stereotype constraint is a static predicate on the stereotype type over the
extended element, marked `[StereotypeConstraint("Name")]`:

```csharp
// PROPOSAL CODE
[StereotypeConstraint("ExactlyOneId")]
public static bool ExactlyOneId(ModelClass extended) =>
  extended.Attributes.Count(attribute => attribute.Has<Id>()) == 1;
```

Unlike a Ramani class invariant (a string, because it reads the record the model generates), a
profile constraint reads the UML model types (`ModelClass`), which exist before the model, so it
can be a compiled method. `Build()` runs it and throws on failure, as it does for every other
definition error. The generator cannot execute it (IL in a referenced assembly). So the
constraint is checked where Ramani already checks semantic rules at run time: the model's own
test that calls `Definition()`. The generator reports only the syntactic rules below.

**Diagnostics** (ids are proposals; Ramani assigns): CM013 stereotype applied to a metaclass it
does not extend; CM014 an `isRequired` extension has no application on an element of that
metaclass; CM015 a tag argument is missing, not a constant, or of the wrong type; CM016 a
stereotype applied in a model with no ProfileApplication of its profile; CM017 a failed profile
constraint (run time `Build()` only; recorded on the definition like CM004 warnings are today).

**Notation.** Pele renders `«Stereotype»` above the class name, a `{name = value}` list for
non-default tags, and the stereotype before a property name. Whether Pele's `RenderClass`
(ramani 023) has a slot for that is unverified; if not, it is a Pele follow-up.

**First-cut spec rules** (the ballot's real question):

| Rule (UML 2.5.1) | Author lean | Why |
|---|---|---|
| Extension `isRequired` (§12.3.3.5) | in | CM014; it is how a profile says "every class in this model is an «Entity» or a «ValueObject»". |
| Abstract stereotype, stereotype generalization | in | Free with records. |
| ProfileApplication `isStrict` and metaclass/metamodel references (§12.3.3.3, §12.3.3.6) | **out of the first cut** | They filter which metaclasses a tool shows. They change no generated output and no diagnostic Role needs. |
| Multiple stereotypes on one element | in | `«Column»` and `«Id»` on one property is plausible later; forbidding it would be a non-spec restriction. |
| Stereotype applied to a stereotype's own properties, profile nesting/import | out | No use in sight. |
| Required tag (property with lower bound 1) | in | A primary-constructor parameter with no default is required; the C# compiler already enforces it. |

**Author lean:** 1A with the first-cut table above.

### Decision 2 (model reader): how a downstream generator reads the model

Constraints from the evidence: the Role aggregate (web-domain), the store port (web-application)
and the EF mapping (web-infrastructure) are three compilations. A generator sees chain syntax only
in the compilation that contains the chain; from the others it sees metadata, and by default only
public and protected symbols (`MetadataImportOptions.Public`), so a private field like
`PermissionList` is invisible to a generator in web-infrastructure. web-domain cannot host the EF
mapping (no EF Core reference, by design).

Sub-question 2.1, sharing the interpreter:

| Option | Shape | Trade-offs |
|---|---|---|
| **2A. Ramani ships its reader as a binary library** | `TimeWarp.Ramani.Classes.Model.dll` (locator, interpreter, equatable model, stereotype applications) public; the architecture generator references it and ships it in its own `analyzers/dotnet/cs`. | One interpreter. Analyzer-to-analyzer assembly dependencies: two packages each carry a copy, and whether the compiler's analyzer loader isolates them per directory has to be proven on the .NET 11 SDK. Ramani's generators already target net11.0 and do not load in Visual Studio (task 028), which removes the IDE half of that risk. Public API surface on internals that change every Ramani task. |
| **2B. Ramani ships its reader as a source package** | `TimeWarp.Ramani.Classes.Generators.Sources` (contentFiles, `internal`), compiled into each consumer generator. Ramani's own generator consumes it the same way. | One interpreter, no load-context question, each generator pins a version at build. Ramani already does this for `csharp-names.cs` and `model-types.cs`. The consumer's analyzer project must allow the linked files' warnings to pass its own rules. |
| **2C. Each generator re-parses the chain** | The architecture generator has its own interpreter. | Two interpreters that must stay in step; Ramani's Design rejects exactly this. Listed to be rejected. |

Sub-question 2.2, crossing compilations:

| Option | Shape | Trade-offs |
|---|---|---|
| **2D. Metadata carrier** | The domain generator (web-domain) stamps type-level attributes on the generated public surface (`[DomainTable("roles", Schema = "identity")]`, `[DomainOwnedMany(nameof(Permissions), Field = "PermissionList", Table = "role_permissions")]`). The EF generator in web-infrastructure reads them from metadata. | Works through ordinary project references. But it is a second representation of the profile, and nothing stops a person hand-writing the attributes on an aggregate that has no model, which is the variation this task wants to remove. |
| **2E. The model file compiles into each generating layer** | A new filename layer `-model.cs` (feature-filename grammar) compiles `roles-model.cs` into web-domain and web-infrastructure. The chain sits in a `file static class`, so the two copies never clash. Each layer's generator reads the chain itself through 2A/2B. | One representation. Both projects reference `TimeWarp.Ramani.Classes` at run time (the chain is code). The grammar generator and `dev regenerate-generated` gain a layer. |
| **2F. Emitted intermediate (JSON or AdditionalFiles)** | Ramani writes JSON at build; later compilations read it as AdditionalFiles. | Generators cannot see each other's output in one compilation, so this needs a build step between projects. 461's resolution already rejected additional-files machinery for the domain. |

Sub-question 2.3, Ramani's record emitter for a model another generator owns: today any chain in
a project that references `TimeWarp.Ramani.Classes` emits records. Options: (a) a chain call,
`.Records(RecordEmission.Off)`, visible in the model and read syntactically; (b) Ramani skips any
model with a ProfileApplication whose profile is marked as owning generation; (c) an MSBuild
property per project. Lean (a): it is visible where the model is, it is per model, and it needs
no knowledge of other generators inside Ramani.

**Operations and `IModelRecord`.** With records off, `Operation<Role>` does not compile (G4).
Either Ramani adds an untyped `Operation(name, configure)` that allows `Parameter` and `Returns`
but not `Pre`/`Post`, or the architecture generator implements `IModelRecord<Role>` on the entity
(which would also let Ramani object models build Role fixtures). Lean: untyped operations for the
pilot. Typed conditions on domain entities are a later question once there is a case for them.

**Incrementality.** The shared model stays equatable records over `EquatableArray`; stereotype
applications add `(TypeName, EquatableArray<(Name, Constant)>)` per element. Tag values are
constants (Decision 1A), so equality is cheap and a stereotype edit re-runs only the models that
use it. The typed view on the generator side is a small hand-written mapper in the consumer
generator from `AppliedStereotype` to its own internal record; the stereotype type itself is not
loaded into the generator.

**Author lean:** 2B + 2E, with (a) for record emission and untyped operations. 2D is the fallback
if a layer suffix compiled into two projects is refused.

### Decision 3 (what is generated): disposition of every Role file

Candidate sets:

| Option | Generated | Trade-offs |
|---|---|---|
| **3A. Everything the brief lists** | Aggregate structure, value objects, EF mapping, `IRoleStore`, in-memory store, EF store. | The stores' variable parts are Role-specific: the in-memory `Copy` rebuilds through the public API on purpose (473: "a snapshot can never hold state the aggregate would refuse"), the EF `UpdateAsync` replays named mutations, the in-memory store seeds product roles. A generator would need hooks for all three, so most of the store would still be hand-written behind partial methods. |
| **3B. Structure + mapping generated; stores via foundation base classes** | As 3C, plus `InMemoryAggregateStore<TRoot, TId>` and `EfAggregateStore<TRoot, TId>` in foundation with `Copy`/`ApplyUpdate`/seed hooks. | The common half of the stores needs no model at all; a base class serves Profile and FeedbackItem too. It is a library change, not generation, so it is out of this RFC's question and should be its own task if wanted. |
| **3C. Structure + mapping generated; everything else stays** | Role partial (header, base, backing lists, private constructor, properties, owned navigation, operation signatures), both value objects, `RoleEntityTypeConfiguration`. | Smallest pilot that still removes the string coupling between the domain and the mapping. |

**Author lean:** 3C for the pilot; file 3B separately only if the pilot passes.

Disposition per file under 3C (lines from this branch):

| File | Lines | Layer | Disposition | Why |
|---|---|---|---|---|
| `role-domain.cs` | 155 | domain | **Split.** Generated partial: class header, `Entity<RoleId>, IAggregateRoot`, `PermissionList`/`AgentScopeList`, private constructor, `Name`/`Description` with private set, `Permissions`, partial declarations of `AgentScopes`, `IsProductRole` and the four operations. Hand-written partial: both `Create` factories, the four operation bodies, `AgentScopes` ordering, `IsProductRole`, `EnsureDetails`, `Invariants`. | Bodies are behavior (Steven, 2026-12-07). The ordering rule (478) and the derived flag are behavior. Partial members make a missing body a compile error, so the model and the code cannot disagree on a signature. |
| `permission-grant-domain.cs` | 29 | domain | **Generated.** | Fully determined by «ValueObject», one `string` attribute, «Column» {maxLength = 128, nonBlank}. |
| `agent-scope-grant-domain.cs` | 27 | domain | **Generated.** | Same, 64. |
| `role-entity-type-configuration-infrastructure.cs` | 88 | infrastructure | **Generated.** Same class name and public constants (`role-model-mapping-tests.cs` reads them). | Every statement maps to a model fact (sketch section 3). Its Design region is migration history and moves to the model file. |
| `role-id-ids.cs` | 22 | ids | **Hand-written, unchanged.** The model names `RoleId` as an external type; the generator reads `[TypedId]` from metadata to emit the converter. | It lives in web-ids for the contracts (571). Generating it into web-domain would split the one id. The `[TypedId]` generator already emits its surface. |
| `i-role-store-application.cs` | 34 | application | Hand-written (3C) | Port shape is an application decision (`FindManyAsync` exists because handlers need it). |
| `in-memory-role-store-application.cs` | 119 | application | Hand-written (3C); 3B candidate | Seed and `Copy` are Role-specific. |
| `ef-role-store-infrastructure.cs` | 139 | infrastructure | Hand-written (3C); 3B candidate | `UpdateAsync` replays Role's named mutations. |
| `ef-role-permission-store-infrastructure.cs`, `ef-role-agent-scope-store-infrastructure.cs` | 39, 64 | infrastructure | Hand-written | Authorization read ports: projections on the request path, not aggregate persistence. |
| `in-memory-role-permission-store-application.cs`, `in-memory-role-agent-scope-store-application.cs` | 32, 47 | application | Hand-written | Same ports, skip-mode. |
| `in-memory-role-stores-module-infrastructure.cs` | 26 | infrastructure | Hand-written | DI wiring. |
| `role-catalog-domain.cs` | 85 | domain | Hand-written | Domain data with its own agreement test. |
| `product-role-seed-application.cs` | 26 | application | Hand-written | Seed data. (Ramani object models could later be seed fixtures; not this RFC.) |
| `role-contract-map-application.cs` | 37 | application | Hand-written | 476: projection glue stays hand-written. |
| `role-details-contracts.cs`, `role-ids-contracts.cs`, `*/…-contracts.cs` | — | contracts | Untouched | Contracts are UI-first (461). |
| `*/…-handler-application.cs` (7) | — | application | Untouched | 476. |
| `RolesDbSet` line in `postgres-db-context-infrastructure.cs` | 1 | infrastructure | Hand-written | One line in a shared file; a generator writing a partial of the host context is not worth it for one line. |
| Tests (`role-tests.cs`, `in-memory-role-store-tests.cs`, `ef-role-store-tests.cs`, `role-model-mapping-tests.cs`, handler tests, integration tests) | — | tests | Untouched | They are the pilot's proof (Decision 6). |
| (new) `roles-model.cs` | ~60 | model (2E) | Hand-written | The source of truth. |

Nothing in Role takes the principal or the clock, so that rule from the brief does not bite on the
pilot; it will on FeedbackItem.

### Decision 4 (invariants): generated from the model, or hand-written

Role's `Invariants` today:

```csharp
RuleFor(role => role.Name).NotEmpty();
RuleFor(role => role.Description).NotEmpty();
RuleForEach(role => role.Permissions)
  .Must(permission => RoleCatalog.IsPermissionId(permission.PermissionId))
  .WithMessage("Each permission must be in the permission catalog.");
RuleForEach(role => role.AgentScopes)
  .Must(scope => RoleCatalog.IsAgentScope(scope.Scope))
  .WithMessage("Each agent scope must be in the agent-scope catalog.");
```

| Option | Shape | Trade-offs |
|---|---|---|
| **4A. Generate from Ramani invariant predicates** | `.Invariant("PermissionsInCatalog", "Permissions.All(p => RoleCatalog.IsPermissionId(p.PermissionId))")` becomes `RuleFor(role => role).Must(role => <predicate>).WithName("PermissionsInCatalog")`. | One source. But predicates are strings with no message or error code today, so the messages above would be lost or need a Ramani change (a message is not part of a UML Constraint; it would be a stereotype tag on Constraint, which is not an extension target in Decision 1). Pasted strings get no IDE help. |
| **4B. Hand-written `Invariants` (461 Decision 4B stands)** | The hand-written partial keeps the nested private validator; TWA0011/TWA0012 still apply to the merged type. | Matches `tw-aggregate-pattern` ("Invariants is the aggregate's full rule set"). No change for the pilot. The model's own invariants, if any, stay diagram-only. |
| **4C. Hybrid** | The generated partial holds a generated nested `Invariants` with the structural rules the profile states («Column» {nonBlank} → `NotEmpty`, {maxLength} → `MaximumLength`) and calls a required partial method for the rest. | Removes the two `NotEmpty` lines. Adds `MaximumLength` rules Role does not have today when a tag is added, which changes save-time behavior; fine in general, but not in a pilot that must change nothing. |

**Author lean:** 4B for the pilot. Revisit 4C after the pilot, together with a Ramani decision on
invariant messages.

### Decision 5 (461): which lines change and which stand

Quoted from `kanban/done/461-…/rfc/rfc.md`, "Final resolution (Steve, 2026-11-05)":

| 461 line | Under this RFC |
|---|---|
| "Generating the entity from the contracts inverts how the back end is modeled. The domain is built domain-first (UML, aggregates, Profile style); contracts are built UI-first" | **Stands.** This RFC is that domain-first UML, made executable. |
| "**Decision 1 and 2 are superseded.** No aggregate generator, no declaration on the entity, no additional-files machinery." | **Changes**, narrowly: "No aggregate generator **from contracts**. A generator may emit the aggregate's structure from a Ramani class model with the TimeWarp domain profile applied." "No declaration on the entity" **stands** (the declaration is the model, not attributes on the entity; that is why 2D is only a fallback). "No additional-files machinery" **stands** (2F not leaned). |
| "The domain is hand-written." | **Changes** to: "Domain behavior is hand-written: operation bodies, factories, derived members, and (for now) `Invariants`." |
| "Build check, not generation (AGENTS.md rule)." … TWA0039–TWA0043 | **Stands.** The analyzer reads the merged `Role` symbol and does not care which partial a member came from. |
| "Step two … generate the glue in `web-application`" | **Stands** as resolved by 476 (glue stays hand-written). |
| "Decision 3 is moot. Decisions 4, 5, 6 stand" | **Stands.** 4 (hand-written `Invariants`) is this RFC's 4B lean; 5 (owned collections on the existing grant tables, ports kept) is what the generated mapping reproduces; 6 (`InsertData` seed + delete guard) is untouched. |
| "Goldens become analyzer targets: Roles … FeedbackItem … Order under task 118 later." | **Stands.** Roles also becomes the model-sourced pilot; Profile stays the hand-written exemplar. |
| "464 is unchanged" | **Stands.** |

Also changes on adoption: `role-domain.cs` Design's first line ("Hand-written … task 461 final
resolution: domain-first, no generator") and `tw-aggregate-pattern` gaining a "Model-sourced
aggregate" section. Those edits belong to the pilot task, not this RFC.

### Decision 6 (pilot proof): what must hold before Role switches

| Check | How | Pass |
|---|---|---|
| Public surface unchanged | Compare `Role`, `PermissionGrant`, `AgentScopeGrant`, `RoleEntityTypeConfiguration` public and protected members before and after (`dotnet-inspect` API diff of web-domain and web-infrastructure). | No added, removed or changed member. |
| EF model unchanged | `dotnet ef migrations has-pending-model-changes` (EF 8+) against `PostgresDbContext`, or a test calling `Database.HasPendingModelChanges()`. | No pending change; the snapshot is untouched and `migrations add` would be empty. |
| Contract agreement | `./bin/dev build`. | TWA0039 to TWA0043 clean, 0 warnings. |
| Existing tests | `web-domain-tests/role-tests.cs`, `source/…/roles/in-memory-role-store-tests.cs`, `web-infrastructure-tests/ef-role-store-tests.cs`, `role-model-mapping-tests.cs`, the role catalog agreement and migration seed tests, the Roles handler tests, `web-server-integration-tests/features/admin/roles/*`. | Pass with no edit to any test file. |
| Generated output checked in | A golden of the generated files (like `goldens/ingress`), diffed by `dev workflow --phase test --group fast`. | A generator change shows up in review as a diff. |
| Model builds | A test that calls `RolesModel.Definition()` (runs profile constraints, CM017). | No exception. |
| Template smoke | `dev template-smoke --matrix` (the `postgres`-off variant must still compile: the EF generator emits nothing when web-infrastructure has no Postgres). | Green. |

If any check fails, the pilot stops and reports which model fact the generator could not express;
Role stays hand-written.

## Out of scope

Implementation; XMI in any form; identity package persistence (evaluate after the Role pilot);
handler projection and mutation glue (476 stands); state-machine behavior on aggregates (Role has
no lifecycle; FeedbackItem's status is the first candidate for Ramani state machines with
hand-written entry/exit/do behaviors).

## Task split (author plan, not balloted)

Superseded by **Fold-in proposal** at the end of this file, which is revised by the ballots. This
section is kept as the pre-ballot plan. Order is dependency order.

**timewarp-ramani**

1. UML 2.5.1 profile mechanism (Decision 1): `Profile`, `Stereotype`, `[Extends]`,
   `[StereotypeConstraint]`, `ApplyProfile<T>()`, `.Apply(...)` on class, attribute, association
   end, association, operation, enumeration, generalization; CM013 to CM017; Pele notation.
2. Navigability and `isDerived` (G1, G2), with the configure lambdas on `Attribute` and the
   association calls (G3).
3. Model reader as a source package (2B), record-emission opt-out on the chain (2.3), untyped
   operations (G4).

**timewarp-architecture**

4. TimeWarp domain profile + domain generator (web-domain) + EF mapping generator
   (web-infrastructure), the `-model.cs` layer (2E), tested on a throwaway model, not Role.
   Depends on 1 to 3.
5. Role pilot (Decision 6), including the `tw-aggregate-pattern` and Role Design-region edits.
   Depends on 4.
6. After 5: evaluate 3B (foundation store base classes), 4C (generated structural invariants),
   FeedbackItem, and identity package persistence. Evaluation tasks, not implementation.

## Ballot template

Append under **Reviewer opinions** (or write `rfc/<reviewer>-ballot.md` and the author merges it).

```markdown
### <agent/model name> — <date>
**Overall:** <one line>
**Decision 1 (profile DSL and first-cut rules):** <1A|1B|1C|1D|other> — <why; any first-cut row you would flip>
**Decision 2 (model reader):** <2A|2B|2C> + <2D|2E|2F>; record emission <a|b|c>; operations <untyped|IModelRecord> — <why>
**Decision 3 (what is generated):** <3A|3B|3C|other> — <why; any file disposition you dispute>
**Decision 4 (invariants):** <4A|4B|4C|other> — <why>
**Decision 5 (461 lines):** <agree|dispute row N> — <why>
**Decision 6 (pilot proof):** <agree|add/remove check> — <why>
**Anything the author missed:** <…>
```

## Reviewer opinions

Two ballots, on two models from two vendors. The full text is in the sidecar files and is not
rewritten here. Grok was briefed as the adversarial reviewer: argue against the author leans and
start with the two claims this RFC flagged as unverified.

| Reviewer | Model | Role | File |
|---|---|---|---|
| Claude Sonnet 5.5 | `claude-sonnet-5-5` | standard | `sonnet-ballot.md` |
| Grok | Grok Build (bridge run `run-mxf2m2jl-xtjznr`, session `3ecfba2d-dd90-41f3-8d79-33ca9b79bdc9`) | adversarial | `grok-ballot.md` (the Grok run could not create the file because of EACCES, so the implementer saved its returned text unedited) |

Short form of each ballot:

- **Sonnet:** 1A, 2B + 2E, (a), untyped operations, 3C, 4B, Decision 5 agree, Decision 6 agree
  with two added checks. Sonnet checked 14 claims, including the EF mapping sketch statement by
  statement, and found that all of them hold. Sonnet raised these points: 2E adds a runtime
  dependency on `TimeWarp.Ramani.Classes` and `TimeWarp.Builder` (Sonnet suggests a compile-only
  reference), the `.Records(Off)` opt-out must apply before anything is emitted, the
  pending-model-changes check has no caller today, the public-surface diff misses private members
  that EF binds by name, and the `MaxLength` constant naming convention is not written down.
- **Grok (adversarial):** 1A (with reader requirements), 2B with a revised 2E, (a), and operations
  left out of the pilot model. 3C without the operation signatures, 4B, a dispute on the Decision 5
  goldens row, and Decision 6 with added checks. Grok resolved both unverified claims. Analyzer
  load contexts are isolated per directory, with one residual risk on simple-name matching. The
  Pele annotation slot exists, but `{name = value}` and property stereotypes have no slot.

## Tally

### Re-verification (tw-rfc-ballot step 8)

The implementer re-checked these falsifiable ballot claims against the code on 2026-12-09:

| Claim (who) | Checked | Result |
|---|---|---|
| The grammar maps one layer to one project `{family}-{layer}` with one `Compile` glob (Grok) | `tools/dev-cli/services/feature-filename-grammar-generator.cs` `EmitProps`; `feature-filename-grammar.json` layers | **Holds.** Adding a `model` layer creates a `web-model` project. 2E as written does not work. |
| The locator's `typeKey` is `containerSymbol.ToDisplayString()`, and a second chain with the same key is CM011 (Grok) | ramani `class-model-chain-locator.cs` (`typeKey`), `class-model-generator.cs` (`typeKeys.Add`) | **Holds.** |
| 461 says "Roles (hand-written in this family)" (Grok) | `kanban/done/461-…/rfc/rfc.md`, Final resolution, goldens bullet | **Holds.** The Decision 5 row is wrong to say "Stands". |
| The evidence matrix path `msbuild/feature-filename-grammar.g.props` is wrong (Grok) | file system | **Holds.** The file is `source/container-apps/web/msbuild/feature-filename-grammar.g.props`. This is an objective correction and needs no vote. |
| EF Core 11.0.0 is pinned, so `has-pending-model-changes` exists (Grok) | `Directory.Packages.props` lines 133 to 134 | **Holds** (pin). The `dotnet-ef` command registration was Grok's decompile and was not re-run here. |
| Pele has `ClassNode.Annotations`, drawn as `«…»`, and fills it for `enumeration` and `abstract` (Grok) | ramani `timewarp-ramani-classes-pele/class-diagram-writer.cs` lines 48 and 60; `Line` stores the whole member text | **Holds.** No slot for `{name = value}` or for a property stereotype. |
| `web-infrastructure` does not reference the attributes project, so a profile there "is not obviously in scope" (Grok) | `web-infrastructure.csproj` → `web-application.csproj` → `web-domain.csproj` → `timewarp-architecture-attributes` (no `PrivateAssets`) | **Does not hold.** The reference is transitive, so profile types in the attributes project or in web-domain are visible to the infrastructure compilation. |
| Analyzer load-context isolation per directory (Grok, decompiled SDK 11.0.100 `AnalyzerAssemblyLoader`) | not re-run | Accepted as Grok reported it. It only matters for 2A, which no one votes for. |

### Votes

| # | Topic | Author lean | Sonnet | Grok (adv.) | Status |
|---|---|---|---|---|---|
| 1 | Profile DSL, first cut | 1A, table as written | 1A, no flip; add "tag values are constants" as its own row | 1A, no flip; reader requirements (below) | **3–0 accept 1A**, with refinements |
| 2.1 | Share the interpreter | 2B | 2B | 2B (load-context fear is not the reason, but 2B still wins) | **3–0 accept 2B** |
| 2.2 | Cross compilations | 2E (fallback 2D) | 2E + compile-only Ramani reference | 2E revised: grammar include-list, `internal` holder + `InternalsVisibleTo`, `ExcludeAssets="runtime"` | **Agree on one model compiled into two projects; dissent on how. Q1** |
| 2.3 | Record emission opt-out | (a) | (a) | (a) | **3–0 accept (a)** |
| 2 ops | Operations in the model | untyped `Operation(name, …)` | untyped | leave operations out of the pilot model | **Dissent. Q2** |
| 3 | What is generated | 3C, with the 4 operation signatures generated as partials | 3C, no dispute | 3C without operation signatures | **3–0 on 3C; the operation-signature part goes with Q2** |
| 4 | Invariants | 4B | 4B | 4B; state that the model is the source of structure, not of the rule set | **3–0 accept 4B**, with Grok's statement |
| 5 | 461 lines | as tabled | agree | dispute the goldens row | **Author accepts Grok's correction. Q3 asks Steven to confirm.** |
| 6 | Pilot proof | 7 checks | agree + 2 checks | add 4 checks, rewrite 1 | **3–0 to add; no conflict between the additions** |

### Agreed refinements (no dissent, folded into the follow-up list)

- **D1 reader requirements (Grok, Sonnet).** The interpreter walks `ObjectCreationExpressionSyntax`
  in `.Apply(new X(...))`. It resolves named arguments and omitted arguments through the semantic
  model, and takes the default of an omitted argument from `IParameterSymbol.ExplicitDefaultValue`.
  An enum tag comes back as its underlying integer, and the reader maps it to the enum member.
  CM015 covers a non-constant argument. The first-cut table gains the row "tag values are
  compile-time constants".
- **D1 notation (Grok).** Pele draws `«Stereotype»` through the existing `Annotations`. It needs
  new slots for the `{name = value}` tag compartment and for a property stereotype
  (`ClassMember` has no stereotype field). That is Pele work in Ramani follow-up 1.
- **D2 dependency (both).** Layers that compile the model reference `TimeWarp.Ramani.Classes` with
  `ExcludeAssets="runtime"`. The published server must not contain `TimeWarp.Ramani.Classes.dll`
  or `TimeWarp.Builder.dll`. The test project keeps a normal reference so that `Definition()` runs.
- **D2.3 ordering (Sonnet).** `.Records(Off)` suppresses emission before anything is emitted, and a
  test proves that no second `Role` appears.
- **D4 statement (Grok).** The resolution states that the model is the source of structure and
  not of the rule set. Profile constraints fail only in the `Definition()` test, not in the build.
  The diagram may show a `{nonBlank}` rule that `Invariants` also states by hand.
- **D6 checks.**
  - The public-surface diff also covers the non-public members EF binds by name (the private
    constructor and the backing fields) and the new model holder type (Sonnet, Grok).
  - The EF check is `dotnet ef migrations has-pending-model-changes` through the existing
    design-time factory, or a new test. Do not use raw `migrations add`, which misses the linked
    snapshot (Grok, `tools/dev-cli/services/db-ef.cs`).
  - The published server output has no Ramani or Builder assembly (Grok).
  - A second class model in the same compilation is not dropped on `typeKey` (Grok).
  - The `Definition()` test runs from a compilation that can see the holder (Grok).
- **Objective fix.** Correct the evidence path to
  `source/container-apps/web/msbuild/feature-filename-grammar.g.props`.
- **Unverified claims closed.** Analyzer load contexts are isolated per directory (Grok, decompiled
  SDK 11.0.100). The Pele annotation slot exists; the tag and property-stereotype slots do not.
- **Pele and Visual Studio (Grok).** Generators on net11.0 do not load in Visual Studio. That is
  already true for both repos, and the pilot does not assume an IDE run.

### Questions for Steven

**Q1 (Decision 2.2): how does one model file reach web-domain and web-infrastructure?**
Both reviewers keep 2E's "one model, compiled into each generating layer". Re-verification shows
that 2E as written does not work: a `model` grammar layer makes a `web-model` project. A `file`
holder is also invisible to the `Definition()` test. The choices:

- (i) **Grok's revision.** The grammar JSON gains an include-list form (one suffix, several
  projects): `-model.cs` compiles into `web-domain` and `web-infrastructure`. The holder is
  `internal static class RolesModel` (not `file`), with `InternalsVisibleTo` for web-domain-tests.
  Ramani is a compile-only reference. A second holder with the same name in the same namespace is
  then a compile error, so the `typeKey` collision cannot happen silently.
- (ii) **2D carrier attributes** (the original fallback). The domain generator stamps attributes,
  and the EF generator reads them from metadata. This breaks 461's "no declaration on the entity".
- **Author's revised lean: (i).**

**Q2 (Decisions 2 and 3): do operations go in the pilot model?**

- (a) **Out of the pilot model (Grok).** The four operations stay wholly hand-written in
  `role-domain.cs`. TWA0040 already proves that they match the contracts. G4 (untyped operations)
  leaves the pilot's critical path. Cost: the Role diagram has an empty operations compartment.
- (b) **In the model as signatures, generated as partial declarations (original lean).** The
  diagram shows them, and a missing body is a compile error. Needs G4 first.
- (c) **In the model for the diagram only, not generated.** Nothing checks the model against the
  code. Both reviewers' reasoning argues against this.
- **Author's revised lean: (a) for the pilot, then (b) as a follow-up once G4 lands**, because the
  diagram is half of Steven's goal.

**Q3 (Decision 5): confirm the goldens row change.** The 461 line "Goldens become analyzer
targets: Roles (hand-written in this family), …" becomes "**Changes:** Roles becomes the
model-sourced golden; Profile stays the hand-written exemplar." The author accepts Grok's
correction.

**Q4 (Decision 1): the first-cut table, with one row added.** Steven confirms that 1A ships with
`isRequired`, abstract and general stereotypes, several stereotypes per element, required tags and
constant tag values in. `isStrict` and the metaclass/metamodel references, stereotypes on
stereotype properties, and profile nesting or import are out. Both reviewers agree with this.

### Steven's resolution (2026-12-09)

- **Q1:** (i), the grammar include-list. `-model.cs` compiles into web-domain and
  web-infrastructure; `internal` holder with `InternalsVisibleTo` for tests; compile-only Ramani
  reference.
- **Q2:** (a) operations stay out of the pilot model and are wholly hand-written; (b) generated
  partial signatures become a follow-up once Ramani G4 lands.
- **Q3:** confirmed. Roles becomes the model-sourced golden; Profile stays the hand-written
  exemplar.
- **Q4:** confirmed. The first-cut profile table ships as listed, with the "tag values are
  compile-time constants" row.
- Every 3–0 vote and the agreed refinements stand as written above.

The fold-in proposal below already assumes Q1 (i) and Q2 (a), so it needs no revision.

## Fold-in proposal (revised by the ballots; approved and filed 2026-12-09)

Steven approved this list on 2026-12-09. Filed as timewarp-ramani 042 (entry 1), 043, 044 and
timewarp-architecture 584, 585, 586, 587, in the order below.

Each entry lists its repo, title, scope, what it depends on, and the decision it implements. The
order follows the dependencies. Steven approves the list, with his answers to Q1 and Q2 applied,
before any task is filed. The entries assume the author's revised leans: Q1 (i) and Q2 (a).

**timewarp-ramani**

1. **UML 2.5.1 profiles: mechanism, reader and Pele notation.** Implements Decision 1 (1A and the
   first-cut table, Q4).
   - Scope: `Profile`, stereotype records, `[Extends]`, `[StereotypeConstraint]`,
     `ApplyProfile<T>()`, and `.Apply(...)` on class, enumeration, association, generalization
     and (after 2) property. CM013 to CM017.
   - Reader requirements (named arguments, omitted arguments from metadata defaults, enum tags,
     `ObjectCreationExpressionSyntax`).
   - Pele: `«Stereotype»` through `Annotations`, a tag compartment for `{name = value}`, and a
     property-stereotype field on `ClassMember`.
   - Depends on: none.
2. **Navigability, `isDerived`, and configure lambdas on attributes and association ends.**
   Implements G1, G2, G3.
   - Scope: a non-navigable association end, which answers the 001 back-reference "shell"
     question. `/derived` properties, and `Attribute(..., configure)` plus a configure lambda on
     association ends, so that `.Apply` reaches Property.
   - Depends on: 1 (for `.Apply` on Property). Could land without it.
3. **Model reader as a source package and the record-emission opt-out.** Implements Decision 2.1
   (2B) and 2.3 (a).
   - Scope: a `TimeWarp.Ramani.Classes.Generators.Sources` contentFiles package (locator,
     interpreter, equatable model, applied stereotypes), consumed by Ramani's own generator the
     same way. `.Records(RecordEmission.Off)`, applied before any emission.
   - Untyped operations (G4) move out of this task (Q2 (a)). File them later with the operation
     follow-up in entry 7.
   - Depends on: 1.

**timewarp-architecture**

4. **Feature-filename grammar: one suffix compiled into several projects.** Implements Q1 (i).
   - Scope: an include-list form in `feature-filename-grammar.json`, the generator and the
     `.g.props`, `dev regenerate-generated`, and the drift check. `-model.cs` compiles into
     `web-domain` and `web-infrastructure`.
   - Depends on: none. It can run in parallel with 1 to 3.
5. **TimeWarp domain profile and the domain and EF mapping generators, on a throwaway model.**
   Implements Decisions 1 (the consumer profile), 2.2 and 3 (structure, value objects, mapping).
   - Scope: profile types (AggregateRoot, Entity, ValueObject, Id, Column, Owned) in the
     attributes project, which web-infrastructure sees transitively. A domain generator in
     web-domain and an EF generator in web-infrastructure that emits nothing when Postgres is
     off. A compile-only `TimeWarp.Ramani.Classes` reference. The `MaxLength` constant naming
     convention goes in a Design region.
   - Tested on a throwaway model, not Role.
   - Depends on: 3, 4. Needs 1 and 2 through 3.
6. **Role pilot.** Implements Decision 6 with the added checks, Decision 3C (operations
   hand-written, Q2 (a)), 4B, and Decision 5 (461 supersession text, the `role-domain.cs` Design
   edit, and a "Model-sourced aggregate" section in `tw-aggregate-pattern`).
   - Scope: `roles-model.cs`, the split of `role-domain.cs`, generated value objects and
     `RoleEntityTypeConfiguration`, and a checked-in golden diffed by the fast CI group.
   - Proof: no surface diff, including members EF binds by name; `has-pending-model-changes`
     clean; TWA0039 to TWA0043 clean; tests unedited; no Ramani or Builder DLL in the publish
     output; `dev template-smoke --matrix`.
   - Depends on: 5.
7. **After the pilot: evaluation tasks, not implementation.**
   - Operations in the model (Q2 (b), needs Ramani G4).
   - 3B foundation store base classes.
   - 4C generated structural invariants, with a Ramani decision on invariant messages.
   - FeedbackItem, the first case for state machines.
   - Identity package persistence.
   - Depends on: 6.
