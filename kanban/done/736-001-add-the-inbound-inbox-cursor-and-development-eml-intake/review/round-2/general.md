# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 44f92ba6e206bf09d0b284bd58e0e43ca7143e6c..bb415dff4fb2e224e820b3bc7d2814c12d26cc07
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/tools/dev-cli-tests/release-packages-tests.cs:71

Violation. The new packable project broke the release package-set test. Fixed: TimeWarp.Mail.Inbound is in the expected list, and the test name and Purpose region say sixteen. Results record 17 passing tests in this file and a passing dev-cli-tests run.

### M2 — Severity: bug — Status: fixed

- Location: tools/dev-cli/services/analyzer-exception-inventory.directives.cs:308

Violation. VendoredPlatformRelativeTrees did not list the new library. Fixed: source/libraries/timewarp-mail-inbound and tests/libraries/mail-inbound are both listed, matching the template.json excludes. Results record 23 passing inventory tests.

### M3 — Severity: bug — Status: fixed

- Location: source/libraries/timewarp-mail-inbound/inbound-inbox.cs:57

Violation. One failing delivery stopped the whole inbox. Fixed: Replay catches failures separately for each fetch and record, each decide and consume, and each mailbox advance, then throws an AggregateException. A Message-Id over 998 UTF-8 bytes now uses the delivery key. Replay_Should_IsolateRetrievalAndConsumerFailures covers a failed fetch, a failed consumer and a cursor that still advances, and the oversized id has its own case.

### M4 — Severity: bug — Status: fixed

- Location: source/libraries/timewarp-mail-inbound/inbound-inbox.cs:238

Violation. Mailbox rows from an old UIDVALIDITY never retired. Fixed: on a mismatch StartScan retires unfetched and consumed old rows, and turns an old VerdictPending row into Rejected so its effect can finish. Record refuses a late result for an old validity, and Advance retires the remaining old rows once their effect is consumed. Reset_Should_RetireOldUidsAndFinishStoredEffects asserts that no old fetch happens and that no pending rows remain.

### M5 — Severity: bug — Status: fixed

- Location: source/libraries/timewarp-mail-inbound/development-eml-intake.cs:42

Violation. A transient read failure was saved as a finished retrieval. Fixed: IOException now propagates from Read, which runs before Accept, so no row is left. Record adds newly reported attachment ids to the existing outcomes and keeps earlier receipts. Import_Should_LeaveReadFailuresUncommittedAndMergeRetryAttachments covers both.

### M6 — Severity: bug — Status: fixed

- Location: tests/container-apps/web/web-infrastructure-tests/postgres-inbox-tests.cs:14

Violation. The PostgreSQL store had no CI coverage and its test passed silently. Fixed: the case moved to web-infrastructure-tests, which belongs to the integration group, and gets its connection from PostgresTestAvailability, which fails when no database is available. It uses a fresh database and builds a new store on each restart. The memory and PostgreSQL runs share InboxReplayCase, and the custom environment variable is gone. The new friend assembly is a test assembly, not the web application. Generated apps exclude the test file and strip the project reference.

### M7 — Severity: suggestion — Status: fixed

- Location: kanban/in-progress/736-001-add-the-inbound-inbox-cursor-and-development-eml-intake/work.md:44

Opportunity. The recorded Results did not cover everything the change affects. Fixed: How to validate now records dev-cli-tests, architecture-conformance-tests, template-smoke (SmokeDefault and SmokeNoPostgres), the build, the audit and each changed test file.

### M8 — Severity: nit — Status: wontfix

- Location: source/Directory.Build.props:13

Opportunity. The comment says the version line covers all 15 packages, and there are now 16. Trigger (produced): adding TimeWarp.Mail.Inbound. Impact: a stale count in a comment in the template repository only, with no effect on behavior. Fix: drop the number from the comment the next time this file is edited. Recurrence: release-packages-tests already enforces the real package set. Wontfix: a comment count does not justify another fix pass.

### M9 — Severity: nit — Status: wontfix

- Location: source/libraries/timewarp-mail-inbound/inbound-inbox.cs:247

Violation, constructed. A UID retired before it was fetched is skipped if the mailbox returns to its earlier UIDVALIDITY. Trigger (constructed): StartScan with validity 1, Accept UID 5, StartScan with validity 2, then StartScan with validity 1 again. Accept finds the retired row and does not mark it pending, so Replay never fetches it and a later UID moves the cursor past it. RFC 3501 requires the value to increase, and no org mailbox is known to do this. Impact: that message is silently missed. Fix: have Accept mark an existing row pending again when it has no effect key. Recurrence: a reset test that returns to the first validity. Constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the fix delta 44f92ba6e..bb415dff4 and the code it reaches: the inbox transitions, both stores, the development intake, the template excludes, the package and architecture inventories, and the moved and new tests. I traced Replay, Record, StartScan and Advance by hand for failed fetches, failing consumers, late results after a reset, and effects shared between webhook and mailbox copies. The transitions hold, and the cursor still waits for unresolved attachments. No assertion was weakened: the replay case moved unchanged in substance and now also runs against PostgreSQL in the integration group. The package count change from 15 to 16 is the intended result of adding the library. The goal restatement matches the task. M1 to M7 are fixed. M8 and M9 are new nits recorded as wontfix. No gate or targeted command was run; the recorded Results cover the change.
