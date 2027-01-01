## Session

- Implementation: Codex, task 728-003, uncapped, 2027-01-01 UTC
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2027-01-01T17:00:24Z
- Review oracle, round 1: general (effort 1), Claude Opus 5.6, reviewed e4c8e368a, 2027-01-02
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-6, response model claude-opus-5-6), session 0362e860-923a-4dbe-b9ef-c36b0c0c98bd, max-turns 80, artifacts verdict.json — 2027-01-01T17:04:15Z

- Fix pass 2, Codex, 2027-01-01 UTC. Address M1 registration selection, M2 validation and M3 owner re-entry.
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2027-01-01T19:16:24Z
- Review oracle, round 2: general (effort 2), Claude Opus 5.6, reviewed 3c7b714a7, 2027-01-02

## Goal (implementer restatement)

Add the named transaction-scoped advisory lock port and point directory sync at a named constant whose value is still `7831286459201`. The binding rules are `skills/tw-background-jobs`, Decision 2. Locate `rfc/rfc.md` with `find kanban -type f -path '*/728-rfc-durable-background-jobs-scheduling-distributed-locks/rfc/rfc.md'` (exactly one match).
Directory sync stays manual. Do not add a timer or a schedule. Do not change the integer. A rolling deploy still has a replica that locks the literal, and one commit cannot move every replica together.
This task can run beside 728-001. Both edit `platform/postgres`. Do not take a job lease in this port. Job exclusion is the lease row 728-001 adds.
- Add `IAdvisoryLock.TryEnter` that runs `pg_try_advisory_xact_lock` on the caller's open transaction, returns false when the key is held, and throws when there is no transaction. It does not wait
- Name the directory-sync key as a constant equal to `7831286459201`. The SQL still locks that integer. Add no timer
- Derive every other name with SHA-256 of the UTF-8 name, first 8 bytes, big-endian `Int64`. Do not use `hashtext`. A unit test lists every template name and fails when two names share a key
- Do not take a session advisory lock on the pooled connection
- Leave `DirectoryMemory.SemaphoreSlim` waiting when `PostgresDbContext` is not registered. Leave the Postgres path failing fast with `DirectoryBusyException`. Change the memory path only when the directory tests show the wait can move without changing the manual sync
`SmokeNoPostgres` keeps the process-local fallback. The port's Design region says that fallback does not exclude another process.

## Results

Manual directory sync now takes its named lock on the same PostgreSQL transaction as the snapshot write. The key stays 7831286459201 so older replicas still contend with new ones. Other names use the first eight bytes of SHA-256 over UTF-8 as a signed big-endian integer. Without PostgreSQL, the new port releases process-local locks at scope disposal. The owning scope or transaction can re-enter a name while competitors still fail fast. Manual directory sync keeps its existing waiting semaphore. A host-free test checks that the web server registers exactly one lock and uses the scoped database context when configured.

### How to validate

- `./bin/dev build` passed with 0 errors and 0 warnings after correcting the lock field name and moving the persistence import to global usings.
- Ran the four files below in one command, `./bin/dev test tests/container-apps/web/web-infrastructure-tests/advisory-lock-tests.cs tests/container-apps/web/web-server-integration-tests/{advisory-lock-registration-tests.cs,features/identity/directory-sync-tests.cs,features/payment/payment-state-registration-tests.cs}`. All are project tests without a standalone `#if !JARIBU_MULTI` guard. The CLI selected their classes. No tests skipped.
  - `advisory-lock-tests.cs` passed 3/3, including owner re-entry and competing acquisition on both implementations.
  - `advisory-lock-registration-tests.cs` passed 2/2, including scoped context identity and the no-connection fallback.
  - `directory-sync-tests.cs` passed 14/14, including concurrent manual applies and PostgreSQL serialization.
  - `payment-state-registration-tests.cs` passed 2/2 for the existing payment store selections.
- Smoke by holding the legacy integer in one PostgreSQL transaction and attempting manual sync in another. Expect false from TryEnter and DirectoryBusyException from sync. Commit the first transaction and expect acquisition to succeed. Roll back the second and expect a fresh sync to persist its snapshot.
- Check the template name list against the declared constants and expect distinct keys. Verify the signed UTF-8 test vector and independent local names, then dispose the owning scope and expect the same name to become available.
- Smoke the generated apps with `./bin/dev template-smoke --matrix`. Expect the default app and all flag variants to build, including SmokeNoPostgres with just the local registration test. Seven variants passed in the matrix. SmokeNoPostgres exposed an unused configuration parameter (RCS1163) and then an extra blank line in the generated test (IDE2000).
- `./bin/dev template-smoke --variant SmokeNoPostgres` passed after grouping the adjacent in-memory store registration with persistence and moving a blank line inside the PostgreSQL guard. The generated build passed and the web, API and shared suites passed 653/653, 14/14 and 19/19 respectively. The spacing fix leaves PostgreSQL-enabled output unchanged.
- `ganda repo audit --fix` passed 49 checks with 0 failures and 5 warnings covering build settings, gitignore scope, TimeWarp.Mail release lookup, workflow settings and written paths.

### Review

- Round 1 (effort 1, general): 0 bugs, 3 suggestions open (M1, M2, M3). Fix pass requested. Findings are under `review/round-1/`.
- Round 2 (effort 2, general, delta e4c8e368a..3c7b714a7): M1, M2 and M3 fixed, no new findings. Final counts: 0 open, 3 fixed (suggestions), 0 wontfix. Disposition: clean. Framework is `review/review-framework.md`; the round is under `review/round-2/`.

## Review

- Round 1: Blocked — open M1, M2, M3
- Fix pass 2 addressed M1 by sharing the host registration method with a test that requires one lock, M2 by running the manual sync and generated app checks, and M3 by tracking each held name once per scope and testing re-entry on both paths.
- Round 2: Done
