# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9b63417b6ad7fad9f448d6bdc041af45e9292196..44f92ba6e206bf09d0b284bd58e0e43ca7143e6c
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 6 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: tests/tools/dev-cli-tests/release-packages-tests.cs:57

Violation. The new packable project breaks the release package-set test. Trigger (produced): any ci (fast) run. Repository_Should_PackTheFifteenPackages enumerates every csproj under source/ and compares the packable ids with a fixed list of 15. TimeWarp.Mail.Inbound is now a 16th and is not in the list. Checked with one targeted command, `dotnet msbuild source/libraries/timewarp-mail-inbound/timewarp-mail-inbound.csproj -getProperty:IsPackable,PackageId,PackageVersion`, which returned IsPackable=true and PackageId=TimeWarp.Mail.Inbound. Impact: the dev-cli-tests project fails and the PR is red. Fix: add "TimeWarp.Mail.Inbound" to the expected list, and update the count in the test name and in the file's Purpose region. Recurrence: this test is already the guard; run it whenever a packable project is added.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: tools/dev-cli/services/analyzer-exception-inventory.directives.cs:307

Violation. VendoredPlatformRelativeTrees does not list the new library, so it disagrees with the template exclude list. Trigger (produced): ExcludedLibraries_Should_StayOutsideTheInventory (tests/tools/dev-cli-tests/analyzer-exception-inventory-tests.cs:287) walks every source/libraries/**/ exclude in template.json and requires IsScanned to be false. For source/libraries/timewarp-mail-inbound/example.cs it is true, because the timewarp-mail entry only matches when followed by '/'. Impact: a second red test in ci (fast). Also, AssertGeneratedAppPackageMode never checks that this tree is absent from a generated app. Fix: add "source/libraries/timewarp-mail-inbound" and "tests/libraries/mail-inbound" to VendoredPlatformRelativeTrees. Both are already in the template.json excludes, which the same test requires. Recurrence: the existing test.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/libraries/timewarp-mail-inbound/inbound-inbox.cs:62

Violation. One failing delivery stops the whole inbox. Replay awaits retrieve, Record and consume for all pending rows in plain loops with no isolation per delivery. Trigger (produced): retrieve throws for one row, for example a provider 404 on a deleted message, an expunged UID or a timeout. The exception leaves Replay before any other row is fetched and before DecideStored, Consume and Advance run for anything. The row stays pending, so a permanent failure repeats on every pass. A consumer that throws for one effect likewise blocks the remaining effects and every cursor. Record can also throw on sender-supplied data: the Message-Id becomes the PostgreSQL primary key and the indexed effect column with no length limit, and a long incompressible id exceeds the btree row limit. Impact: this loses the RFC Decision 5 rule that one poison message cannot hold the mailbox, and unrelated webhook and mailbox work stops too. Fix: isolate each delivery's fetch/record and decide/consume steps, continue with the others, always run Advance, then report the collected failures (for example as an AggregateException). Treat an over-long Message-Id (RFC line limit 998) as unparsable so it uses the delivery key. Recurrence: a replay test where the first delivery's retrieve throws and the second is still consumed, and the same for a throwing consumer.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: source/libraries/timewarp-mail-inbound/inbound-inbox.cs:198

Violation. Mailbox rows from an old UIDVALIDITY never retire. Trigger (produced): the mail server rebuilds a mailbox while a row for the old validity is RetrievePending or VerdictPending, or is Consumed but not yet passed by the cursor. StartScan resets the cursor and leaves those rows pending. Advance skips them with `continue` at line 250, and only Advance clears pending on a mailbox row. Replay therefore asks the host to fetch a UID that no longer exists on every pass, forever. Combined with M3, that failed fetch stops the whole inbox. Already consumed old rows are also re-read on every pass and accumulate. Impact: recovery after a validity change does not finish. Fix: on a mismatch in StartScan, retire the mailbox's old-validity rows that have no retrieved content, since the rescan creates new evidence and the Message-Id key collapses repeats. Let old-validity rows that already have an effect finish their consumer run, then clear pending without waiting for the cursor. Recurrence: a test that accepts a mailbox delivery under validity 1, starts a scan under validity 2, and asserts that Replay does not call retrieve for the old delivery and that consumed old rows leave the pending set.

### M5 — Severity: bug — Status: open

- Axis: general
- Location: source/libraries/timewarp-mail-inbound/development-eml-intake.cs:42

Violation. A transient read failure is saved as a finished retrieval. Trigger (produced): the stream throws IOException part way, for example when a local HTTP upload is cut off. Read returns a message with a null Message-Id and no attachments, and Import records it. Record then pins both values for later retries: `evidence.EffectKey ?? EffectKey(...)` at inbound-inbox.cs:101 and `evidence.Attachments ?? ...` at line 120. When a later Replay reads the file successfully, the message keeps the missing-id effect key and its attachments are discarded. Impact: a webhook copy of the same Message-Id becomes a second effect, and the cursor moves past kept attachments that were neither stored nor explicitly dropped. Both break the task's rules. Fix: do not catch IOException in Read. Import calls Read before Accept, so letting it propagate leaves no row and the import can be repeated. Keep the empty-text result for content that cannot be parsed. In Record, merge newly reported attachment ids into the existing outcomes instead of ignoring them. Recurrence: a test with a stream that throws IOException asserting no evidence row, and a VerdictPending retry that reports an additional attachment and asserts the cursor waits for it.

### M6 — Severity: bug — Status: open

- Axis: general
- Location: tests/libraries/mail-inbound/inbound-reply-trust-tests.cs:34

Violation. The PostgreSQL store has no CI coverage, and the test hides that. Trigger (produced): INBOUND_TEST_POSTGRES is unset. Nothing in the workflows or the dev CLI sets it, so Commit_Should_RecoverAndUpgradeOnce runs only the memory store and reports a pass. The Design region of tests/common/timewarp-testing/postgres-test-availability.cs states the rule this breaks: a missing database must fail the test, because returning early counts as a pass. Impact: the schema, the advisory lock, the JSON round trip through internal constructors and restart recovery can all regress with CI green. Fix: move the PostgreSQL replay case into a test project in the integration group, which has Docker (for example under tests/container-apps/web/web-infrastructure-tests), and get the connection from PostgresTestAvailability.ResolveAsync. Keep the memory case here and remove the custom environment variable. If the new project needs internal types, add that test assembly as a friend, never the web application. Recurrence: PostgresTestAvailability already fails when no database is available.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: kanban/in-progress/736-001-add-the-inbound-inbox-cursor-and-development-eml-intake/work.md:37

Opportunity. The recorded Results do not cover everything this change affects. They list the build, the audit and the two new test files. The change also adds a packable project, edits .template.config/template.json, moves files out of generated app content and edits the architecture package model. No run is recorded for dev-cli-tests, architecture-conformance-tests or `dev template-smoke`, which AGENTS.md requires when template output changes. Impact: M1 and M2 went unnoticed. Fix: in the fix pass, run `./bin/dev test --project dev-cli-tests`, `./bin/dev test --project architecture-conformance-tests` and `./bin/dev template-smoke`, and record the results under How to validate. Recurrence: ci (fast) and the PR smoke gate catch the failures later; the record should show they were run first.

## Reviewer summary

Round 1 review of 44f92ba6e for task 736-001. It needs a fix pass: six bugs and one suggestion are open.

The trust types, the rank rules, the Issue boundary, the per-delivery evidence keys and the one-effect-per-Message-Id rule match the RFC 736 resolution. The inbox state transitions hold up when traced by hand.

Two existing dev-cli-tests will fail in ci (fast). The new package is missing from the release package list (M1), and its source tree is missing from the analyzer inventory's excluded trees (M2). Three recovery paths in the inbox are wrong. One failing delivery stops the whole replay pass (M3). A UIDVALIDITY change leaves dead rows that are retried forever (M4). A failed .eml read is saved as a finished retrieval, which fixes the wrong identity and attachment list (M5). The PostgreSQL store is never exercised in CI, because its test passes silently when an environment variable is unset (M6). The recorded Results do not cover the suites this change affects (M7).

I did not run the build, tests or audit. I ran one targeted command for M1: `dotnet msbuild source/libraries/timewarp-mail-inbound/timewarp-mail-inbound.csproj -getProperty:IsPackable,PackageId,PackageVersion`. It confirmed IsPackable=true and PackageId=TimeWarp.Mail.Inbound. M2 to M7 come from reading the code. I found no misread between the goal restatement and the task, so nothing was added to Learnings. I changed no files. The review disposition still has to go into Results once the findings close.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6, M7
