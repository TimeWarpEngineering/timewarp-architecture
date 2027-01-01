---
name: tw-aggregate-pattern
description: "**TIMEWARP SKILL** — the golden aggregate-root pattern: typed id, `Entity<TId>` base, fail-closed `Create`, named mutations with no public setters, a private nested `Invariants` validator, and save-time enforcement via `DomainInvariantsGuard`/`AggregateDbContext`. Invoke before adding or reviewing an `IAggregateRoot`, or when TWA0011/TWA0012 fire. WHEN: add an aggregate, IAggregateRoot, aggregate root, TWA0011, TWA0012, Invariants validator, typed id."
when_to_use: aggregate root, IAggregateRoot, Entity<TId>, typed id, TypedId, Invariants validator, DomainInvariantsGuard, AggregateDbContext, TWA0011, TWA0012, contract agreement, TWA0039, TWA0040, TWA0041, TWA0042, TWA0043, NotAggregate, Computed, fail-closed construction, named mutation, concurrency token, Version
---

# Aggregate pattern (TWA0011/0012)

An aggregate is a domain entity that is the consistency boundary for a set of invariants.
Every aggregate root in this repository follows the same golden pattern. This skill is the
pattern SSOT, including the persistence walkthrough (EF mapping → host registration → SaveChanges → tests).

## Detection — when to invoke

| Signal | How to find it |
|--------|----------------|
| Adding a new `IAggregateRoot` | any domain type that owns its own consistency boundary |
| `TWA0011` / `TWA0012` diagnostic | analyzer output names the aggregate type |
| "Where does the invariants check run?" | save path, not construction |
| Reviewing a `Create`/mutation method for a domain type | fail-closed construction check |

## The golden pattern

- **Typed id.** The aggregate's id is a `[TypedId] readonly partial record struct` (e.g.
  `ProfileId`), never a raw `Guid` (TWA0056, `tw-web-api-contracts`). See `web/features/profile/profile-id-ids.cs`.
- **`Entity<TId>` base.** The aggregate inherits `TimeWarp.Foundation.Entities.Entity<TId>`
  (get-only typed `Id`, identity-based equality, a store-owned `Version` concurrency token) and
  implements the marker interface `IAggregateRoot`.
- **Fail-closed construction.** A private constructor plus a static `Create(...)` factory with
  guard clauses — an aggregate can never exist half-initialized or with an obviously-invalid
  required field.
- **Named mutations, no public setters.** State changes are intention-revealing methods
  (`Rename`, `SetLanguage`, ...), never `{ get; set; }`.
- **Nested `Invariants` validator.** A `private sealed class Invariants : AbstractValidator<T>`
  declares the aggregate's full rule set. It stays `private` so contract-validator
  auto-registration (`AddValidatorsFromAssemblyContaining`) never picks it up as a request
  validator.
- **Save-time enforcement.** `DomainInvariantsGuard` discovers and runs the nested `Invariants`
  validator for every changed `IAggregateRoot` from `AggregateDbContext.SaveChanges(Async)`
  before the save proceeds. Host contexts (e.g. `PostgresDbContext`) inherit that base; they do
  not reimplement the hook. Guard clauses in `Create`/mutations and the save-time validator are
  **complementary, not redundant**: the former makes invalid states hard to construct, the
  latter makes them impossible to persist regardless of which code path produced them.
  Child-only mutations resolve to the owning root so invariants and `Version` still run.

## Placement

An aggregate's domain type is `<name>-domain.cs` in its owning slice. Its typed id sits
alongside it: `<name>-id-ids.cs` (the `ids` layer, slice namespace) when a contract, route or
the SPA carries the id, so the root and its contracts share one id type (`role-id-ids.cs`,
`feedback-item-id-ids.cs`); `<name>-id-domain.cs` when only the domain uses it. Both follow the
`<name>[-<function>]-<layer>.cs` filename grammar. See `tw-feature-placement` for the full grammar, registry, and
use-case-folder rules; this skill covers the aggregate's internal shape, not where the file
lives.

## Enforcement map

| Rule | Requires | Why |
|------|----------|-----|
| **TWA0011** | An `IAggregateRoot` must declare a nested `Invariants : AbstractValidator<T>` | Fail-closed: no validator means `DomainInvariantsGuard` cannot check the aggregate at save time |
| **TWA0012** | That nested `Invariants` must be `private` | Keeps it out of `AddValidatorsFromAssemblyContaining` auto-registration — it is a save-time domain check, not a request validator |
| **TWA0039–TWA0043** | The root agrees with its operation group's contracts (below) | Contracts are UI-first and the domain is domain-first; the build proves the root satisfies what the contracts ask for |

### Contract agreement (TWA0039–TWA0043)

The domain is never generated from contracts. Its behavior is hand-written; a model-sourced
aggregate takes its structure from a class model (below), not from contracts. `ContractAgreementAnalyzer` runs in
the compilation that sees both `web-contracts` and `web-domain` (web-application) and checks the
root against the `[Operation]` group it serves. **Link:** the root's slice namespace is its
namespace without a trailing `.Domain` (`Features.Admin.Roles.Domain` → `Features.Admin.Roles`);
the root satisfies every group with an operation in that namespace, and then every operation in
the group is checked wherever it lives. Nothing is declared on the entity. **Names match exactly;
drift is an error, not a mapping.** The one name rule is the key: a contract `RoleId` maps to the
root's `Id`. Compatible types: the same type and nullability; a value wrapper and what it wraps
(`RoleId` ↔ `Guid` through `Value`, `PermissionGrant` ↔ `string` through its one property); two
collections with compatible elements; two enums with the same member names (the wire enum that
mirrors a domain enum, because contracts must not reference domain; values are not compared); and
`T?` against `T?` of compatible `T`. On the write side (details members, `Set` elements), `Guid?`
against `Guid` is still drift. A query response may widen the root's `T` to `T?`: the handler may
null a projected value for one audience (`FeedbackActivityEntry.AuthorPrincipalId` on the filer's
copy), and the member is still checked, not `[Computed]`. `T` against a root `T?` is drift on
both sides.

Query responses are walked past the top level. A member and its root member that are both classes
(or both collections of classes) are compared member by member. For example,
`FeedbackActivityEntry` projects from the owned `FeedbackActivity` child, and the message names the
child. A non-list response wraps its projection when its only non-`[Computed]` member has no root
member of its name and is a contract class (or a list of one). `GetFeedbackForAdmin.Response.Item`
(`FeedbackAdminView`) and `ListMyFeedback.Response.Items` are checked against the root one level
down, the way a `ListResponse<T>` is checked through `T`. A response that projects any other member
has no wrapper, so an unmatched class member there is reported as missing.

| Id | Severity | Requires |
|----|----------|----------|
| TWA0039 | error | Each member of an `I*Details` interface a command implements exists on the root with a compatible type |
| TWA0040 | error | A `Set<Name>` command with one list member has a public `Set<Name>(collection)` mutation (the root's own name drops out: `SetRolePermissions` → `Role.SetPermissions`) |
| TWA0041 | error | Each query-response member (a `ListResponse<T>` is checked through `T`) maps to a root member; a handler-derived value is `[Computed]` on the member or the response |
| TWA0042 | warning | Any other command says why with `[NotAggregate("reason")]`: a delete by route id; an operation grouped here for hosts that stores elsewhere; or a named mutation no check covers (a status transition, a thread append), with the reason naming the mutation |
| TWA0043 | warning | A group whose operations sit in two roots' slice namespaces is ambiguous; give each root its own group |

When a check fires, fix the side that drifted: rename the contract member or the domain member so
both say the same thing, or add the missing mutation. `[Computed]` and `[NotAggregate]` live in
`TimeWarp.Architecture.Attributes` and state a fact about the contract; they are not a way to
silence drift.

### Projection and mutation calls stay hand-written

The analyzer proves a projection *can* be written. The handler still writes it. There is no
mapper library and no projection or handler generator.

- **One projection per aggregate and response shape.** Put it in one static method in the
  slice's application layer (for example `FeedbackContractMap`). A second handler that returns the
  same shape calls that method, so the shape is never written twice.
- **Named arguments.** Write `new Response(roleId: role.Id, name: role.Name, …)`. Two members
  of the same type cannot be swapped silently, and a dropped optional parameter is visible in the
  diff.
- **Agreement by name is not the value.** A member can match its root member by name and still
  need a filtered or redacted value for its audience: `GetFeedback.Response.Activity` is the filer
  thread with internal notes removed and admin ids redacted, not `FeedbackItem.Activity`. A test
  asserts what each audience must not see.
- **Ordering and normalization belong to the root.** When every read of a collection wants the
  same order, the root's property returns it in that order. A handler does not reorder it.
- **The handler supplies who and when.** A handler calls the named mutation with the command's
  values, behind any `Can…` check. When the mutation records who acted or when, the handler also
  passes the acting principal and the clock; the root does not read ambient context. A rule that
  answers with a status code (protected core, 409) runs in the handler before the call.

## Exemplar

Read the Role model and its hand-written partial before adding an aggregate:
`web/features/admin/roles/roles-model.cs` and `role-domain.cs`. Role is the model-sourced
golden (next section), including owned child collections. Profile uses the same pattern for
a scalar aggregate. `web/features/profile/profiles-model.cs` generates the structure and
mapping for `profiles.profiles`. Its `Email` and `Notifications` columns use
`OmitFromConstructor` to keep the private constructor limited to the id and required strings.
EF loads those properties through their private setters. `PostgresDbContext` discovers the
generated configuration via `ApplyConfigurationsFromAssembly`, and the separate
`ProfileAvatar` mapping reads its `SchemaName`.
<!-- why: task 636-001, 2026-12-18 -->
`Version`'s `.IsConcurrencyToken()` is supplied for free by the `AggregateDbContext` `Version`
convention — an aggregate's own mapping does not declare it.

## Which types are modelled

Structure of a web aggregate comes from a Ramani class model. Behavior (`Create`, mutations,
`Invariants`) stays in the hand-written partial. A shape the generators refuse (TWE021), or a
facet the profile cannot express yet, stays hand-written until supported. Name the missing
facet in the type’s Design region (Refused vs. not expressible, under Model-sourced aggregate).

- **Web aggregate roots** (`IAggregateRoot` in the web app) are model-sourced. Profile,
  AgentHumanLink, and FeedbackItem are that port. AgentHumanLink can now model its indexes, column
  defaults, and jsonb string list. FeedbackItem needs enum-as-string and an owned activity
  value object whose key is a subset of its attributes, with optional attributes, derived
  members, and a private constructor (the emitter writes a public one).
- **FeedbackAttachment** is a non-root «Entity». The domain generator emits its structural
  partial. Its hand-written configuration calls generated `FeedbackAttachmentReferences.Configure`
  for the optional link to FeedbackItem and maps `Version` without a concurrency token.
  Both owner ids are logical references to the exported Principal key. See
  [cross-model references](references/ownership-and-deletion.md#cross-model-references).
  why: task 740.
  A second root in `Features.Feedback` makes the `feedback` operation group ambiguous
  (TWA0043). Link and unlink go through `ExecuteUpdateAsync`, so a nested `Invariants` class
  does not run there and is not how that rule is enforced.
- **ProtectedSecret** is the first plain «Row» ported to Ramani. The holder in
  `platform/postgres/protected-secrets-model.cs` defines the row and its EF mapping.
  The partial in `protected-secret-domain.cs` keeps `Create`, `Replace`, and validation.
  Only the secret store writes the ciphertext.
  <!-- why: task 638-006 review M1, 2026-12-19 -->
- **PrincipalRoleAssignment** and **PrincipalAgentScopeGrant** are host-owned «Row»s with
  composite keys and no foreign key. The packaged Principal cannot own a web role id.
  Each replace-set store calls its row’s `Create` factory. The generated configurations
  share the row namespaces, `Features` and `Authorization` respectively.
  <!-- why: task 638-007, 2026-12-19 -->
- **CreditBalance**, **CreditDebit**, **CreditReceipt**, and **ConsumedPaymentReference**
  share `platform/postgres/ledger-model.cs`. Each «Row» has its own key. The credit
  ledger writes with single SQL statements and the reference store inserts once.
  Keep the replay key unbounded. The 64-character limit applies to the method.
  <!-- why: task 638-008, 2026-12-19 -->
- **FeedbackAttachmentBytes** is a standalone «Row» defined in
  `web/features/feedback/feedback-attachment-bytes-model.cs`. The partial in
  `feedback-attachment-bytes-domain.cs` validates inputs in `Create`. The blob store
  writes the payload separately so ordinary attachment reads skip it.
  <!-- why: task 638-010 review M4, 2026-12-19 -->
- **ProfileAvatar** shares `web/features/profile/profiles-model.cs` with Profile. Its
  `ProfileId` key cascades deletes from Profile. The avatar store upserts the row
  independently so profile reads skip the bytes. Keep `Create`, `Replace` and text
  validation in `profile-avatar-domain.cs`.
  <!-- why: task 638-010, 2026-12-19 -->
- **Principal** is a non-root «Entity» in `timewarp-identity/principals/principals-model.cs`.
  Its partial keeps the trust and activity rules and `Snapshot(version)`. The host maps
  the generated properties and the store owns version changes.
  <!-- why: task 638-011, 2026-12-19 -->

- **Credential** is a non-root «Entity» in `timewarp-identity/credentials/credentials-model.cs`.
  Its partial keeps the private EF constructor that combines three registration columns into
  `RegisteredWith`. The generated constructor takes the record and the store-owned version.
  <!-- why: task 638-012, 2026-12-19 -->

- **SiteSettings** is a non-root «Entity» in `timewarp-identity/settings/site-settings-model.cs`.
  The model declares both lists with multiplicity `0..*`. The host maps them as jsonb.
  The partial keeps the singleton id, policy rules and `Snapshot(version)`.
  <!-- why: task 638-013, 2026-12-19 -->

**TimeWarp.Identity** uses the domain profile
  and the domain model generator. The library compiles a copy of the profile under
  `TimeWarp.Identity.DomainModel` (`CompileDomainProfile` in `timewarp-identity.csproj`), and its
  Ramani reference is compile-only and private, so package consumers take no Ramani dependency.
  Identity entities are non-root «Entity» classes, off `IAggregateRoot`: the store owns
  `Version`, and a root would be bumped again by `AggregateDbContext`. The library stays EF-free,
  so the host's hand-written configuration keeps mapping them.
  Set `Entity(UseHolderNamespace: true)` on one entity to generate all domain types in the
  model in the holder's namespace (`TimeWarp.Identity`). Web models default to `<holder>.Domain`.
  Set `Entity(StoreOwnedVersion: true)` on each store-versioned entity. Its constructor takes a
  trailing `long version` and calls `base(id, version)`. Keep `Snapshot(version)` on the hand-written
  partial. `dev regenerate-generated` collects library goldens alongside web goldens.
  <!-- why: task 638-004 review M1, 2026-12-19 -->

why: Steven, task 639 (2026-12-18), clarified the goal for task 638; task 638 placements and the library profile copy (2026-12-19); task 638 review round 1, row namespace and construction, store-owned version constructor (2026-12-19).

Owned child collections follow Role:

- Value-record children (`PermissionGrant`, `AgentScopeGrant`) sit over private backing lists.
  The mapping is `OwnsMany` with field access on those lists and keys made of the owner id plus
  the value, so there is no surrogate id.
- Full-replace setters keep a child instance that is already present, so EF writes only the
  difference.
- A catalog the domain cannot reference (contracts, other libraries) is copied into the domain
  (`role-catalog-domain.cs`). A test that sees both assemblies fails when the copy drifts.
- A rule that must answer with a status code (protected core, 409) stays in the application
  layer. The domain only throws.

## Model-sourced aggregate

An aggregate's structure can come from a TimeWarp.Ramani class model with the TimeWarp domain
profile applied (task 580, piloted on Roles in task 586). **The model is the source of structure,
not of the rule set.** Roles is the golden: `web/features/admin/roles/roles-model.cs`, with the
generated output checked in under `goldens/domain-model/roles/`.

| Generated from the model | Hand-written |
|---|---|
| The root's structural partial: `Entity<TId>, IAggregateRoot`, private backing lists, the private constructor EF binds by parameter name, private-set properties, owned navigations, `public partial void Name(...);` for each plain operation | Both `Create` factories and every operation body (`partial` is not metadata). Pre, Post and Guarded stay out of the model |
| Value-object children (`PermissionGrant`, `AgentScopeGrant`): constructor shape checks and the `MaxLength` constant | A derived member (`IsProductRole`) and a navigation with a custom read (`AgentScopes` in catalog order), as bodies of the partial declarations the generator emits |
| The EF `IEntityTypeConfiguration` (same class name and public constants a hand-written one had), only when `postgres` is on | The nested private `Invariants`: the aggregate's full rule set (TWA0011/TWA0012 apply to the merged type) |

- **Holder.** `internal static class <Plural>Model` in `<plural>-model.cs` in the slice folder and
  the slice namespace. A `-model.cs` file compiles into `web-domain` and `web-infrastructure`
  (`tw-feature-placement`, `sharedLayers`). The chain calls `.Records(RecordEmission.Off)` and
  `.ApplyProfile<DomainModel.DomainProfile>()`. Ramani types are written fully qualified.
- **Stereotypes.** «AggregateRoot» (Table, Schema, UseHolderNamespace),
  «Entity» (Table, Schema, UseHolderNamespace, StoreOwnedVersion), «ValueObject», «Id» (an attribute named `Id`
  whose type is a `[TypedId]`), «Column» (Name, MaxLength, Precision, Scale, NonBlank,
  DefaultValue, DefaultValueSql, EnumAsString, Key, OmitFromConstructor, CopyOnGetField), and
  «Owned» on a composition's whole end (Table, Field, NavigationRead). The part end is
  `NonNavigable()`. «ApplicationRoot» on an aggregate the logical application singleton owns.
  «Delete» on an association, only to repeat the matrix. Profile types:
  `web/platform/domain-model/domain-profile-model.cs`.
- **«Row» (Table, Schema).** Mark each required key attribute with `Column(Key: true)`.
  Declaration order determines composite key order. A single string or typed-id key gets
  `ValueGeneratedNever()`. By default the class and EF configuration share the holder namespace.
  The class has no identity base or inherited Version. Its private constructor only assigns
  stored attributes. Put `Create`, argument checks and replacement rules on the partial.
  Rows support the same indexes and column defaults as aggregate roots.
  Apply `new DomainProfile.RowForeignKey("Profile", DomainProfile.DeleteBehavior.Cascade)`
  to share the row's entire key with another row or aggregate root in the same model.
  Key types must match in order. The relationship is required and one-to-one with no
  navigations. Delete behaviors are `Cascade`, `Restrict` and `NoAction`.
  Set `RowForeignKey(..., UsePrincipalMapping: true)` to put both the row and its mapping
  in the principal configuration's Infrastructure namespace and reuse its `SchemaName`.
  The generator requires an aggregate root principal and the same named schema on both
  types. It rejects other combinations. The mapping uses length literals in `HasMaxLength`
  and the row exposes no public length constants.
  <!-- why: task 638-010 review M1, 2026-12-19 -->
- **«CheckConstraint» (Name, Sql).** A row or aggregate root can apply one table check,
  for example `new DomainProfile.CheckConstraint("CK_credit_balances_Balance_not_negative", "\"Balance\" >= 0")`.
  The generated `ToTable` calls `HasCheckConstraint` with the supplied name and SQL.
- **Binary storage.** A `byte[]` attribute maps to PostgreSQL `bytea`. For a copying getter use
  `new DomainProfile.Column(CopyOnGetField: "HandleField")`. The constructor stores the array
  directly in the private readonly field, so pass an array the caller can give up. Generated
  EF mappings use field access. For a non-root «Entity» such as `Credential`, bind the same
  field name in the host mapping.
- **Enum storage.** Use `new DomainProfile.Column(EnumAsString: true, MaxLength: 32)` for
  string conversion and a length limit. Omit the conversion to keep EF’s enum default.
- **Owned records.** Use `new DomainProfile.ValueObject(PrivateConstructor: true)` to restrict
  construction to the partial record. The default constructor visibility is public. Keep internal
  factories and derived property bodies on the partial. Only stored attributes enter the constructor.
  The owner id starts the key. Mark required stored attributes with `Column(Key: true)` to
  select the rest in model order. With no marks, all required stored attributes join the key.
  Optional (`0..1`) attributes and derived members never join it.
- **Aggregate storage.** Apply «Index» to the root with comma-separated property names in key
  order and optional `Unique: true`. For a filtered index, use either literal SQL in `Filter`
  or `FilterMember: "OpenLinkIndexFilter"` to reference a static string member on the infrastructure
  configuration partial. This lets the filter use `nameof` and enum casts.
  On «Column» choose a Boolean `DefaultValue`
  or a SQL `DefaultValueSql`. For `IReadOnlyList<string>` use `string` with multiplicity `0..*`
  and «JsonbStringList» (`Converter`, `Comparer`). Name the two static members of the
  infrastructure configuration partial. The generator maps the list as required `jsonb`.
- **The hand-written partial** is `<name>-domain.cs`: `public sealed partial class <Name>` with
  no base list, plus the Purpose and Design regions. A partial member the generator declares and
  the author does not write is a compile error, so the model and the code cannot disagree.
- **Operations.** A plain operation emits `public partial void Name(...);` (or the bound return
  type when the model has `Returns`). Multiplicity follows the attribute rule: `1` is the bound
  `TypeName` and `0..1` is that type with `?`, for a parameter and a return. A multi-valued
  parameter (upper bound greater than 1) is `IEnumerable<T>` of that type; a multi-valued return,
  or any other parameter multiplicity, is TWE021. Ramani's
  `TypeOf` would write `IReadOnlyList<T>`, and CM009 accepts only scalars and model classifiers as
  `TypeName`, so a collection is the element type with multiplicity `0..*` (Role's
  `SetPermissions` / `SetAgentScopes` stay `IEnumerable<string>`). Pre, Post and Guarded stay
  TWE021. `Create` stays hand-written. `partial` is not metadata.
- **Proof before switching an aggregate.** No member diff on the root, its value objects, or its
  configuration (including the private constructor and backing fields EF binds by name);
  `dotnet ef migrations has-pending-model-changes` clean; existing tests pass unedited; a test
  that calls `<Plural>Model.Definition()` (the profile constraints run only there, not in the
  build).
- **Golden.** `dev regenerate-generated` writes `goldens/domain-model/<model>/`, and the fast CI
  group fails on a diff. After a model or generator change, run it and commit the result.
- **Refused vs. not expressible.** Two kinds of gap, and only the first fails the build.
  - *Refused* (TWE021 at build): the model states something the reader rejects. That is an
    abstract class, generalization, Pre/Post/guarded operations, a single-valued owned part, a
    many-valued attribute outside the two cases below, an optional
    key member, a value object with no required stored attribute, or a «Row» missing a key
    or carrying «Id».
    - Use «JsonbStringList» for stored strings with a converter and comparer.
    - On a non-root «Entity», a many-valued hand-written record or model «ValueObject» emits
      `IReadOnlyList<T>` with the usual setter visibility. The host maps the list. A single
      hand-written record binds like any other type visible in the model file. «AggregateRoot»
      and «Row» still refuse record and value-object lists because their EF mapping is generated.
  - *Not expressible* (no diagnostic): the profile has no tag for the facet, so a model that
    leaves it out compiles clean and the emitter writes its default. This includes shadow properties
    and generated EF configuration for a non-root «Entity» outside strict composition.
    A clean build is not mapping or API parity. When the hand-written type has
    one of these, either keep it hand-written until supported or prove the port by asserting
    the generated mapping and constructor: the member diff and `has-pending-model-changes`
    under **Proof before switching an aggregate**, plus a generator test or golden line that
    shows the enum conversion, key, or constructor accessibility.
  - A generator task that adds a tag moves that facet from not expressible to supported, and
    its tests assert the generated mapping or constructor. Refused shapes it does not add stay
    TWE021. A model that opts into strict ownership reports those graph failures as TWE022,
    and TWE022 is still reported when a first-cut TWE021 also fires.

## Ownership and deletion

The settled matrix is one effective owner for every persistent class except the logical
application singleton. Paths are acyclic and reach that singleton. Cardinality is not ownership.
Composition of a value object cascades by convention. A strict aggregate can compose an
«Entity» collection with a stable typed key, required immutable owner and explicit cascade.
Register both configurations and install the owner guard before writes. Load the aggregate
with its parts for edits so its invariants and version cover the whole change.
why: task 735.

Aggregation is `Restrict`. A plain
association is not ownership: required emits `NoAction`, optional emits `ClientNoAction`.
A typed id with no line is not a foreign key. Strict ownership failures are TWE022.

`Organization` as a tenant boundary is `tw-tenancy` (task 729). The tenant owner is an
«ApplicationRoot». A workspace is a different type aggregated by it. Business rows that opt in
are aggregated by the organization. An optional workspace link is a plain association whose
workspace end is many, so the foreign key is not a unique `WithOne`. The folder protocol is
not the isolation key.
why: task 729

The generated shape, the PostgreSQL outcomes, the owner-trigger install, Financial, and the deferrals are in
[references/ownership-and-deletion.md](references/ownership-and-deletion.md).
why: task 724. The trigger install is review round 2 M6.

## Persistence golden path (Postgres + EF)

The template's default durable path is **Postgres-only state-store EF**. No SQL Server dual
story, no event sourcing as the default, no in-app `EnsureCreated`. Hosts inherit
`AggregateDbContext` so SaveChanges enforcement is not sealed inside one product context.
Npgsql stays host-only.

- **Schema-per-slice** on a single `PostgresDbContext` (`ToTable("orders", "orders")`). A second
  DbContext per module is an earned exception.
- **EF migrations are the only schema path.** Committed migrations live under
  `source/container-apps/web/platform/postgres/migrations/`. Never invent schema at startup.
- **Local / Aspire:** AppHost `AddEFMigrations` + `RunDatabaseUpdateOnStart` with **no wait
  edge** from web-server to the migration resource (both `WaitFor` and `WaitForCompletion`
  break restart or testing). On a fresh volume the app can briefly serve before migrate
  finishes; re-run on demand with the `ef-database-update` dashboard command. A **startup
  reader** waits until no migration is pending (`IPendingMigrationsProbe` /
  `EfPendingMigrationsProbe`, EF `GetPendingMigrationsAsync`) — not merely until its table exists,
  because a new column on an existing table fails the read too. A failing EF query logs Error
  inside EF before any catch runs, and a boot must log none.
- **Inspect data locally:** in Development the Postgres resource carries `WithRepl()`, so the
  dashboard offers an authenticated psql shell (terminal dock) on the running server.
- **Publish / deploy:** `PublishAsMigrationScript` / `PublishAsMigrationBundle`.
- **Tests:** ephemeral DBs call `Database.Migrate()` / `MigrateAsync()`. Do not reuse AppHost
  `WithDataVolume` state across runs.
- **Actors / outbox** are earned exceptions (Orleans grain-per-entity-ID over the same EF
  store for high-contention single-writer ids), not the default.
- **Job and schedule rows** are not `IAggregateRoot`. They live on the one `PostgresDbContext`.
  The in-process worker is the consumer. There is no second context and no broker. The rules
  are `tw-background-jobs`.
  why: task 728 (2027-01-01).

## Add an aggregate — walkthrough

Prerequisites: the `postgres` template flag is on (default).

### 1. Domain

Place `<name>-domain.cs` and its typed id (`<name>-id-ids.cs`, or `<name>-id-domain.cs` for a
domain-only id) under `web/features/<slice>/`. Follow
**The golden pattern** above. For a model-sourced aggregate, add `<plural>-model.cs` instead of
writing the structure and the mapping (**Model-sourced aggregate**); steps 1 and 2 then cover only
the hand-written partial. Application code never writes `Version` — it is store-owned.

### 2. Infrastructure mapping

Add `<name>-entity-type-configuration-infrastructure.cs` in the same slice:

| Concern | What to do |
|---------|------------|
| Table + schema | `ToTable("orders", "orders")` — schema-per-slice on the single host context |
| Key | `HasKey(e => e.Id)` |
| TypedId | `HasConversion(id => id.Value, v => OrderId.From(v))` |
| Concurrency | nothing — `AggregateDbContext` configures `Version` for every `IAggregateRoot` |

Do **not** call `.IsConcurrencyToken()` yourself on an aggregate mapping.

### 3. Host registration

On `PostgresDbContext`: add `public DbSet<Order> Orders => Set<Order>();`, keep
`base.OnModelCreating` and `ApplyConfigurationsFromAssembly`. Override
`OnConfigureConventions` (not sealed `ConfigureConventions`) for TypedId conventions.
Feature `*-infrastructure.cs` files compile into web-infrastructure — do not hand-register
each `IEntityTypeConfiguration`.

### 4. Application

Load → named mutation → `SaveChangesAsync`. Do **not** call `DomainInvariantsGuard`
yourself. Invalid state fails closed before SQL. Concurrent writers surface as
`DbUpdateConcurrencyException`.

### 5. Tests

| Layer | What |
|-------|------|
| Domain unit | Create/guards/mutations (`profile-tests.cs`) |
| Model mapping | Schema, TypedId, concurrency token (no live DB) |
| SaveChanges hook | Version bump, child→root (`foundation-infrastructure-tests`) |
| Postgres integration | `Database.Migrate`, round-trip, concurrent update on an ephemeral DB |

### 6. Store port vs direct DbContext

| Use | When |
|-----|------|
| Direct `PostgresDbContext` / `DbSet<T>` | Product aggregate owned by this host; Profile teaching path |
| Port (`IPrincipalStore`, …) | Multi-backend seam; in-memory + EF must share snapshot-on-get and CAS semantics |

Identity Principal, Credential, and SiteSettings do not implement `IAggregateRoot`
(**Which types are modelled**). The store owns optimistic concurrency
(`EntityVersion.Next` + `ConcurrencyConflictException`). Host mapping still sets
`.IsConcurrencyToken()` as a DB race belt, but `AggregateDbContext` does not auto-increment
`Version` for those types — that avoids a double-bump. FeedbackAttachment is the same Version
rule for a different reason: it is a non-root entity, and its configuration does not mark
`Version` as a concurrency token.

### 7. Schema evolution

Before `dev db init`, edit the model without adding migrations. Run `dev db init` once the
initial model is ready. After initialization, scaffold each model or mapping change with

```bash
dev db add-migration <NameYourChange>
```

That wraps `dotnet tool restore` plus:

```bash
dotnet ef migrations add <NameYourChange> \
  --project source/container-apps/web/projects/web-infrastructure/web-infrastructure.csproj \
  --startup-project source/container-apps/web/projects/web-server/web-server.csproj \
  --context PostgresDbContext \
  --output-dir ../../platform/postgres/migrations \
  --namespace TimeWarp.Architecture.Persistence.Migrations
```

Do not kebab-rename EF scaffold files. After initialization, removing a mapped entity requires a migration that
drops the unused tables — never an out-of-band DROP against `__EFMigrationsHistory`.

### Checklist

- [ ] TypedId + `Entity<TId>` + `IAggregateRoot` + private `Invariants`
- [ ] `IEntityTypeConfiguration` with schema and TypedId conversion (no `.IsConcurrencyToken()`)
- [ ] `DbSet<>` + configurations discovered from assembly
- [ ] Handler path: load → mutate → `SaveChangesAsync`
- [ ] Domain unit tests + mapping and/or Postgres tests
- [ ] Purpose/Design regions honest (TWA0004)

## Related skills and pointers

- `tw-feature-placement` — filename grammar and layer membership (`<name>[-<function>]-<layer>.cs`,
  the `domain` layer, registry)
- `tw-slice-isolation` — which slice an aggregate belongs to before placement
- `AggregateDbContext` Design region — SaveChanges invariants, Version convention, child→root
  resolution (`source/foundation/foundation-infrastructure/persistence/aggregate-db-context.cs`)
