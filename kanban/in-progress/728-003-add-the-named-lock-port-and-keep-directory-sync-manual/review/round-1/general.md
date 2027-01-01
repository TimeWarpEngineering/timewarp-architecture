# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: fef6e87b919cec52c07e3cfa441144a072fe8504..e4c8e368a4975b36d9548f2dfb0946ec348b1aaf
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/container-apps/web/projects/web-server/program.cs:227

Opportunity. Nothing tests which IAdvisoryLock the container selects. Trigger (produced): a later edit moves the TryAddScoped line above PostgresDbModule.ConfigureServices, or drops the registration at postgres-db-module-server.cs:89. PostgresDbContext calls its own TryEnter and no code resolves the port from DI yet, so every current test would still pass. Impact: the first consumer on a Postgres host could silently get the process-local lock, which does not exclude another replica. The three new tests construct both implementations by hand. Fix: add a host-free registration test like tests/container-apps/web/web-server-integration-tests/features/payment/payment-state-registration-tests.cs. With a connection string, IAdvisoryLock should be the same instance as the scope's PostgresDbContext; without one, it should be InMemoryAdvisoryLock. Exercise the real registration order, for example by moving the two fallback lines into a method that both Program and the test call. If the test references PostgresDbModule, exclude it in .template.config/template.json when postgres is off, as the payment test is. Recurrence: that test.

### M2 — Severity: suggestion — Status: open

- Location: kanban/in-progress/728-003-add-the-named-lock-port-and-keep-directory-sync-manual/work.md:25

Opportunity. The recorded validation does not cover the whole change. Trigger (produced): this commit's '### How to validate' lists only dev build, the 3 new tests and the audit. Two things are missing. (1) The commit rewrites the lock call in PostgresDbContext.RunDirectoryAsync, but no run is recorded of the existing tests/container-apps/web/web-server-integration-tests/features/identity/directory-sync-tests.cs, which applies two syncs concurrently and handles DirectoryBusyException. (2) The commit adds two files and a registration that ship in generated apps, including SmokeNoPostgres, but no dev template-smoke run is recorded. AGENTS.md lists that as a pre-PR gate when template output changes. Impact: there is no recorded proof that manual sync is unchanged or that the no-Postgres app builds; reading the usings and template exclusions showed no break. Fix: run ./bin/dev test on directory-sync-tests.cs and ./bin/dev template-smoke, then record both results in work.md. Recurrence: the PR's ci (integration) and template-smoke jobs.

### M3 — Severity: suggestion — Status: open

- Location: source/container-apps/web/platform/persistence/in-memory-advisory-lock-infrastructure.cs:26

Opportunity. The two implementations of the port disagree when the holder asks again. Trigger: one DI scope calls TryEnter with the same name twice. Within one transaction Postgres grants the lock again and returns true. InMemoryAdvisoryLock waits on its own semaphore with a zero timeout and returns false. The same happens when one scope runs two transactions in sequence: Postgres released the lock at the first commit, while the in-memory lock is held until the scope is disposed. No code consumes the port this way today. Impact: code that works on Postgres would report busy against itself in SmokeNoPostgres or a host with no connection string, and a long-lived worker scope would stay busy. Fix: record held gates by name in the scope and return true when this scope already holds the name, releasing each gate once on Dispose. State the re-entry rule in the port's Design region. Recurrence: extend Local_contention_ends_with_the_owning_scope with a second TryEnter by the owner that returns true while the contender still gets false, and assert the same re-entry in the Postgres test.

## Reviewer notes

Reviewed the full diff from the merge base with origin/master: the port and key derivation, the in-memory fallback, PostgresDbContext.TryEnter and RunDirectoryAsync, both DI registrations and the new tests. Also read the code around it: PostgresSave, DirectoryStore, the existing directory-sync tests, the template exclusions and global usings for postgres off, the tw-background-jobs Locks section and RFC Decision 2.

Correctness holds. The key reaches Postgres as a bigint parameter equal to the legacy integer, so old and new replicas still contend. The lock is taken inside the PostgresSave transaction, before the snapshot read and upsert. The missing-transaction guard throws, and no session lock is taken. The name test uses reflection, so a constant added without listing it fails. The café vector matches an independent sha256sum. The no-Postgres usings resolve by reading, and web-infrastructure-tests is excluded when postgres is off.

All checklist items are met and the restatement copies the task. The remaining gaps are untested DI selection (M1), validation that is not recorded (M2), and a re-entry difference between the two implementations (M3). None is a present-day behavior bug.
