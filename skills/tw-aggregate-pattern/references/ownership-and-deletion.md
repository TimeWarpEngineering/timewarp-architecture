## Ownership and deletion

The settled matrix is one effective owner for every persistent class except the logical
application singleton, acyclic paths that reach that singleton, and no persisted orphan.
Cardinality is not ownership. Organizational ownership stays a separate aggregate: the whole
does not take a collection of the part.

A model is strict when it has «ApplicationRoot», a «Delete» tag, an aggregation, a plain
association, or a composition whose part is not a «ValueObject». Anything else stays the first
cut (value-object `OwnsMany`, TWE021 for other shapes) and is an implicit root until it opts in.
Do not stamp current roots «ApplicationRoot» to make the matrix true early. Revisit a legacy
model when it opts in.
why: task 724.

| Edge | Owner | Delete | What is generated |
|---|---|---|---|
| ◆ composition of a «ValueObject» | End 1, part-to-whole exactly `1` | Cascade, origin `Convention` | `OwnsMany`. The emitter does not call `OnDelete`. The owner id is in the key. A strict model also emits a `BEFORE UPDATE` trigger that rejects a change to that column. The trigger is installed by `{Model}OwnershipGuards.Apply` or by the migration that runs its `Sql` |
| ◆ composition of an «Entity» | Aggregate root at end 1, part-to-whole exactly `1` | `Cascade` | Separate entity configuration, typed primary key, required owner FK, `HasMany` and owner trigger |
| ◇ aggregation | End 1, both ends non-navigable, part and whole are aggregate roots, part-to-whole `1` or two exclusive `0..1` links for recursive ownership | `Restrict` | Required `{Owner}Id` or a nullable container and parent pair with exactly one set. `OnDelete(Restrict)`. No collection on the whole |
| Plain association | None. The foreign key sits on the single-valued end; when both ends are single-valued it sits on end 1 and the emitter writes `WithOne`, so that foreign key is unique. Both ends non-navigable | Matrix name `NoAction`. Required emits `NoAction`. Optional emits `ClientNoAction` | `{Principal}Id` on the dependent aggregate or composed entity. Explicit `Restrict` only when the foreign key is required |
| Typed id without a line or «Reference» (see [Cross-model references](#cross-model-references)) | None | None | No foreign key |

`ClientNoAction` is not a profile tag. `NoAction` and `Restrict` null a tracked optional foreign key; `ClientNoAction` does not. `ON DELETE NO ACTION` is not what EF scaffolds: `NoAction` and `ClientNoAction` omit the clause (PostgreSQL `confdeltype` `a`). `Restrict` emits `ON DELETE RESTRICT` (`r`). The outcomes match while the constraint is not deferrable. They stop matching if someone later marks `NO ACTION` deferrable. Aggregation stays `Restrict` for that reason. A loaded required delete throws `InvalidOperationException` inside `Remove` when the dependent is tracked, before `SaveChanges`. `ExecuteDelete` and direct SQL throw `PostgresException` (`SqlState` 23503). Npgsql does not wrap that constraint failure in `DbUpdateException`. An optional tracked `ClientNoAction` delete throws `DbUpdateException` and leaves the foreign key.
why: task 724, the PostgreSQL run showed `ExecuteDelete` raises `PostgresException` 23503.

### Recursive organizational ownership

See `folders/folders-model.cs` in the ownership teaching fixture. Pair two non-navigable
aggregations with part-to-whole multiplicity `0..1`. One whole is the application root
container and the other is the part's own aggregate type. The generated `MoveTo(containerId,
parentId)` accepts exactly one nonempty id. The constructor runs the same check. A plain
self-association remains a reference. Same-type composition is invalid.

The table has two nullable foreign keys with `ON DELETE RESTRICT`. The owner check requires
exactly one non-null column. Move both columns in one statement. Delete or move children
before deleting their parent. EF can attempt to null tracked optional links during removal.
The check rejects that orphaning update. Reload after a failed save.

PostgreSQL checks each statement before the transaction commits. To swap top-level A
and its child B, begin a transaction, call `B.MoveTo(containerId, null)` and save changes.
Then call `A.MoveTo(null, B.Id)`, save again and commit. Roll back both moves on failure.
A single tracked save can update A first, creating a temporary cycle that fails with
`23514`. The two saves work in either ID order.

Install `FoldersOwnershipGuards.Sql` in the migration after creating the tables and before
writes, or call `FoldersOwnershipGuards.Apply(context.Database)` after `EnsureCreated`.
Grant writers SELECT and UPDATE on `"Folder_ownership_mutex"`. Each insert, update or delete
updates that table's single row before taking folder row locks, serializing even independent
writers until transaction end. Keep transactions short. A five-second lock timeout aborts
contention. At Read Committed the volatile after-row trigger reads the resulting path after
any wait. At Repeatable Read and Serializable a stale mutex update aborts the transaction.
The recursive UNION stops on repeated rows and requires a top-level ancestor. Roll back
on failure. There are no internal retries.

For existing data, stop writers and lock both tables ACCESS EXCLUSIVE in one transaction.
Save the old owner mapping. Backfill from authoritative data, validate both foreign keys
and the exclusive check, then install the guards. Run
`UPDATE "Folder" SET "ParentId" = "ParentId"` under the lock to validate every path.
Abort on any failure. Verify row counts and trigger installation before committing.
For rollback, stop writers and lock again. Reconcile nested rows with the old owner
mapping and abort if the old schema cannot represent them. Drop triggers
`validate_path` and `serialize_ownership` before their functions `"Folder_validate_path"()`
and `"Folder_serialize_ownership"()`. Remove `"Folder_ownership_mutex"` and new constraints, restore
the previous validated keys and guards, then resume writes.
why: task 741.

«ApplicationRoot» is not a row and not `SiteSettings`. It cannot also have an owner. A swapped aggregation of two aggregates is not a separate diagnostic: end 1 is the owner either way.

The generator writes an internal `{Model}Ownership` document (classification, owner, matrix policy, EF behavior, origin) for a strict model. Repo Explorer does not read it yet. Revisit the panel when `timewarp-dev-tools` consumes the document. The host does not take a Ramani dependency to learn the policy.

A strict model with owned collections or recursive aggregation emits `{Model}OwnershipGuards` in the holder's Infrastructure namespace. For each recursive table, its `Sql` constant creates the mutex table and installs the serialization and path validation triggers described above.

For each composition owner column, `Sql` installs a `BEFORE UPDATE` trigger using `CREATE OR REPLACE FUNCTION {Table}_reject_owner_reparent`, `DROP TRIGGER IF EXISTS {Table}_owner_immutable`, and `CREATE TRIGGER … BEFORE UPDATE OF "{Owner}Id"`. Generating the type leaves the database without the trigger. `EnsureCreated`, `GenerateCreateScript`, and `dotnet ef migrations add` omit it, because the trigger is raw SQL and not part of the EF model. After the owned tables exist and before any write, install it. Direct SQL that then changes the column fails with `23514`, and the row keeps its owner. Value objects have no property for that column. Entity parts have a private setter.

`{Model}OwnershipGuards.Apply(context.Database)` is the install when the tables were created outside a migration. `Apply` runs `Sql` through `ExecuteSqlRaw`. The teaching fixture does this. `Script_Should_EmitRestrictAndOmitNoAction` asserts `Line_owner_immutable` is absent from the create script and from `pg_trigger` after `EnsureCreated`, then calls `OrdersOwnershipGuards.Apply` and asserts the name is present. Those before-and-after assertions stay. `OpenTeachingAsync` calls `Apply` before `Reparent_Should_RejectAndKeepTheLine` writes.

The product schema path is the migration, and startup does not call `Apply`. In the infrastructure assembly that compiles the model, the migration that creates the owned table calls `migrationBuilder.Sql({Model}OwnershipGuards.Sql)` in `Up` after `CreateTable`. `Sql` is `internal`, so that migration and the generated type share the assembly. When the table already exists, the next migration runs the same statement, and that migration is applied before writes. `Down` drops `{Table}_owner_immutable` and `{Table}_reject_owner_reparent`. Running `Sql` again replaces the function and recreates the trigger. A migration that scaffolds only the EF model leaves the same gap `EnsureCreated` leaves.

A non-strict model does not emit the type, so a first-cut `OwnsMany` can still update the column until the model opts in.
why: task 724 review round 2 M6.

### Identified parts

Use the teaching `orders-model.cs` and its `Order` partial as a pair. Model `Order.OrderLines`
as `0..*` and the non-navigable owner as `1`. Supply a typed `OrderLineId` on creation.
Keep that key across edits, position changes and reloads. Reject duplicates in the collection.
The primary key also prevents reuse across orders in the database. Put a position in the row
and sort by it on read. Route creation, edits and removal through the loaded order. Removing a
line deletes its row. A new owner requires a new line with a new identity.

Register both generated configurations. The collection uses the «Owned» table and the order's
schema. The marked composition FK lets `AggregateDbContext` find the tracked order even when
a customer is also tracked. A missing tracked owner or changed persisted owner fails the save.
A changed live order runs invariants and advances once per save, including child-only changes.
A stale save rolls back the line writes in the same transaction. Tracked parent deletion checks
the original version and cascades with or without loaded lines. `ExecuteDelete`, bulk updates
and direct SQL bypass tracked invariants and version checks. Direct line deletion leaves the
order and its version alone. Database constraints and installed triggers still apply.

### Migrating existing lines

In `Up`, quiesce writers and hold an `ACCESS EXCLUSIVE` lock on the affected tables in one
transaction. Add any missing columns as nullable. Preserve existing ids and backfill missing
ids once, independent of position. Resolve each owner from authoritative data under the lock.
Abort on ambiguous matches, null or duplicate ids, missing owners, dangling references or
cycles. Verify row counts and the id-to-owner mapping. Enforce the primary key, `NOT NULL`
and the required FK with `ON DELETE CASCADE`, then run `migrationBuilder.Sql(OrdersOwnershipGuards.Sql)`
after all referenced tables exist. Verify the triggers before releasing writers.

In `Down`, stop writes and lock again. Drop each trigger before its function, for example
`DROP TRIGGER IF EXISTS "OrderLine_owner_immutable" ON "OrderLine"` then
`DROP FUNCTION IF EXISTS "OrderLine_reject_owner_reparent"()`, qualified with the mapped schema.
Restore the previous FK, key and nullability, preserving the id mapping for rollback.
Drop only objects introduced by this migration and restore any prior guards before writes resume.
why: task 735.

Financial's books model is not edited. Its compositions are lifetime ownership of values. Its associations are not owners. `JournalEntry.Reverses` is a plain self-association, not a cycle. `JournalLine` is not an entity line. Account's path is composition through the chart, not an aggregation. If that model opted in with only `LegalEntity` marked «ApplicationRoot», the unowned classes would be `FiscalPeriod`, `FxRate`, `SourceDocument`, `JournalEntry`, `ReaEvent`, `PostingRule` and `BankAccount`. The `SourceDocument` OR attachment is outside the matrix.
why: task 724.

### Cross-model references

Ramani resolves classifiers inside one definition. Keep CM009 enabled. For a different
model, put «Reference» on the stored typed property at the dependent end. Architecture
resolves these ends after collecting the models. For example, the attachment's optional
`FeedbackItemId` carries `Reference("feedback-items", "FeedbackItem", "FeedbackItem", "Id", ReferencePolicy.CascadeWhileLinked)`.
The arguments name the target model, target class, local role, target key and policy.
The property must be `<Role>Id` with the same bound type as the target's «Id». The tag
reuses that property. It neither introduces a navigation nor changes strict ownership.

- `Logical` preserves a required id without adding a database constraint. A library puts
  «ExportKey» on its entity to publish the model, class and key in assembly metadata
  alongside the typed id. Both feedback owner roles refer to `principals.Principal.Id`.
  Deleting a principal leaves those historical values intact.
- `CascadeWhileLinked` allows one optional target-named end on a separately mapped
  non-root entity pointing to an aggregate in another model in the same compilation.
  Call the generated `<Entity>References.Configure(builder)` in that entity's mapping.
  Keep the conversion and indexes there. Unlinking saves a null FK. Deleting an item
  removes only attachments still pointing to it. Deleting an attachment leaves the item.
  Ordinary association «Delete» rules stay unchanged.

No constraint change is needed. Before considering a physical principal FK, inventory
each deployment under a consistent snapshot. Count and retain the missing ids per table.

```sql
WITH owners AS (
  SELECT 'items' AS source, "OwnerPrincipalId" AS owner FROM feedback.feedback_items
  UNION ALL
  SELECT 'attachments', "OwnerPrincipalId" FROM feedback.feedback_attachments
)
SELECT source, owner, count(*) AS affected
FROM owners LEFT JOIN identity.principals p ON p."Id" = owner
WHERE p."Id" IS NULL
GROUP BY source, owner;
```

Keep logical references when historical owners are absent or principal deletion must
remain possible. Restore missing identities only from authoritative records, preserving
ids. Never remove feedback to validate a constraint. Rolling back this generator change
restores the prior handwritten cascade and requires no data rewrite.
why: task 740.
