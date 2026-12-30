# Ownership and deletion in generated aggregates

Decisions resolved 2026-12-30 and folded into the aggregate skill, the domain profile, and the generators. This file is the debate record. It is not a rule. The settled matrix in [task.md](../task.md) is unchanged. Where the specification below and the Resolution section disagree, the Resolution is what was folded in.

## Why this exists

Architecture generates structure and EF mappings from a Ramani class model that applies the `TimeWarpDomain` profile. The first cut generates one shape: a composition from an aggregate root or entity to a value-object part, stored with `OwnsMany`. Aggregation, a plain association, and composition of an entity are refused (`TWE021`). The matrix needs all four rows, a single owner for every persisted object except the logical application singleton, and delete behavior that the database and the change tracker both honor.

Out of scope: editing `timewarp-ramani` or `timewarp-financial`; changing the settled matrix; shipping a Tenant/Order product into the template; rendering a new Explorer panel inside `timewarp-dev-tools`.

## Objective gaps (not votes)

These are fixed by the design below. A ballot does not keep them optional.

- EF Core 11 `CascadeDeleteConvention` sets `DeleteBehavior.Cascade` on a required FK and `ClientSetNull` on an optional FK (`Microsoft.EntityFrameworkCore.xml`, `CascadeDeleteConvention`, package 11.0.1). An association or aggregation that omits `OnDelete` either deletes the dependent or nulls the FK. Every generated non-owned FK calls `OnDelete` explicitly.
- A typed-id attribute is not an association. `OwnerPrincipalId` on `FeedbackItem` has no FK in `20261223154415_Initial.cs`. The generator must not invent one.
- Ramani already rejects a composition whose part-to-whole upper bound is above 1, and a type that is the part of two compositions (`CM002`, `definition-validator.cs` in Ramani). This design does not weaken that.
- Owned value objects already cascade because they are EF owned types. The snapshot for activity has `WithOwner().HasForeignKey("FeedbackItemId")` and the initial migration uses `ReferentialAction.Cascade`. That row of the matrix stays.

## Evidence

Paths are relative to this Architecture worktree unless noted.

| Source | What it shows |
|---|---|
| `source/analyzers/timewarp-architecture-analyzers/generators/domain-model-reader.cs` `MapComposition` | Accepts only `ClassModelAssociationKind.Composite`, entity or aggregate whole, value-object part, navigable whole, non-navigable part, many-valued whole role. Anything else adds `TWE021` and the model is dropped. |
| `tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs` `Aggregation_Should_ReportTwe021` | Replacing `.Composition` with `.Aggregation` reports `TWE021` "not a composition". A plain association hits the same guard. |
| `source/analyzers/.../entity-type-configuration-emitter.cs` | `RowForeignKey` emits `OnDelete(DeleteBehavior.<tag>)`. `OwnsMany` does not call `OnDelete`. |
| `source/container-apps/web/platform/domain-model/domain-profile-model.cs` | `DeleteBehavior` is `Cascade`, `Restrict`, `NoAction`. `Owned` is table, field, and navigation read. `RowForeignKey` is a row stereotype, not an association. |
| `source/container-apps/web/features/feedback/feedback-items-model.cs` | `FeedbackItem` composes `FeedbackActivity`. `OwnerPrincipalId` is a `PrincipalId` attribute with no line. |
| `feedback-attachment-entity-type-configuration-infrastructure.cs` | Hand-written optional `FeedbackItemId` with `OnDelete(Cascade)`. Unlinked attachments are allowed. |
| Ramani `uml/association.cs` Design | For `Shared` and `Composite`, end 1 is the whole and end 2 is the part. A plain association has no whole. |
| Ramani `uml/aggregation-kind.cs` | `Shared`: "the part may be shared." Ramani does not count aggregation owners. |
| Ramani `object-model-validator.cs` `OM008` | Composition instances have one owner and no ownership cycle. Aggregation is not an owner there. |
| Ramani has no delete member and no application-singleton metaclass | Confirmed in the class-model types. Delete policy and the singleton are Architecture's. |
| Financial `task-016-.../financial-models/books-model.cs` | The validation example. Not edited. Edges are copied in the specification below. |

Historical Bold/twe-suite context is in the first draft of this file: both diamonds contributed owned elements, unlink restored orphaning links, and cascade metadata was independent. Those runtimes are not available here. The matrix is the replacement.

## Ramani contract (Architecture's reading)

Documented here so a later fold-in can put it in the aggregate skill. Ramani is not changed.

| Ramani fact | Architecture reading |
|---|---|
| `Composition(...)` builds `AggregationKind.Composite`. End 1 is the whole. | Exclusive lifetime owner. The whole argument is the owner type. |
| `Aggregation(...)` builds `AggregationKind.Shared`. End 1 is the whole. | Organizational owner. "May be shared" means the part can move to another whole of that same association. It does not mean two owners at once, and it does not mean a null owner. |
| `Association(...)` builds `AggregationKind.None`. Neither end is a whole. End order is only source order. | No ownership. The FK sits on the end whose multiplicity is the reference (the many side, or the optional side). |
| Part-to-whole end of a composition has upper bound ≤ 1 (`CM002`). | Kept. A composition cannot be many-to-many. |
| A type is the part of at most one composition (`CM002`). | Kept, and extended: a type also has at most one aggregation, and not both a composition and an aggregation, except the recursive-parent case in Q3. |
| `OM008` checks composite instance owners and cycles at object-model `Build()`. | Persistence checks the same ideas on rows. Ramani does not see SQL. |
| Attribute `TypeName` is an opaque string. | A `CustomerId` property with no association is a scalar. No FK, no delete policy. |
| `RecordEmission.Off` emits no records. | This generator owns the CLR types and the EF mapping. |
| No `OnDelete`, no reparent operation, no singleton stereotype. | Supplied by the domain profile and this generator. |

Navigability follows the books model and the current owned collections: the whole end of an ownership association is navigable, the part end is `NonNavigable()`. A navigable part end would be a back-reference the Financial design explicitly avoids ("Reverse navigation would give the value an owner reference").

## Proposal the ballots vote on

The first option in each question is the author lean. The specification sections after the questions are that lean written out. A reviewer who rejects a lean should say which specification section falls with it.

| ID | Question | Options |
|---|---|---|
| Q1 | How is the owner end identified? | **Infer it from Ramani ends.** `Shared` and `Composite`: end 1 is the only owner. `None`: no owner. Diagnose two owners, a swapped whole, and a navigable part end. Do not add a redundant owner role. The other option is an explicit owner stereotype on every ownership end, which repeats what `Composition` and `Aggregation` already say. |
| Q2 | How are root and owner identities represented? | **A logical singleton, not a row.** «ApplicationRoot» on a class means the singleton owns it and there is no owner FK. Every other persistent class reaches one by ownership edges. Child identity is a required typed id of its owner (`TenantId`). The other option is a persisted singleton row and a real FK, which needs a seed and protects a constant. |
| Q3 | Where are cycles rejected? | **Static type graph, plus a transactional ancestry check when a type owns itself.** A plain self-link is not ownership (`JournalEntry.Reverses`). A required self-owner is rejected. An optional self-owner is a tree parent and needs exactly one other required owner for the roots. Multi-hop ownership cycles that never reach an application root are rejected. Concurrent moves lock the ancestor chain and roll back on a cycle. The other option bans recursive ownership types and cannot represent a tree. |
| Q4 | Which overrides are safe? | **A «Delete» tag may only repeat the matrix or, on a plain association, switch `NoAction` to `Restrict`.** Cascade, `SetNull`, and `ClientSetNull` are rejected off a composition. `NoAction` is rejected on an aggregation so a later deferrable constraint cannot outrun `Restrict`. Provenance is `Default` or `Explicit`. The other option forbids every tag and leaves legacy FKs unrepresentable. |
| Q5 | How do domain and EF outputs agree? | **One resolved relationship list on the domain model.** Both emitters read it and do not re-read Ramani. Goldens pin the text. The other option is two interpreters kept honest by tests, which drift between goldens. |
| Q6 | How do existing models migrate? | **Inventory first, enforce when a model opts in.** A model that contains only today's value-object compositions stays on `TWE021` for other association kinds and is not required to wear «ApplicationRoot». A model that uses aggregation, a plain association, entity composition, or «ApplicationRoot» is strict and must satisfy the graph. New required owner columns, when a later change adds them, are added nullable, backfilled, checked, then constrained. The other option fails every current root on the next build. |
| Q7 | What should Explorer consume? | **A descriptor computed from that same resolved list:** ancestry to the application root, effective delete behavior, and origin (`Default`, `Explicit`, `Legacy`). Explorer does not take a Ramani dependency and does not re-derive policy. The other option is shared Ramani metadata, which pulls a compile-only package into the diagram host and still has no delete or singleton to show. |

## Specification

### Opt-in

Strict ownership applies to a `TimeWarpDomain` model that contains any of: an `Aggregation`, an `Association`, a `Composition` whose part is not a «ValueObject», or an «ApplicationRoot». Any other model keeps the first cut, including `TWE021` for aggregation and plain associations. Value-object compositions keep today's `OwnsMany` mapping in both modes.

`TWE021` stays the "this shape is not generated" diagnostic. `TWE022` is the ownership-graph diagnostic (next free id; `AnalyzerReleases.Unshipped.md` stops at `TWE021`). A strict model can still raise `TWE021` for generalization, Pre/Post, and the other first-cut refusals.

### Owner and root (Q1, Q2)

- Owner of a `Composite` or `Shared` link: the type on end 1.
- A persistent class («AggregateRoot», «Entity», «Row», «ValueObject») with no incoming ownership edge is an application root only when it carries «ApplicationRoot», or when the model is not strict (legacy implicit root).
- The singleton is not a table and not a CLR type. `SiteSettings` is a stored configuration singleton with its own id. It is not this singleton.
- Customer in the example is not an application root. Tenant is. Customer's owner is Tenant, by aggregation. Order's reference to Customer is not that path.

### Cycles, self-links, moves (Q3)

Type graph, ownership edges only:

| Shape | Result |
|---|---|
| No owner, strict model, no «ApplicationRoot» | `TWE022` missing owner. Unreachable if some other class's only path ends there. |
| Two incoming ownership edges, neither is a same-type parent link | `TWE022` ambiguous owner. Names both wholes. |
| A → B → A, and neither is an application root | `TWE022` multi-hop cycle. |
| T owns T with part-to-whole multiplicity `1` | `TWE022` required self-owner. A finite population would cycle. |
| T owns T with part-to-whole `0..1`, and exactly one other required ownership edge | Allowed. Effective owner is the parent when the parent id is set, otherwise that other owner. The other FK is non-null. The parent FK is nullable. |
| T owns T with `0..1` and no other owner | `TWE022`. Roots would be orphans. |
| Plain association from T to T | Allowed. Not an ownership edge. `JournalEntry.Reverses` / `ReversedBy` is this shape. An instance cycle is a domain invariant, not `TWE022`. |
| Whole end is a «ValueObject», or the part end is the aggregate and the whole end is the entity | `TWE022` reversed roles. |
| Ownership part end is navigable | `TWE022` reversed roles. Message names `NonNavigable()`. |
| Part-to-whole upper bound above 1 on a composition | Left to Ramani `CM002`. |

Data-dependent cycles are instance state, so the generator cannot see them. The generated move operation for an aggregation, and the hand-written body of a recursive reparent, run in one database transaction:

1. Lock the moved row and the prospective ancestor chain with `SELECT … FOR UPDATE`, ordered by id, so two concurrent moves cannot each miss the other's write.
2. Walk parent ids in memory from the new parent. Reject when the walk meets the moved row.
3. On rejection, throw before `SaveChanges`. The transaction rolls back. Both FK columns keep their old values.
4. On success, assign the new non-null owner id. Never assign null. Never update one end in an earlier transaction.

A failed concurrent move is the case where each transaction would parent A under B and B under A. The lock order makes one wait; that one then observes the cycle and rolls back.

### Delete policy and overrides (Q4)

Provenance is `Default` when the tag is absent and `Explicit` when the tag repeats an allowed value.

| Link | Allowed `OnDelete` | Rejected |
|---|---|---|
| Composition, value object or entity | absent or `Cascade` | `Restrict`, `NoAction`, `SetNull` |
| Aggregation | absent or `Restrict` | `Cascade`, `NoAction`, `SetNull` |
| Plain association | absent or `NoAction`; explicit `Restrict` is allowed | `Cascade`, `SetNull` |
| Typed id, no line | no tag and no FK | any «Delete», any invented FK |
| «RowForeignKey» with no association | the existing three tags, origin `Legacy` | a second policy that names a different behavior for the same principal |

`SetNull` and `ClientSetNull` are never emitted. They clear a reference or an owner.

`NoAction` on an aggregation is rejected even though a non-deferrable PostgreSQL FK often matches `Restrict`. PostgreSQL checks `NO ACTION` at constraint time and allows that check to be deferred; `RESTRICT` is not deferrable. The matrix names `Restrict`. An explicit tag that would let a later `DEFERRABLE` constraint delete the owner before the children is not an allowed override.

A «RowForeignKey» does not become an ownership edge. `ProfileAvatar` cascades from `Profile` by that stereotype today. Inventory records it as `Legacy`. If a later model also draws an association between those types, the behaviors must match or the model raises `TWE022`.

### One resolved list (Q5)

The reader produces `DomainRelationship` values. Fields: kind (`Composition`, `Aggregation`, `Association`), whole type, part type, both roles, both multiplicities, both navigability flags, whether the FK is required, `DeleteBehavior`, provenance, and for a composition whether the part is a value object. The domain emitter and the EF emitter take only this list. Goldens and a generator test that fails when the two outputs name different behaviors are the check.

### Generated shape, example

The example is a generator fixture, not a template feature. Tenant is «ApplicationRoot» and an aggregate. Tenant aggregates Orders and Customers (`0..*` / `1`, part end non-navigable). Order composes Line as an «Entity» with its own id (`0..*` / `1`, part end non-navigable). Order references Customer (`*` / `1`, Customer end non-navigable). No typed id stands in for any of those lines.

Separate aggregate boundaries: an aggregation is not `OwnsMany`. Order and Customer are each `IAggregateRoot`. Line is an entity, not a root, and its invariants run with Order. The generator does not invent operation bodies. It emits the structural members below. `AddLine`, `RemoveLine`, and `MoveTo` are plain operations the model declares; the partial bodies stay hand-written. `RemoveLine` deletes the entity. `MoveTo` assigns a non-null `TenantId` inside the transaction above. There is no `Line.MoveTo`. A public setter for an owner id is not emitted.

Domain structure the emitters write:

```csharp
sealed partial class Tenant : Entity<TenantId>, IAggregateRoot
{
  public string Name { get; private set; }
}

sealed partial class Customer : Entity<CustomerId>, IAggregateRoot
{
  public TenantId TenantId { get; private set; }
}

sealed partial class Order : Entity<OrderId>, IAggregateRoot
{
  public TenantId TenantId { get; private set; }
  public CustomerId CustomerId { get; private set; }
  public IReadOnlyList<Line> Lines { get; }
  public partial void AddLine(LineId id, string sku);
  public partial void RemoveLine(LineId id);
  public partial void MoveTo(TenantId tenantId);
}

sealed partial class Line : Entity<LineId>
{
  public OrderId OrderId { get; private set; }
  public string Sku { get; private set; }
}
```

Tenant exposes no `IReadOnlyList<Order>`. The collection would pull another aggregate into Tenant's consistency boundary. The whole-end role is stored on the relationship for Explorer and is not a navigation property on the root. A value-object composition still emits the owned collection on the whole, as Role's grants do today.

EF, each policy coming from the resolved list:

```csharp
builder.HasOne<Tenant>().WithMany()
  .HasForeignKey(order => order.TenantId).IsRequired()
  .OnDelete(DeleteBehavior.Restrict);

builder.HasOne<Customer>().WithMany()
  .HasForeignKey(order => order.CustomerId).IsRequired()
  .OnDelete(DeleteBehavior.NoAction);

builder.HasMany(order => order.Lines).WithOne()
  .HasForeignKey(line => line.OrderId).IsRequired()
  .OnDelete(DeleteBehavior.Cascade);
```

A value-object composition stays `OwnsMany` / `WithOwner` and does not call `OnDelete`. EF's ownership convention cascades. Provenance for that cascade is `Default`.

PostgreSQL DDL the mapping is expected to scaffold (names follow the current quoted-column migrations):

```sql
-- aggregation, policy Default Restrict
"TenantId" uuid NOT NULL,
CONSTRAINT "FK_orders_tenants_TenantId"
  FOREIGN KEY ("TenantId") REFERENCES tenants.tenants ("Id") ON DELETE RESTRICT

-- association, policy Default NoAction
"CustomerId" uuid NOT NULL,
CONSTRAINT "FK_orders_customers_CustomerId"
  FOREIGN KEY ("CustomerId") REFERENCES customers.customers ("Id") ON DELETE NO ACTION

-- entity composition, policy Default Cascade
CREATE TABLE orders.lines (
  "Id" uuid NOT NULL,
  "OrderId" uuid NOT NULL,
  "Sku" text NOT NULL,
  CONSTRAINT "PK_lines" PRIMARY KEY ("Id"),
  CONSTRAINT "FK_lines_orders_OrderId"
    FOREIGN KEY ("OrderId") REFERENCES orders.orders ("Id") ON DELETE CASCADE
);
```

A value-object line keeps today's owned table: the primary key includes `"OrderId"`, and the FK is `ON DELETE CASCADE`. Reparenting that row is an identity change, which EF models as delete plus insert. The domain API does not expose it.

Direct SQL can still `UPDATE` an entity line's `"OrderId"`. The generator does not emit a trigger in this cut. The domain guarantee is the private setter and the absence of a move operation. Tests record that bypass rather than pretending the database forbids it. Aggregation nulling is forbidden by `NOT NULL` even in direct SQL. Deleting a tenant that still has orders is forbidden by `ON DELETE RESTRICT` even in direct SQL.

Status is not deletion. An `Archived` or `Reversed` column changes no FK. Tests that delete must assert the row count, not a status value. Financial's `EntryState.Reversed` and `Account.Archived` stay status fields.

### Tests the fold-in adds

Generator tests, no database: the example model generates the members and the three `OnDelete` calls; each rejected model raises `TWE022` with the message fragment in the diagnostics section; a legacy Role-shaped model still generates and does not raise `TWE022`; a «Delete» of `Cascade` on the customer association raises `TWE022`; `OwnerPrincipalId` with no line generates no FK.

Database tests, one ephemeral PostgreSQL, one context. Assert surviving rows, the FK column values, and that a thrown save leaves the transaction rolled back.

| Case | Setup | Expect |
|---|---|---|
| Parent delete, loaded | Track tenant, order, line. Delete tenant. | `DbUpdateException`. Tenant, order, and line rows remain. `TenantId` unchanged. |
| Parent delete, unloaded | Delete tenant with `ExecuteDelete` while an order row exists. | Database rejects. Order row remains. |
| Child removal | `RemoveLine` on a tracked order, save. | That line row is gone. Order row remains. |
| Reverse delete | Delete a customer that an order references, tracked and by `ExecuteDelete`. | Both reject. Customer row remains. Order's `CustomerId` unchanged. |
| Forbidden reparent | Domain: no API. Direct SQL: `UPDATE` line `"OrderId"`. | SQL succeeds. The test names this as outside the domain guarantee. |
| Atomic move | `MoveTo` another tenant, one transaction. | `TenantId` is the new id. One row version. No null written. |
| Failed move | New tenant id does not exist, or the ancestry check throws. | Old `TenantId`. Transaction rolled back. |
| Optional tracked association | A second fixture whose customer FK is `0..1`, explicit `NoAction`, order tracked, customer deleted. | `CustomerId` is not nulled in the tracker. Save fails. Row keeps the old id. |
| Optional tracked, convention | Same fixture without `OnDelete`, so EF uses `ClientSetNull`. | The tracker nulls `CustomerId` and the save would succeed. This fixture exists to show the bug the generator must not emit. It is not a product mapping. |
| Restrict vs NoAction constraints | Read `pg_constraint.confdeltype` for the two FKs. | Aggregation is `r`, association is `a`. |
| Same outcome | Delete a referenced principal under each FK, non-deferrable. | Both reject. Dependent row and FK value survive. |
| Status | Set a status column, save. | Row count unchanged. |

`ExecuteDelete` and direct SQL never go through the tracker, so those cases assert the constraint rather than tracker cascade. Loaded cases assert both.

### Restrict and NoAction

On a non-deferrable PostgreSQL FK the two actions both raise if a referencing row exists at the end of the statement. EF Npgsql emits non-deferrable constraints unless asked. The outcomes of "delete the principal, leave the dependent" therefore match. The catalogs do not: `ON DELETE RESTRICT` is `confdeltype = r`, `ON DELETE NO ACTION` is `a`.

They stop matching if the constraint is `DEFERRABLE INITIALLY DEFERRED`. `NO ACTION` then waits until commit, so a transaction may delete the owner and the children in either statement order. `RESTRICT` cannot be deferred, so the owner delete fails while a child row still exists. Aggregation stays `Restrict` for that reason (Q4).

The tracker is the other split, and it is independent of the catalog. `ClientSetNull` (EF's optional-FK convention) nulls a tracked dependent's FK before the database sees the delete, so the constraint never fires and the reference is gone. `Restrict` and `NoAction` leave the tracked FK alone. Ownership FKs are required, so they cannot be nulled, and they still call `OnDelete(Restrict)` so the required-FK convention does not turn them into `Cascade`. Optional associations call `OnDelete(NoAction)` so the optional-FK convention does not turn them into `ClientSetNull`.

### Migration, inventory, backfill (Q6)

Inventory classifies every persistent class of every current `TimeWarpDomain` model. It does not alter schema.

| Class | Origin to record |
|---|---|
| `Role`, `Profile`, `FeedbackItem`, `AgentHumanLink` | `Legacy` application root. Value-object parts are compositions, policy `Default` cascade. |
| `PermissionGrant`, `AgentScopeGrant`, `FeedbackActivity` | Composition, path ends at a legacy root. |
| `ProfileAvatar` | `Legacy` `RowForeignKey` cascade. Not an association. |
| `FeedbackAttachment` | No owner edge. Optional `FeedbackItemId` plus a hand-written cascade, which the matrix does not infer. `OwnerPrincipalId` is a scalar. |
| `FeedbackAttachmentBytes`, ledger rows, `ProtectedSecret`, principal-role rows, scope-grant rows | No owner edge. Legacy roots or legacy rows. Scalars are not owners. |
| `Principal`, `Credential`, `SiteSettings` | Non-root entities, no generated FK. Legacy. |

No current model opts in, so the build stays green and no owner column is added.

When a later change adds a required owner FK to a table that already has rows:

1. Migration adds the column nullable and without an FK.
2. Backfill sets it from a stated query. The down migration of this step drops the column.
3. A check fails the deploy while any row is null, the id is missing in the owner table, or a recursive parent walk loops.
4. A second migration sets `NOT NULL` and the FK with the resolved `ON DELETE`. Its down migration drops the FK and the `NOT NULL` and keeps the column and the values.

Conflicting hand-written `OnDelete` against a resolved relationship is `TWE022` at build time, before a migration is written. The feedback attachment cascade is not rewritten on this task. Revisit when the feedback model states an association: unlinked attachments mean the honest line is an optional association, and the cascade goes away in that change.

### Financial validation

Source, read only: `timewarp-financial/task-016-mission-1-model-freeze-glossary-and-ramani-domain/source/container-apps/web/financial-models/books-model.cs`. The model applies no domain profile and has no aggregation. Classifying its edges with this specification:

| Edge | Matrix row | Policy | Owner path |
|---|---|---|---|
| `LegalEntity` ◆ `ChartOfAccounts` (114) | Composition | Cascade | Part → `LegalEntity` |
| `ChartOfAccounts` ◆ `Account` (115) | Composition | Cascade | Part → chart → `LegalEntity` |
| `PostingRule` ◆ `PostingRuleLine` (118) | Composition | Cascade | Part → `PostingRule` |
| `JournalEntry` ◆ `JournalLine` (120) | Composition | Cascade | Part → `JournalEntry` |
| `BankAccount` ◆ `BankStatementLine` (129) | Composition | Cascade | Part → `BankAccount` |
| `BankStatementLine` ◆ `ReconciliationMatch` (130) | Composition | Cascade | Part → line → `BankAccount` |
| `FiscalPeriod` — `LegalEntity` (116) | Association | NoAction | Not an owner |
| `JournalEntry.Reverses` (117) | Association, self-link | NoAction | Not a cycle |
| `JournalEntry` — `FiscalPeriod` (119) | Association | NoAction | Not an owner |
| `JournalLine` — `Account` (121) | Association | NoAction | Account's owner stays the chart |
| `JournalLine` — `FxRate` (122) | Association | NoAction | `FxRate` has no owner |
| `ReaEvent` — `SourceDocument` (123) and `JournalEntry` — `SourceDocument` (124) | Two associations | NoAction | Not two owners. The document is unowned. The invariant that it is attached is not ownership. |
| `ReaEvent` — `LegalEntity`, `PostingRule`, `JournalEntry` (125–127) | Associations | NoAction | Not owners |
| `BankAccount` — `Account` (128) | Association | NoAction | Not a second owner of `BankAccount` |
| `ReconciliationMatch` — `JournalLine` (131) | Association | NoAction | Not an owner |

If this model opted in and `LegalEntity` were the only «ApplicationRoot», `TWE022` would name missing owners: `FiscalPeriod`, `FxRate`, `SourceDocument`, `JournalEntry`, `ReaEvent`, `PostingRule`, `BankAccount`. Their parts would then be unreachable only because those roots are unowned. Nothing here is an ownership cycle. Cardinality on `JournalLine.Account` does not move Account's owner off the chart. That is the example's Customer rule: a reference does not own, and the target keeps its own path.

The mapping onto the teaching example: `JournalEntry` ◆ `JournalLine` is Order ◆ Line. `JournalLine` — `Account` is Order — Customer. Account's path through the chart to the legal entity is Customer's path. The missing piece, Tenant ◇ Order, is not in the file. `LegalEntity` aggregating `JournalEntry`, `FiscalPeriod`, `BankAccount`, `PostingRule`, and `ReaEvent` would be that piece. `FxRate` and `SourceDocument` still need their own aggregation or «ApplicationRoot». This walk does not mark them.

### Explorer

`OwnershipAncestry` is a readonly record produced with the resolved list: type name, kind (`ApplicationRoot`, `Composition`, `Aggregation`, `Unreachable`), immediate owner type, the owner chain up to the application root, delete behavior, provenance, and the role name. Non-owning associations are a second list, `ReferenceLink`, with the same policy and provenance fields. Scalars are names with no policy.

For the example, Explorer shows:

| Type | Kind | Ancestors | Policy | Origin |
|---|---|---|---|---|
| Tenant | ApplicationRoot | — | — | Explicit |
| Order | Aggregation | Tenant | Restrict | Default |
| Customer | Aggregation | Tenant | Restrict | Default |
| Line | Composition | Order → Tenant | Cascade | Default |
| Order → Customer | Reference | — | NoAction | Default |

For books, with no mark, every unowned class is `Unreachable` and origin `Legacy`, and each composition shows its chain stopping before an application root. That is the picture Q7 asks for. A diagram panel that draws it inside Repo Explorer is a `timewarp-dev-tools` change and is a deferral candidate, not a second Architecture task.

## Diagnostics (expected fragments)

| Model fact | Id | Fragment |
|---|---|---|
| Strict, `FiscalPeriod` unowned and unmarked | TWE022 | has no owner and is not «ApplicationRoot» |
| `Account` owned by chart and by legal entity | TWE022 | has owners |
| A → B → A | TWE022 | does not reach an application root |
| Category composes itself `1` | TWE022 | required parent |
| Ownership part end navigable | TWE022 | NonNavigable |
| Association tagged Cascade | TWE022 | cannot cascade |
| «Delete» on a typed id with no line | TWE022 | has no association |
| `RowForeignKey` Cascade plus an aggregation between the same types | TWE022 | disagrees |
| Legacy model, `.Aggregation` | TWE021 | not a composition |

## Ballot template

Append a sidecar `rfc/<reviewer>-ballot.md`. Do not edit this file's specification in the ballot. The tally copies ballots here verbatim.

```markdown
### <agent/model name> — <date>
**Overall:** <one line>
**Decision Q1 (owner end):** <choice> — <why>
**Decision Q2 (root identity):** <choice> — <why>
**Decision Q3 (cycles):** <choice> — <why>
**Decision Q4 (overrides):** <choice> — <why>
**Decision Q5 (one model):** <choice> — <why>
**Decision Q6 (migration):** <choice> — <why>
**Decision Q7 (Explorer):** <choice> — <why>
**Anything the author missed:** <…>
```

Choices are the author lean or a named alternative. A third option is welcome. Cite a file when the reason is a fact.

## Reviewer opinions

The three ballots are copied verbatim from the sidecars. They were not rewritten.

### Persistence reviewer — 2026-12-30
**Overall:** Accept the leans except Q4, which must emit `ClientNoAction` for an optional association; the loaded `Restrict` case throws `InvalidOperationException`, not `DbUpdateException`.
**Decision Q1 (owner end):** Infer it from Ramani ends — why: `association.cs` Design says "End1 is the whole when AggregationKind is Shared or Composite. End2 is the part. A plain association has no whole." `aggregation-kind.cs` says Shared's first end is the whole. An owner stereotype would repeat `Composition` and `Aggregation`. `MapComposition` in `domain-model-reader.cs` already treats end 1 as the whole and drops anything that is not a composite value-object collection (`TWE021`).
**Decision Q2 (root identity):** A logical singleton, not a row — why: an «ApplicationRoot» mark plus no owner FK matches "exactly one effective owner" without a seed row or a constant to protect. Many `Tenant` rows can still exist; the singleton owns the type. `SiteSettings` stays a stored entity, as the inventory says, and is not this singleton (`site-settings-model.cs` applies «Entity», not a root).
**Decision Q3 (cycles):** Static type graph, plus a transactional ancestry check for a self-owner — why: banning recursive ownership cannot represent a tree, and a required self-FK cannot be populated without a cycle. The check has to be specified more tightly than the current four steps (see below). Plain self-links stay non-ownership: `books-model.cs` line 117 is `Association("JournalEntry", "Reverses", "0..1", "JournalEntry", "ReversedBy", "0..1")`.
**Decision Q4 (overrides):** Named alternative: keep the matrix tags, but emit `DeleteBehavior.ClientNoAction` for an optional association, `DeleteBehavior.NoAction` only for a required association, and `DeleteBehavior.Restrict` for aggregation. Do not allow `Restrict` on an optional association. — why: EF Core 11 does not leave a tracked optional FK alone under `NoAction` or `Restrict`. The Abstractions XML (`DeleteBehavior.NoAction` and `DeleteBehavior.Restrict`) says both "set foreign key values to null as appropriate" on tracked entities. `DeleteBehavior.ClientNoAction` is the value that "does not set foreign key values to null". The cascade-delete doc (learn.microsoft.com, 2025-10-30) agrees: for an optional relationship with dependents loaded, `NoAction` and `Restrict` null the FK and the save succeeds; `ClientNoAction` throws `DbUpdateException`. The RFC's optional tracked fixture would fail if it called `OnDelete(NoAction)`. `ClientNoAction` still stores PostgreSQL `NO ACTION` (`confdeltype = a`), because its schema impact is the database default and PostgreSQL's default is `NO ACTION`. Aggregation stays `Restrict`: a later `DEFERRABLE` constraint can postpone `NO ACTION` and cannot postpone `RESTRICT` (PostgreSQL DDL docs). That is the right reason to reject `NoAction` on an aggregation. `CascadeDeleteConvention` in the EF Core 11.0.1 XML does set `Cascade` on a required FK and `ClientSetNull` on an optional FK, so every generated non-owned FK must still call `OnDelete`.
**Decision Q5 (one model):** One resolved relationship list — why: two interpreters will drift, and the list is the only place that can record the EF enum actually emitted (`ClientNoAction` versus `NoAction`) separately from the matrix name. Goldens should pin `.OnDelete(DeleteBehavior.Restrict)` and, for a required association, `.OnDelete(DeleteBehavior.NoAction)`.
**Decision Q6 (migration):** Inventory first, enforce when a model opts in — why: every current `TimeWarpDomain` model is still the first cut. Product models have value-object `Composition` (roles, feedback items), `RowForeignKey` (profile avatar), or no association. None has `Aggregation`, a plain `Association`, an entity composition, or «ApplicationRoot», so strict mode does not fire and the build stays green. The backfill sequence is right only with the lock and single-migration rules below.
**Decision Q7 (Explorer):** A descriptor from that same resolved list — why: Ramani has no delete member and no singleton, so a Ramani dependency still cannot show policy or origin. `Legacy` versus `Default` versus `Explicit` has to come from the reader that already resolved the list.
**Anything the author missed:**
- Loaded required `Restrict` does not throw `DbUpdateException`. The same EF doc table says a required relationship with dependents loaded throws `InvalidOperationException` for `Restrict` and for `NoAction`. `DbUpdateException` is the unloaded / `ExecuteDelete` / direct-SQL outcome, and the loaded outcome of `ClientNoAction`. `Remove` also marks the principal `Deleted` in the tracker even when no command is sent, so "rows remain" has to be a database read, not `DbSet.Local`. There is often no EF transaction to roll back, because the exception is raised before commands.
- `DeleteBehavior.NoAction` does not scaffold the words `ON DELETE NO ACTION`. EF Core 11 `MigrationsSqlGenerator.ForeignKeyConstraint` appends `ON DELETE` only when `OnDelete != ReferentialAction.NoAction` (v11.0.1). PostgreSQL then stores the default, `confdeltype = a`. `Restrict` does emit `ON DELETE RESTRICT` (`r`). The sample DDL is catalog-equivalent, not the literal migration. `ClientSetNull` is also catalog `a`, so `confdeltype` cannot prove the tracker will not null an optional FK.
- "The many side" is not a safe FK rule. In Ramani the `0..*` multiplicity is the collection end. `books-model.cs` line 116 is `Association("FiscalPeriod", "Entity", "1", "LegalEntity", "Periods", "0..*")`, so the FK belongs on `FiscalPeriod`, the type of the `1` end, which is the EF dependent. Putting the column on the end whose upper bound is `*` would put it on `LegalEntity`. The Order example is consistent only if `*` / `1` means many orders to one customer and the column is on Order. Say that, and name the dependent type. Also unspecified: `JournalEntry.Reverses` / `ReversedBy` is `0..1` to `0..1` and both ends are navigable (line 117), so neither "many" nor "optional" picks a single column. `ReaEvent.Rule` (line 126) is navigable at both ends. The resolved list needs an explicit dependent end for those shapes.
- The move lock is not yet race-free. Collect the moved row and the new ancestor ids, lock that set with `SELECT … FOR UPDATE` in id order, then walk the parent ids returned by that locking read. A walk over tracked entities, or over ids read before the locks, misses a concurrent move of A under D and D under A. Hold the locks in the same `BeginTransaction` that `SaveChanges` joins; a lock that commits earlier does not cover the FK update. Reload after the lock. This protocol matters for a recursive parent. Locking the application-root row on every non-recursive `MoveTo` only serializes moves onto that root.
- The two-migration backfill has a live window. Migration 1 can add the nullable column and backfill. The null check, the existence check, the cycle walk, `SET NOT NULL`, and the FK have to be one later migration under a table lock, and that migration should repeat the backfill. PostgreSQL DDL is transactional, so a failure there rolls the whole second migration back. Between the two migrations the old app inserts nulls, and step 3 then fails the deploy on purpose. Do not serve across that gap. Down of the second migration dropping the FK and `NOT NULL` while keeping values is safe; down of the first then drops the column. EF applies downs in reverse, so the FK is gone before the drop. Inventory is build-time only, which is correct: no current model adds an owner column. Confirmed samples: `OwnerPrincipalId` is a `uuid` with no FK in `20261223154415_Initial.cs` (`feedback_items` has only `PK_feedback_items`); `feedback_activity` is `ReferentialAction.Cascade`; `feedback-attachment-entity-type-configuration-infrastructure.cs` calls `OnDelete(DeleteBehavior.Cascade)` on an optional `FeedbackItemId`.
- `domain-profile-model.cs` `DeleteBehavior` is only `Cascade`, `Restrict`, and `NoAction`. `ClientNoAction` should be an emitter choice for an optional matrix `NoAction`, not a new tag, and the resolved list should store that EF value. `SetNull` is already absent from the enum; rejecting it is right.
- Books classification matches the file. Compositions are lines 114, 115, 118, 120, 129, and 130. The associations are lines 116, 117, 119, and 121–128 and 131. There is no `Aggregation` and no profile. If only `LegalEntity` were «ApplicationRoot», the unowned types are `FiscalPeriod`, `FxRate`, `SourceDocument`, `JournalEntry`, `ReaEvent`, `PostingRule`, and `BankAccount`. `JournalLine` is not in that list because line 120 composes it. `Account.Archived` and `EntryState.Reversed` are attributes, not deletes.
- `OM008` in Ramani `object-model-validator.cs` counts composite owners only (`AggregationKind != Composite` is skipped) and reports a composition cycle. `CM002` in `definition-validator.cs` caps the part-to-whole upper bound at 1 and allows a type to be the part of only one composition. The "at most one aggregation, and not both" rule is Architecture's, not Ramani's. `AnalyzerReleases.Unshipped.md` stops at `TWE021`, so `TWE022` is free.

### Domain reviewer — 2026-12-30
**Overall:** Accept all seven leans; do not fold the specification until it stops violating the settled matrix on single effective ownership, acyclic paths, and separate aggregate boundaries.
**Decision Q1 (owner end):** Infer it from Ramani ends — `Association` records end 1 as the whole for `Shared` and `Composite`, and neither end as a whole for `None` (`uml/association.cs`, `uml/aggregation-kind.cs`, `ClassModelBuilder.Composition` / `Aggregation`). A second owner stereotype can diverge from that. The matrix, not Ramani, supplies exclusivity: CM002 and OM008 count composite owners only, and `AggregationKind.Shared` still says the part may be shared.
**Decision Q2 (root identity):** A logical singleton, not a row — the matrix’s exception is a logical application singleton, and a seeded row would be a fake entity that must never be deleted. `SiteSettings` stays a stored entity (`tw-aggregate-pattern`, site-settings model). «ApplicationRoot» marks types the singleton owns; it is not itself the singleton, and it must not combine with an incoming ownership edge.
**Decision Q3 (cycles):** Static type graph, plus a transactional ancestry check for a self-owner — a finite required self-owner cycles, `JournalEntry.Reverses` is not ownership (`books-model.cs` line 117), and banning recursive types cannot represent a tree. The recursive shape written under this option does not survive the matrix (missed, below).
**Decision Q4 (overrides):** A «Delete» tag may only repeat the matrix, or switch a plain association from `NoAction` to `Restrict` — `SetNull` / `ClientSetNull` drop a surviving reference, cascade off a composition gives an association a lifetime, and `NoAction` on an aggregation is the deferrable hole the matrix’s Restrict choice closes. `RowForeignKey` keeps the profile’s three behaviors as `Legacy` (`domain-profile-model.cs`), which matches “inventory separate mappings,” not a fifth ownership kind.
**Decision Q5 (one model):** One resolved relationship list — two interpreters will drift on exactly the policy the goldens are supposed to pin. The list must record the resolved CLR shape (collection, single reference, or id-only), not only raw navigability, or each emitter re-derives the aggregate boundary.
**Decision Q6 (migration):** Inventory first, enforce on opt-in — Role, Profile, and FeedbackItem are value-object compositions plus implicit roots; failing them on the next build punishes models the first cut still accepts. Backfill nullable, then constrain, is the right order. Do not infer an owner from `OwnerPrincipalId` or from `FeedbackAttachment`’s hand-written cascade.
**Decision Q7 (Explorer):** A descriptor from that same list — a second Ramani walk still has no delete behavior and no singleton, and it will disagree with the emitters. Drawing the panel in Repo Explorer is correctly a dev-tools deferral. Ancestry must show a tree’s parent edge and its root edge, not one flattened chain.
**Anything the author missed:**

The example API does match “separate aggregate consistency boundaries.” Tenant, Order, and Customer are roots; links across them are ids (`HasOne` / `WithMany()` with no collection); Line is an `Entity`, not a root, and only Order holds `Lines`. Fold that split. The navigability sentence does not match it. Ramani’s navigable end is a property on that end’s type; `NonNavigable()` on the part end means the part has no back-reference (`association-end.cs`, `association-end-builder.cs`). Today’s reader therefore requires a navigable whole end so the whole gets the collection (`domain-model-reader.cs`, `roles-model.cs`). Applying “whole navigable, part `NonNavigable`, navigable part means reversed roles” to every ownership link asks Tenant for `IReadOnlyList<Order>`, which the example correctly refuses. Composition inside one boundary: whole end navigable, part end not, and an entity part’s owner id is a foreign-key attribute, not a navigable end. Aggregation and any cross-root association: both ends non-navigable, id on the dependent only. `ReaEvent.Rule` leaves `PostingRule.Events` navigable (`books-model.cs` line 126); emitting that collection pulls another root into PostingRule. A composition part is «Entity» or «ValueObject», never «AggregateRoot». An aggregated value object has nothing to reassign. Do not expose `DbSet` for a composed entity. Child edits still have to bump the owning root’s `Version` (`tw-aggregate-pattern`, child-to-root). `Order.CustomerId` needs a hand-written same-owner invariant, the way `JournalEntry.OwnChart` walks `Period.Entity.Chart` rather than treating Account as Order’s customer.

The settled matrix is violated where the specification is softer than “exactly one effective owner” and “every ownership path is acyclic”:

- A non-self ownership end may be `0..1` or `0..*`. CM002 caps only a composition’s part-to-whole upper bound. An aggregation whose part-to-whole upper bound is above 1 is several owners through one association, which is Ramani’s “may be shared” and is not a second edge, so the ambiguous-owner check misses it. A sole owner’s part-to-whole multiplicity has to be `1`.
- The recursive exception stores two non-null owner FKs and calls one of them effective. That is two owners. The self-link’s kind is unnamed: composition forbids reparenting, so a movable parent must be aggregation. The ancestry walk does not require the new parent to share the other owner, so a node can sit under Tenant A while its parent sits under Tenant B. Prefer one owner at a time (parent when set, otherwise the root owner). Do not ban trees.
- “Cycles that never reach an application root” allows a cycle that includes an «ApplicationRoot». Follow owners and reject any repeat. A stereotyped root inside the loop has not reached the singleton. «ApplicationRoot» plus an incoming ownership edge is also two owners.
- Entity-composition reparenting is forbidden only by a private setter. Direct SQL can still move `Line.OrderId`, so persisted state can break exclusive lifetime. The checklist asks to record that bypass; the matrix’s “Forbid reparenting” is stronger. Value-object composition is actually forbidden, because the owner id is in the primary key. Say so, and do not treat the entity hole as the composition rule.

Financial policy rows are right where they follow the diamonds that are drawn: six compositions cascade, every `Association` is `NoAction` and is not an owner, `Reverses` is not a cycle, the two `SourceDocument` links are not two owners, the Attached invariant is not ownership, and `BankAccount.LedgerAccount` does not own `BankAccount` or `Account`. Two identifications are wrong. Account’s path is composition through the chart (`books-model.cs` lines 114–115), cascade and no separate root; Customer’s path is aggregation, Restrict, and its own root. “Account’s path is Customer’s path” swaps those diamonds. `JournalEntry` ◆ `JournalLine` is not Order ◆ Line: the books Design region says composition owns a value’s lifetime, and `JournalLine` has no id attribute, whereas the example Line is `Entity<LineId>`. `LegalEntity` ◆ `ChartOfAccounts` is `1` / `1`; the specification never shows that CLR shape. The plain-association FK sentence (“the end whose multiplicity is the many side”) points at the wrong Ramani end: in `JournalLine.Account` `1` / `Account.Postings` `0..*`, the `0..*` literal is on Account and the column is on JournalLine, which is what the Order.`CustomerId` example actually emits. For `ReaEvent.Documents` `0..*` / `SourceDocument.Event` `0..1`, the dependent is SourceDocument.

### Adversary — 2026-12-30
**Overall:** The matrix rows for association and for required aggregation are sound, and one shared relationship list is the right emitter input. The design still canonizes two matrix breaks: an entity composition the database can reparent, and a recursive move whose lock steps cannot both be deadlock-free and see the cycle. I reject Q3 and Q7 as written.

**Decision Q1 (owner end):** Author lean — infer the owner from end 1. `association.cs` says end 1 is the whole for `Shared` and `Composite`, and `Composition` / `Aggregation` pass that end as the `whole` parameter (`class-model-builder.cs`). A second owner stereotype can disagree with that parameter and adds nothing Ramani does not already store. The lean overclaims "diagnose a swapped whole": when both types are aggregates, a swapped `Aggregation(Order, …, Tenant, …)` is just end 1, and neither the value-object rule nor the "part is the aggregate" rule fires. Navigability does not save it (see below). Do not treat that diagnostic as coverage. Also reject, in the same check, a `Shared` part-to-whole upper bound above 1. `CM002` in `definition-validator.cs` runs only for `AggregationKind.Composite`, and `OM008` ignores `Shared`. One association whose part end is `0..*` is one edge, so the "two incoming edges" rule does not see many owners. Ramani's own line is "the part may be shared" (`aggregation-kind.cs`). The matrix reading (move, never two owners, never null) is Architecture's, and only an explicit upper-bound rejection makes end 1 "the only owner."

**Decision Q2 (root identity):** Author lean — a logical singleton, not a row. A persisted root row needs a seed and an FK on every root whose only job is to protect a constant. `SiteSettings` is already a stored singleton with its own id (`site-settings-entity-type-configuration-infrastructure.cs`); it is not this singleton, and a second row does not model it. The alternative also does not help `SourceDocument`. Wording to fix: "child identity is a required typed id of its owner" must not collapse the child's own id. The example correctly has both `OrderId` and `TenantId`. `ProfileAvatar` is the different case, a `RowForeignKey` whose key is the principal's id (`profiles-model.cs`).

**Decision Q3 (cycles):** The other option — reject recursive ownership in this cut. `books-model.cs` has no ownership tree. Account is composed by the chart (`Chart` multiplicity `1`, line 115). The only self-link is `JournalEntry.Reverses` / `ReversedBy`, a plain association (line 117), which the type graph should keep allowing. The four lock steps are not a safe ancestry check. They say to lock the prospective chain `ORDER BY id`, then walk parent ids already in memory, then claim the waiter observes the other transaction's cycle. Those do not hold together. If the walk takes `FOR UPDATE` as it reads parents, lock order is chain order, not id order: one move locks B then wants A, the other locks A then wants B, and PostgreSQL deadlocks before any ordered lock. If the walk does not lock, both transactions snapshot sibling parents, lock the stale id set in id order, and the in-memory walk never re-reads, so both commit and the cycle lands. "Observes the cycle" needs a re-read under the locks and a retry when the re-read names an id that was not locked. That protocol is not what is written. The allowed `0..1` self-owner also breaks "exactly one" owner: the other FK stays non-null, so a parented row has two ownership columns, and deleting the organizational owner is still `Restrict`. That is the ambiguous-owner case the type graph rejects for everyone else. Data-dependent cycles then do not arise. Aggregation `MoveTo` of an order onto another tenant is a single required FK, not an ancestor walk. A test that a same-type ownership edge is `TWE022` meets the cycle bar for this cut. Trees can return when the retryable lock is specified.

**Decision Q4 (overrides):** Author lean — a tag may repeat the matrix, or switch a plain association from `NoAction` to `Restrict`. Forbidding every tag loses. `DeleteBehavior` on the profile is already `Cascade`, `Restrict`, and `NoAction` (`domain-profile-model.cs`), and `ProfileAvatar` wears `RowForeignKey(..., Cascade)` (`profiles-model.cs`). `SetNull` and `ClientSetNull` are not in that enum; keeping them rejected is still right, because `CascadeDeleteConvention` in EF Core 11.0.1 sets `ClientSetNull` on an optional FK (`Microsoft.EntityFrameworkCore.xml`). `NoAction` on an aggregation is the one override that would let a later `DEFERRABLE` constraint delete the owner first; the matrix asked for `Restrict`. The provenance pair `Default` / `Explicit` does not survive the value-object row; that is Q7 and the miss below, not a reason to drop the override limits.

**Decision Q5 (one model):** Author lean — one resolved list, both emitters read it. Two interpreters lose. The reader is already the only parse (`MapComposition` in `domain-model-reader.cs`); the domain emitter and `entity-type-configuration-emitter.cs` must not each re-decide end 1, requiredness, and delete behavior. Goldens that can drift from each other are the failure mode the alternative chooses. The list is not sufficient by itself: an owned value object has no place to record a convention the EF builder cannot emit, and an unowned class has no row at all. Those are extra records beside the list, not a second Ramani walk.

**Decision Q6 (migration):** Author lean — inventory first, strict only when a model opts in. Failing every current root on the next build loses. The mark would be a lie on `SiteSettings`, `Principal`, and `Credential`, which the inventory correctly calls non-roots with no generated FK, and it would still not give `FeedbackAttachment` an owner. Each file is its own model (`ClassModel.Named` in `feedback-items-model.cs` and `feedback-attachments-model.cs`; the reader keeps one chain per containing type). `FeedbackItemId` on the attachment is a scalar precisely because the item is not a classifier of that model (the attachment Design region, and Ramani `CM009`). "Revisit when the feedback model states an association" cannot happen inside either file. Opt-in is the honest delay. It is not free: a non-strict model has implicit roots, so the matrix is false until someone opts in, and the first `Association` or entity `Composition` in a file makes every sibling class `TWE022` at once. The inventory should name that cliff per file. Do not leave "legacy" as a third kind of root that Explorer shows and the matrix forbids with no revisit condition.

**Decision Q7 (Explorer):** Third option — a generated ownership document, not "the same resolved list," and not a Ramani reference. The relationship fields in Q5 are edges. `Tenant` as `ApplicationRoot`, a legacy `Role`, and books classes with no incoming edge are not edges. Q4 provenance is only `Default` or `Explicit`, but the Explorer table adds `Legacy`, and the value-object cascade is neither a tag nor an emitted `OnDelete`. A document that is one record per persistent class plus the reference list can carry `ApplicationRoot`, `Unreachable`, `Legacy`, and `Convention`. Explorer reads that document and does not re-derive policy. The Ramani alternative loses: `aggregation-kind.cs` and `association.cs` have no delete behavior and no singleton metaclass, and the diagram host would take a compile-only package to learn less than the document already has. Drawing the panel in Repo Explorer stays a dev-tools deferral.

**Anything the author missed:** The strongest failure is that exclusive lifetime ownership of an entity is a private setter, and the acceptance test records the database refuting it. The proposed lines table has `PRIMARY KEY ("Id")` and `ON DELETE CASCADE` on `"OrderId"`. `UPDATE` of `"OrderId"` succeeds. The matrix says composition forbids reparenting. The "Forbidden reparent" case expects that success and calls it outside the domain guarantee, so the suite will protect the hole. A value-object line does not have this hole: `HasKey` in `entity-type-configuration-emitter.cs` includes the owner id, and the RFC says a reparent is an identity change. The stronger object gets the weaker constraint. `NOT NULL` plus `ON DELETE` does not stop an update of the FK. Either emit a trigger in a named later cut, or stop saying the database forbids composition reparent. Do not make "SQL succeeds" the passing assertion without a failing assertion that the domain API has no such operation.

The same direct-SQL gap eats the aggregation claim "nulling is forbidden by `NOT NULL`." That is true only when the part-to-whole multiplicity is required. A non-recursive `Shared` end of `0..1` is a nullable owner. The spec never rejects it. `ON DELETE RESTRICT` does not stop `SET owner_id = NULL`.

Implicit legacy roots are a second matrix exception with no end date. `MapComposition` today drops anything that is not a value-object composition (`TWE021`, "not a composition"). After this design, the same unmarked `Role` is a root if the model stays on the first cut. `TWE021` means "shape not generated" and drops the model (`DomainModelUnsupportedDiagnosticDescriptor`: generated whole or not at all). `TWE022` means "graph is wrong" and is specified as the next id after `TWE021` in `AnalyzerReleases.Unshipped.md`, which is free, but the split is unstable: a strict model that still has a generalization raises `TWE021` and may never reach the ownership diagnostics if the first-cut filter returns first. A legacy `.Aggregation` and a strict `.Aggregation` are the same Ramani edge and different ids. Say that association kinds are not `TWE021` once the model is strict, and that `TWE022` is reported even when another first-cut refusal also fires.

Aggregation navigability is specified twice and implemented as neither. Books compositions leave the whole end navigable by default (`End` sets `isNavigable: true` when no configure is passed) and mark the part `NonNavigable()`. The RFC copies that, then says Tenant has no `IReadOnlyList<Order>` because the collection would pull another aggregate into the consistency boundary, and the EF fragment is `HasOne<Tenant>().WithMany()` with an empty `WithMany`. The stored "whole end is navigable" flag is not a CLR navigation. `MapComposition` today errors when the whole end is not navigable (lines 285–288). If the new reader keeps that for aggregation, an honest model with both ends non-navigable cannot say "there is no collection." If a later emitter trusts the flag, it emits the collection the spec forbids. The role belongs on the ownership document. It is not a navigability bit the EF emitter should obey. A navigable part end remains a reversed-role error.

Optional associations and `ClientSetNull` are handled only for a single FK the generator remembers to configure. EF's convention is still `ClientSetNull` for an optional FK and `Cascade` for a required one when `OnDelete` is absent (package 11.0.1 xml, `CascadeDeleteConvention`). The non-product fixture that omits `OnDelete` is the right regression. It does not cover two optional FKs. `SourceDocument` is that case. `books-model.cs` line 64: invariant `Attached` is `ReaEvent.Documents` OR `JournalEntry.Documents`. Lines 123–124 are two plain associations, each `0..*` / `0..1`. The RFC calls the document unowned and the invariant not ownership. That is right, and it is also a shape the matrix cannot say. Opting in and marking `LegalEntity` as the only root makes `TWE022` name `SourceDocument` (the RFC's own list). Silencing it with `«ApplicationRoot»` allows both FKs null, which falsifies `Attached`. Aggregating the document under one whole cannot express the OR. `NoAction` on each FK blocks deleting the event while a document points at it, and does nothing to stop an update that nulls both. There is no generated `CHECK`. The FK sentence is also ambiguous here: "the many side, or the optional side" is both ends (`Documents` is `0..*`, `Event` is `0..1`). The column belongs on `SourceDocument`, the single-valued optional end, as with `JournalLine.Account` (`1`) rather than `Account.Postings` (`0..*`). Say so, and either refuse this OR as outside the matrix or name the check. Do not pretend an application root is the attachment rule.

The value-object cascade is the provenance lie. `OwnsMany` / `WithOwner` / `HasForeignKey` in `entity-type-configuration-emitter.cs` (lines 169–172) never calls `OnDelete`. `OwnershipBuilder` in the EF Core 11.0.1 xml has `HasForeignKey` and no `OnDelete`. The cascade is the ownership convention, not `CascadeDeleteConvention`, and not a tag. Provenance `Default` is defined as "the tag is absent," which is also what an association uses when the emitter does write `OnDelete(NoAction)`. Those are different mechanisms under one word. An explicit `«Delete» Cascade` on a value object does not change the generated text, so `Explicit` is invisible to the golden and to the "two outputs name different behaviors" test. Record `Convention` on that row. Do not claim the EF emitter applied the resolved `DeleteBehavior`.

## Tally

Maintainer resolution is the implementer on task 724, 2026-12-30. Evidence checked before the tally: Ramani end 1 is the whole for `Shared` and `Composite`; CM002 and OM008 count compositions only; `AnalyzerReleases.Unshipped.md` stopped at TWE021; EF Core 11.0.1 Abstractions XML says `NoAction`, `Restrict`, and `ClientSetNull` set tracked foreign keys to null as appropriate, and `ClientNoAction` does not; the EF cascade-delete document (learn.microsoft.com, updated 2025-10-30) says a required loaded `Restrict` or `NoAction` throws `InvalidOperationException`, an optional loaded `NoAction` or `Restrict` nulls the foreign key and saves, and an optional loaded `ClientNoAction` throws `DbUpdateException`. The same document's schema table omits `ON DELETE` for `NoAction` and `ClientNoAction` and emits `ON DELETE RESTRICT` for `Restrict`.

| # | Topic | Persistence | Domain | Adversary | Status |
|---|---|---|---|---|---|
| Q1 | Owner end | Infer end 1 | Infer end 1, with the matrix fixes below | Infer end 1; do not claim a swapped aggregate pair is diagnosed; reject part-to-whole above 1 | Resolved. Infer end 1. Part-to-whole of an ownership edge is exactly 1. A swapped aggregation of two aggregates is not a separate diagnostic. |
| Q2 | Root identity | Logical singleton | Logical singleton, and it cannot also have an owner | Logical singleton | 3–0. «ApplicationRoot» on an aggregate. No seed row. |
| Q3 | Cycles | Static graph plus a tighter lock | Static graph; the written dual-FK tree breaks exactly one owner | Reject. Ban same-type ownership this cut | Dissent. Same-type ownership is TWE022. Revisit trees only with a lock that collects ids, locks them in id order, re-reads, and retries in the save transaction. |
| Q4 | Overrides | Reject the written emit. Optional association is `ClientNoAction`; required association is `NoAction`; aggregation is `Restrict`; no `Restrict` on an optional association | Tag may repeat the matrix or switch association `NoAction` to `Restrict` | Same as the author lean | Dissent accepted from persistence. Matrix name for an association stays `NoAction`. The emitter chooses `ClientNoAction` when the foreign key is optional. `ClientNoAction` is not a new tag. |
| Q5 | One model | One list, storing the EF enum actually emitted | One list, plus the resolved CLR shape | One list, plus records for convention cascade and unowned classes | Resolved. One relationship list. Value-object composition is on that list with origin `Convention` and on the owned-collection list. The ownership document is a projection, not a second walk. |
| Q6 | Migration | Inventory, then one locking migration that repeats the backfill | Inventory, then opt-in | Opt-in, and name the cliff. Legacy needs a revisit | Resolved. Opt-in stands. The first aggregation, association, entity composition, «ApplicationRoot», or «Delete» in a file makes that model strict. Backfill is one later locked migration. Legacy implicit roots are revisited when that model opts in. |
| Q7 | Explorer | The same list | The same list, showing a parent edge and a root edge rather than one flattened chain | Third option: a per-class document with `ApplicationRoot`, `Unreachable`, `Legacy`, and `Convention` | Third option, as a projection of the one list. This cut emits the document from the generator. Drawing it in Repo Explorer waits on dev-tools. |

## Resolution

This section supersedes the specification where they disagree. The matrix in task.md is unchanged.

- End 1 of composition and aggregation is the only owner. Both ends of an aggregation or a cross-aggregate association are non-navigable. A composition of a value object keeps a navigable whole end and a non-navigable part end, which is the owned collection. The foreign key of a plain association is on the single-valued end. When both ends are single-valued it is on end 1, and both ends are non-navigable or the model is TWE022. The emitter writes `WithOne` for that foreign key, so the column is unique. Both many-valued is TWE022.
- Part-to-whole multiplicity of an ownership edge is `1` or `1..1`. `0..1` is not an owner. A composition part is a «ValueObject» in this cut. An aggregated part and its whole are «AggregateRoot». A «ValueObject» or «Row» is not an association end. «ApplicationRoot» belongs on an «AggregateRoot» and has no incoming owner.
- Same-type ownership is TWE022, including a required self-owner and the dual-FK tree in the specification. `JournalEntry.Reverses` stays a plain association. If that model opted in, its navigable ends would be TWE022 until both ends are non-navigable. Data-dependent cycles do not arise for a non-recursive required foreign key whose owner type is not the part type. The lock protocol in the specification is not accepted: walking then locking can commit a cycle, and locking as you walk can deadlock.
- Composition of an «Entity» is TWE022. A private setter does not bind SQL, and a test that expects `UPDATE` of the owner column to succeed would record a matrix break as a pass. Revisit when the generator can emit a trigger that rejects that update and the aggregate version walk sees a composition foreign key that is not EF-owned. Value-object composition stays `OwnsMany` with the owner id in the key. A strict model emits a `BEFORE UPDATE` trigger that rejects a change to that column. Direct SQL that reparents the part fails, and the row keeps its owner. A non-strict model does not emit the trigger, and that first-cut limit remains until the model opts in.
- Delete tags may only repeat the matrix. Aggregation is `Restrict` (`ON DELETE RESTRICT`). A loaded delete of the owner throws `InvalidOperationException` inside `Remove` when the dependent is tracked, before `SaveChanges`. `ExecuteDelete` and direct SQL throw `PostgresException` (`SqlState` 23503); Npgsql does not wrap that constraint failure in `DbUpdateException`. A required association emits `DeleteBehavior.NoAction` (clause omitted, `confdeltype` `a`). An optional association emits `DeleteBehavior.ClientNoAction` (same catalog row, and the tracker does not null the foreign key). Explicit `Restrict` is allowed only on a required foreign key. Optional `Restrict`, `Cascade` on an association, `NoAction` on an aggregation, and `SetNull` are rejected. `SetNull` and `ClientSetNull` are not in the profile enum. Provenance for a value-object cascade is `Convention`. `Default` means the tag is absent. `Explicit` means the tag repeats an allowed value. `Legacy` is the label for a non-strict model's implicit root and for `RowForeignKey`, which is not an ownership edge.
- Opt-in is unchanged. Non-strict models keep an empty relationship list. Strict-mode association failures are TWE022, including when another first-cut refusal is also TWE021. The first such edge in a file is the cliff for every class in that file.
- The ownership document is one record per class (classification, immediate owner, matrix policy, EF behavior, origin) plus the reference edges. It is not one flattened ancestor string. Explorer UI in timewarp-dev-tools is deferred.
- Financial is not edited. Account's path is composition through the chart. Customer's path in the teaching example is aggregation. `JournalLine` has no id. `SourceDocument`'s OR attachment is outside the matrix. If only `LegalEntity` were «ApplicationRoot», TWE022 would name `FiscalPeriod`, `FxRate`, `SourceDocument`, `JournalEntry`, `ReaEvent`, `PostingRule`, and `BankAccount`.
- Backfill of a new required owner is one later migration under a table lock that repeats the backfill, checks nulls, missing targets and cycles, then adds `NOT NULL` and the foreign key. Do not serve across a gap in which the column is nullable. This cut does not add that migration: no current model opts in.

### Deferrals

- Entity composition, including a `BEFORE UPDATE` trigger on owner columns and the version walk for a composition foreign key that is not EF-owned. Revisit when a product model composes an entity, or when a review treats direct SQL as inside the boundary.
- Recursive ownership and the retryable lock. Revisit when a product model needs a tree and the protocol above is the one specified.
- Repo Explorer panel. Revisit when timewarp-dev-tools reads the ownership document. This repo does not add a public type for that host in this cut.
- Feedback attachment cascade and `OwnerPrincipalId`. Revisit when that model can state an association. Separate class models cannot (CM009).
- Legacy implicit roots. Revisit when the model opts in. Do not mark them «ApplicationRoot» ahead of that.
- A dev command that rewrites a live schema. The check above is the plan; this cut does not ship the command.
- Editing timewarp-financial or timewarp-ramani. Neither repository is changed.
