# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: e4c8e368a4975b36d9548f2dfb0946ec348b1aaf..3c7b714a74347d223a88dc84d850ef70a03ae93f
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/projects/web-server/program.cs:390

Opportunity. Nothing tested which IAdvisoryLock the container selects. Fixed: the registrations moved, in the same order, into Program.ConfigurePersistence, which the host and the new advisory-lock-registration-tests.cs both call. The test requires a single registration. With a connection string it must be the same instance as the scoped PostgresDbContext; without one it must be InMemoryAdvisoryLock. The Postgres case is inside #if postgres, so the file still ships and compiles in the no-Postgres app.

### M2 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/728-003-add-the-named-lock-port-and-keep-directory-sync-manual/work.md:25

Opportunity. The recorded validation did not cover the existing directory sync tests or the generated apps. Fixed: work.md now records directory-sync-tests.cs at 14/14, including concurrent applies, and the template smoke matrix. Seven variants passed in the matrix. SmokeNoPostgres failed there on RCS1163 and then IDE2000, and passed when re-run alone after both were fixed.

### M3 — Severity: suggestion — Status: fixed

- Location: source/container-apps/web/platform/persistence/in-memory-advisory-lock-infrastructure.cs:24

Opportunity. The in-memory lock refused a name its own scope already held, while Postgres grants it again. Fixed: InMemoryAdvisoryLock records held gates by name under a lock, returns true when the scope already holds the name, and releases each gate once on Dispose. The port's Design region states the re-entry rule and that re-entry does not extend the lock's lifetime. Both the local and the Postgres test assert owner re-entry while a contender still gets false.

## Reviewer notes

Reviewed the fix delta e4c8e368a..3c7b714a7 against M1, M2 and M3, the task and the restatement, and scanned it for new defects. Registration order in ConfigurePersistence is unchanged from the previous inline code, and web-server already grants InternalsVisibleTo to the integration test project. The Persistence global using moved out of the postgres block, which is right because the port's namespace exists without Postgres. In the in-memory lock, the per-scope dictionary and its lock cover acquire and dispose, a gate is acquired with a zero timeout so nothing waits, and each gate is released once. The Postgres TryEnter, the key 7831286459201 and the DirectoryMemory wait were not touched by the fix. I also read the result of a read-only merge with the local origin/master, which now contains 728-001: no conflicts, the scoped IAdvisoryLock registration is intact, and the new JobSignal dependency is registered before the connection check, so the registration test should still resolve. That merged code was not built or tested. All three findings are fixed and there are no new ones.
