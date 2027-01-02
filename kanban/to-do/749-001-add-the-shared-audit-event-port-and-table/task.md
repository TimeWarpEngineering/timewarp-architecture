# Add the shared audit event port and table

Lands-with: 749

## Description

Add the `audit.events` table and the record port described in `skills/tw-audit-trail/SKILL.md`. The handler stages intent. `AggregateDbContext.SaveChanges` adds the staged row after it bumps aggregate versions, and one `SaveChanges` commits the business rows and the audit row. The port does not call `SaveChanges`. PostgreSQL refuses `UPDATE` and `DELETE` of the table. The in-memory port is a process list. No new template flag.

## Checklist

- [ ] `audit.events` is a table, not an `IAggregateRoot`. Columns match the skill's row: identity, `occurred_at`, actor, subject, delegation, organization, action, target type and id, optional `target_version`, outcome, bounded reason, optional `causation_id`, allow-listed links, and allow-listed before/after. There is no `idempotency_key` and no `correlation_id`
- [ ] `Record` stages that intent and does not call `SaveChanges`. `AggregateDbContext.SaveChanges` adds the staged row after `IncrementModifiedVersions` and stamps `target_version` only for an aggregate root. `base.SaveChanges` commits both. A thrown save leaves no audit row
- [ ] On PostgreSQL a `BEFORE UPDATE OR DELETE` trigger raises. The in-memory port has no update or delete method. The template ships no prune
- [ ] `admin.audit.read` is seeded to Administrator. The port accepts an allow-listed before/after shape and rejects an unknown name in the same transaction as the business write
- [ ] With no `DbContext`, the port keeps rows in the process, ordered by a process counter and `TimeProvider`. A call that throws before `Record` leaves no row. A new process does not see the row
- [ ] `postgres` remains the switch. `SmokeNoPostgres` builds. No `ISaveChangesInterceptor` and no capture trigger
- [ ] A `PostgresSave` lost reply, when `PostgresSave` owns the transaction and `pg_xact_status` is `committed`, leaves one business change and one audit row. `in progress` still throws `TimeoutException`. This task does not claim the retry policy catches that exception

## Notes

The rule is `skills/tw-audit-trail/SKILL.md`. The debate is task 749 `rfc/rfc.md`.

Role and scope consumers are 749-002. The enqueue copy is 749-003. Do not dual-write `identity.account_locks`, `identity.account_merges`, feedback activity, or the payments credit ledger.

Leave these statements as named gaps: `EfProfileStore.RemoveAsync`, the directory snapshot upsert, and the mail-preference insert. Job claim, heartbeat, completion, the ownership-guard `SELECT`, and attachment byte updates stay unaudited.

Financial posting-rule revisions stay in the Financial repo. This task does not add them.
