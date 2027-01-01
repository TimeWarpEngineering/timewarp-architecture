# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: e4c8e368a4975b36d9548f2dfb0946ec348b1aaf..3c7b714a74347d223a88dc84d850ef70a03ae93f
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 3 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/projects/web-server/program.cs:390

Opportunity. Nothing tested which IAdvisoryLock the container selects. Fixed: the registrations moved, in the same order, into Program.ConfigurePersistence, which the host and the new advisory-lock-registration-tests.cs both call. The test requires a single registration. With a connection string it must be the same instance as the scoped PostgresDbContext; without one it must be InMemoryAdvisoryLock. The Postgres case is inside #if postgres, so the file still ships and compiles in the no-Postgres app.

### M2 — Severity: suggestion — Status: fixed

- Axis: general
- Location: kanban/in-progress/728-003-add-the-named-lock-port-and-keep-directory-sync-manual/work.md:25

Opportunity. The recorded validation did not cover the existing directory sync tests or the generated apps. Fixed: work.md now records directory-sync-tests.cs at 14/14, including concurrent applies, and the template smoke matrix. Seven variants passed in the matrix. SmokeNoPostgres failed there on RCS1163 and then IDE2000, and passed when re-run alone after both were fixed.

### M3 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/container-apps/web/platform/persistence/in-memory-advisory-lock-infrastructure.cs:24

Opportunity. The in-memory lock refused a name its own scope already held, while Postgres grants it again. Fixed: InMemoryAdvisoryLock records held gates by name under a lock, returns true when the scope already holds the name, and releases each gate once on Dispose. The port's Design region states the re-entry rule and that re-entry does not extend the lock's lifetime. Both the local and the Postgres test assert owner re-entry while a contender still gets false.

## Reviewer summary

Round 2 review of task 728-003 at 3c7b714a7, covering the changes since e4c8e368a. All three earlier suggestions are fixed and I found nothing new, so the disposition is clean.

- M1: a new test calls the same Program.ConfigurePersistence method the web server uses. It checks that exactly one IAdvisoryLock is registered: the scope's PostgresDbContext when a connection string is set, and InMemoryAdvisoryLock when it is not.
- M2: work.md now records the directory sync tests (14/14), the lock tests (3/3), the registration tests (2/2) and the template smoke runs. Seven variants passed in the matrix. SmokeNoPostgres failed there on two style errors and passed when re-run alone after the fixes.
- M3: a local lock owner can now ask for the same name again and get true, as Postgres does, while other scopes still get false. Tests cover both implementations.

The directory sync key, the fail-fast Postgres path and the waiting in-memory path are unchanged by the fix. The implementer's restatement matches the task, so there is no misread to record.

I did not run the build, tests, audit or template smoke; those results are the implementer's record. The branch is 26 commits behind the local master, which now includes 728-001. A read-only merge check against the local origin/master showed no conflicts, and the lock registration still reads correctly in the merged code. That merged code has not been built or tested, so PR CI should confirm it. I added the round 2 session line and disposition to work.md and left them unstaged.
