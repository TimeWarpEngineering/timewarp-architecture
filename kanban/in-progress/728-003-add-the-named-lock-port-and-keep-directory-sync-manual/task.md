# Add the named lock port and keep directory sync manual

Lands-with: 728

## Description

Add the named transaction-scoped advisory lock port and point directory sync at a named constant whose value is still `7831286459201`. The binding rules are `skills/tw-background-jobs`, Decision 2. Locate `rfc/rfc.md` with `find kanban -type f -path '*/728-rfc-durable-background-jobs-scheduling-distributed-locks/rfc/rfc.md'` (exactly one match).

Directory sync stays manual. Do not add a timer or a schedule. Do not change the integer. A rolling deploy still has a replica that locks the literal, and one commit cannot move every replica together.

This task can run beside 728-001. Both edit `platform/postgres`. Do not take a job lease in this port. Job exclusion is the lease row 728-001 adds.

## Checklist

- [x] Add `IAdvisoryLock.TryEnter` that runs `pg_try_advisory_xact_lock` on the caller's open transaction, returns false when the key is held, and throws when there is no transaction. It does not wait
- [x] Name the directory-sync key as a constant equal to `7831286459201`. The SQL still locks that integer. Add no timer
- [x] Derive every other name with SHA-256 of the UTF-8 name, first 8 bytes, big-endian `Int64`. Do not use `hashtext`. A unit test lists every template name and fails when two names share a key
- [x] Do not take a session advisory lock on the pooled connection
- [x] Leave `DirectoryMemory.SemaphoreSlim` waiting when `PostgresDbContext` is not registered. Leave the Postgres path failing fast with `DirectoryBusyException`. Change the memory path only when the directory tests show the wait can move without changing the manual sync

## Notes

`SmokeNoPostgres` keeps the process-local fallback. The port's Design region says that fallback does not exclude another process.
