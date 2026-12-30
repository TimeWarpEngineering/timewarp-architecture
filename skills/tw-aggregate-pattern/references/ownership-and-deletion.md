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
| ◆ composition of an «Entity» | — | — | TWE022. Not generated until a trigger can reject an update of the owner column and the version walk sees that foreign key |
| ◇ aggregation | End 1, both ends non-navigable, part and whole are aggregate roots, part-to-whole exactly `1` | `Restrict` | Required `{Owner}Id` on the part. `OnDelete(Restrict)`. No collection on the whole |
| Plain association | None. The foreign key sits on the single-valued end; when both ends are single-valued it sits on end 1 and the emitter writes `WithOne`, so that foreign key is unique. Both ends non-navigable | Matrix name `NoAction`. Required emits `NoAction`. Optional emits `ClientNoAction` | `{Principal}Id` on the dependent aggregate. Explicit `Restrict` only when the foreign key is required |
| Typed id, no line | None | None | No foreign key |

`ClientNoAction` is not a profile tag. `NoAction` and `Restrict` null a tracked optional foreign key; `ClientNoAction` does not. `ON DELETE NO ACTION` is not what EF scaffolds: `NoAction` and `ClientNoAction` omit the clause (PostgreSQL `confdeltype` `a`). `Restrict` emits `ON DELETE RESTRICT` (`r`). The outcomes match while the constraint is not deferrable. They stop matching if someone later marks `NO ACTION` deferrable. Aggregation stays `Restrict` for that reason. A loaded required delete throws `InvalidOperationException` inside `Remove` when the dependent is tracked, before `SaveChanges`. `ExecuteDelete` and direct SQL throw `PostgresException` (`SqlState` 23503). Npgsql does not wrap that constraint failure in `DbUpdateException`. An optional tracked `ClientNoAction` delete throws `DbUpdateException` and leaves the foreign key.
why: task 724, the PostgreSQL run showed `ExecuteDelete` raises `PostgresException` 23503.

Same-type ownership is TWE022. A tree needs a lock that collects ids, takes `SELECT … FOR UPDATE` in id order, re-reads, and retries inside the save transaction. A non-recursive move is one required foreign key and cannot cycle. Revisit trees when a product model needs them and that protocol is specified.

«ApplicationRoot» is not a row and not `SiteSettings`. It cannot also have an owner. A swapped aggregation of two aggregates is not a separate diagnostic: end 1 is the owner either way.

The generator writes an internal `{Model}Ownership` document (classification, owner, matrix policy, EF behavior, origin) for a strict model. Repo Explorer does not read it yet. Revisit the panel when `timewarp-dev-tools` consumes the document. The host does not take a Ramani dependency to learn the policy.

A strict model emits `{Model}OwnershipGuards` in the holder's Infrastructure namespace, one `BEFORE UPDATE` trigger per value-object owner column. The type's `Sql` constant is that statement: `CREATE OR REPLACE FUNCTION {Table}_reject_owner_reparent`, `DROP TRIGGER IF EXISTS {Table}_owner_immutable`, and `CREATE TRIGGER … BEFORE UPDATE OF "{Owner}Id"`. Generating the type leaves the database without the trigger. `EnsureCreated`, `GenerateCreateScript`, and `dotnet ef migrations add` omit it, because the trigger is raw SQL and not part of the EF model. After the owned tables exist and before any write, install it. Direct SQL that then changes the column fails with `23514`, and the row keeps its owner. The domain type has no property for that column.

`{Model}OwnershipGuards.Apply(context.Database)` is the install when the tables were created outside a migration. `Apply` runs `Sql` through `ExecuteSqlRaw`. The teaching fixture does this. `Script_Should_EmitRestrictAndOmitNoAction` asserts `Line_owner_immutable` is absent from the create script and from `pg_trigger` after `EnsureCreated`, then calls `OrdersOwnershipGuards.Apply` and asserts the name is present. Those before-and-after assertions stay. `OpenTeachingAsync` calls `Apply` before `Reparent_Should_RejectAndKeepTheLine` writes.

The product schema path is the migration, and startup does not call `Apply`. In the infrastructure assembly that compiles the model, the migration that creates the owned table calls `migrationBuilder.Sql({Model}OwnershipGuards.Sql)` in `Up` after `CreateTable`. `Sql` is `internal`, so that migration and the generated type share the assembly. When the table already exists, the next migration runs the same statement, and that migration is applied before writes. `Down` drops `{Table}_owner_immutable` and `{Table}_reject_owner_reparent`. Running `Sql` again replaces the function and recreates the trigger. A migration that scaffolds only the EF model leaves the same gap `EnsureCreated` leaves.

A non-strict model does not emit the type, so a first-cut `OwnsMany` can still update the column until the model opts in. Entity composition stays TWE022.
why: task 724 review round 2 M6.

Migration of a required owner onto a table that already has rows is one later migration under a table lock: backfill again, reject nulls, missing owners and cycles, then `NOT NULL` and the foreign key. Do not serve between a nullable column and that lock. No current model opts in, so this cut adds no owner column. `RowForeignKey` and `OwnerPrincipalId` stay inventory, not ownership. Feedback's optional cascade stays hand-written until that model can state the association, which it cannot while the two classes are separate models (CM009).

Financial's books model is not edited. Its compositions are lifetime ownership of values. Its associations are not owners. `JournalEntry.Reverses` is a plain self-association, not a cycle. `JournalLine` is not an entity line. Account's path is composition through the chart, not an aggregation. If that model opted in with only `LegalEntity` marked «ApplicationRoot», the unowned classes would be `FiscalPeriod`, `FxRate`, `SourceDocument`, `JournalEntry`, `ReaEvent`, `PostingRule` and `BankAccount`. The `SourceDocument` OR attachment is outside the matrix.
why: task 724.
