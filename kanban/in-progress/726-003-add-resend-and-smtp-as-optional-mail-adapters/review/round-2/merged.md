# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 074f5ea2ff93958fddc245eab7794f5317c0e64b..5e96ce4f64a20fb57ecf63d2066cff59f9f037f2
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 3 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/tools/dev-cli-tests/release-packages-tests.cs:36

Violation, fixed. The release package guard expected exactly 13 packages after two packable projects were added. The expected list now includes TimeWarp.Mail.Resend and TimeWarp.Mail.Smtp, the test is renamed to Repository_Should_PackTheFifteenPackages, and the count is corrected in its Purpose region and in source/Directory.Build.props. Results record dev-cli-tests passing 639/639.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/architecture/architecture-conformance-tests/architecture-package-model.cs:83

Violation, fixed. The architecture package model did not declare the new projects. It now declares MailResend, MailSmtp and MailAdapterTests, allows each adapter's edge to Mail, and forbids WebServer, WebApplication and WebSpa from referencing either adapter, citing task 726 Decision 1. Results record architecture-conformance-tests passing.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/libraries/mail-adapters/mail-adapter-tests.csproj:1

Violation, fixed. CI never ran the adapter tests. The folder now has mail-adapter-tests.csproj, listed in the slnx inside the region that generation strips, and its path puts it in the fast group. InternalsVisibleTo matches the assembly name. Runfiles_Should_CompileInTestProjectsUnlessManual in test-groups-tests.cs guards against a repeat, with architecture-start-sandbox as the one named manual exception.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-mail-resend/resend-transport.cs:34

Opportunity, fixed. The adapter returned a Message-ID it had not shown Resend to keep. It now refuses a caller-supplied MessageId before any POST, sends no Message-ID header, and reads message_id with a separate GET after acceptance. A failed or timed-out lookup returns Accepted with a null MessageId and never replays the POST. Message-ID is reserved in the custom header bag, so the refusal cannot be bypassed there. Tests cover the refusal, the lookup and the no-replay case, and the Design region cites the source. The cited Resend page could not be opened in this review because web access was denied; if the field is absent, the result is a null id, not a wrong one.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: tools/dev-cli/services/analyzer-exception-inventory.directives.cs:302

Opportunity, fixed. The generated-app leak check omitted the new trees. One VendoredPlatformRelativeTrees array now includes both adapter folders and the adapter test folder, and both the template-smoke check and IsExcludedTree read it. ExcludedLibraries_Should_StayOutsideTheInventory checks that every listed tree is an unconditional template.json exclude and that every excluded source/libraries tree stays outside the inventory scan.

### M6 — Severity: nit — Status: wontfix

- Axis: general
- Location: source/libraries/timewarp-mail-resend/resend-transport.cs:75

Violation, constructed. A second HttpClient timeout leaves SendAsync as a TaskCanceledException even though the caller did not cancel. Trigger (constructed): a host that registers the adapter without the standard resilience handler, so that HttpClient.Timeout fires on both attempts. Impact: callers that exclude OperationCanceledException would see a cancellation instead of a failed send. Fix: on the last attempt, convert it to TimeoutException when the caller's token is not cancelled. Recurrence: a test whose handler times out twice. Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer summary

Round 2 reviewed the fix pass (954ea23b4, tip 5e96ce4f6). All five open findings from round 1 are fixed, and I found no new defects. M6 stays a recorded wontfix nit, so the disposition is accepted-exceptions with 0 open.

- M1: the release-package guard now expects 15 packages, including both adapters.
- M2: the architecture model declares both adapters and their test project, allows only their edge to Mail, and forbids web-server, web-application and web-spa from referencing either one.
- M3: the adapter tests now have a csproj in the fast CI group. A new dev-cli test fails if a guarded runfile under tests/ is not compiled by a project in its folder; the one manual sandbox file is exempt by name.
- M4: Resend no longer reports a locally made Message-ID. It refuses a caller-set one before sending and reads message_id back with a GET after acceptance. A failed lookup returns null and never resends.
- M5: one shared list of excluded platform trees now feeds both the template-smoke check and the analyzer inventory, and a test compares it with template.json.

I ran no build, test or audit. The recorded Results cover the gates round 1 found missing: dev-cli-tests 639/639, architecture-conformance-tests, mail-adapter-tests, template-smoke and the audit.

Remaining risk: web access was denied, so I could not open the Resend page cited for message_id, and no live send was made. If the field is missing or the API key is send-only, mail is still accepted but the result has no MessageId, so later replies cannot thread from it. Try one send with a real key before relying on threading.

The goal restatement matches the task, so there is no misread to record. I added the review disposition to work.md and left it unstaged.
