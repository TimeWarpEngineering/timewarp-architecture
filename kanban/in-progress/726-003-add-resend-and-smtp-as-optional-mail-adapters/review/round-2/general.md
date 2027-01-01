# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 074f5ea2ff93958fddc245eab7794f5317c0e64b..5e96ce4f64a20fb57ecf63d2066cff59f9f037f2
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/tools/dev-cli-tests/release-packages-tests.cs:36

Violation, fixed. The release package guard expected exactly 13 packages after two packable projects were added. The expected list now includes TimeWarp.Mail.Resend and TimeWarp.Mail.Smtp, the test is renamed to Repository_Should_PackTheFifteenPackages, and the count is corrected in its Purpose region and in source/Directory.Build.props. Results record dev-cli-tests passing 639/639.

### M2 — Severity: bug — Status: fixed

- Location: tests/architecture/architecture-conformance-tests/architecture-package-model.cs:83

Violation, fixed. The architecture package model did not declare the new projects. It now declares MailResend, MailSmtp and MailAdapterTests, allows each adapter's edge to Mail, and forbids WebServer, WebApplication and WebSpa from referencing either adapter, citing task 726 Decision 1. Results record architecture-conformance-tests passing.

### M3 — Severity: bug — Status: fixed

- Location: tests/libraries/mail-adapters/mail-adapter-tests.csproj:1

Violation, fixed. CI never ran the adapter tests. The folder now has mail-adapter-tests.csproj, listed in the slnx inside the region that generation strips, and its path puts it in the fast group. InternalsVisibleTo matches the assembly name. Runfiles_Should_CompileInTestProjectsUnlessManual in test-groups-tests.cs guards against a repeat, with architecture-start-sandbox as the one named manual exception.

### M4 — Severity: suggestion — Status: fixed

- Location: source/libraries/timewarp-mail-resend/resend-transport.cs:34

Opportunity, fixed. The adapter returned a Message-ID it had not shown Resend to keep. It now refuses a caller-supplied MessageId before any POST, sends no Message-ID header, and reads message_id with a separate GET after acceptance. A failed or timed-out lookup returns Accepted with a null MessageId and never replays the POST. Message-ID is reserved in the custom header bag, so the refusal cannot be bypassed there. Tests cover the refusal, the lookup and the no-replay case, and the Design region cites the source. The cited Resend page could not be opened in this review because web access was denied; if the field is absent, the result is a null id, not a wrong one.

### M5 — Severity: suggestion — Status: fixed

- Location: tools/dev-cli/services/analyzer-exception-inventory.directives.cs:302

Opportunity, fixed. The generated-app leak check omitted the new trees. One VendoredPlatformRelativeTrees array now includes both adapter folders and the adapter test folder, and both the template-smoke check and IsExcludedTree read it. ExcludedLibraries_Should_StayOutsideTheInventory checks that every listed tree is an unconditional template.json exclude and that every excluded source/libraries tree stays outside the inventory scan.

### M6 — Severity: nit — Status: wontfix

- Location: source/libraries/timewarp-mail-resend/resend-transport.cs:75

Violation, constructed. A second HttpClient timeout leaves SendAsync as a TaskCanceledException even though the caller did not cancel. Trigger (constructed): a host that registers the adapter without the standard resilience handler, so that HttpClient.Timeout fires on both attempts. Impact: callers that exclude OperationCanceledException would see a cancellation instead of a failed send. Fix: on the last attempt, convert it to TimeoutException when the caller's token is not cancelled. Recurrence: a test whose handler times out twice. Rationale for wontfix: constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the delta from 385b167af to 5e96ce4f6 against the round 1 findings, the task and the implementer restatement. Also read both adapters in full, EmailMessage validation, the test group rules, the template excludes, the slnx regions and the recorded Results.

M1 to M5 are fixed. The package guard, architecture model, test project and template exclusion list all include the new projects, and each fix has a check that catches a repeat. In the Resend change, the POST loop ends before the lookup starts, so no lookup failure can cause a second send. The lookup handles malformed receipts, error statuses, timeouts and open-circuit rejections by returning a null id, and only a real caller cancellation escapes. The resource id is parsed as a GUID before it goes into the URL. No production code in source/ sets MessageId on a message, so the new refusal breaks no current caller.

No check was silenced or weakened. The package count moved from 13 to 15 for a stated reason, and the refactored exclusion helper keeps the earlier trees.

No gates or targeted commands were run. The recorded validation now covers dev-cli-tests, architecture-conformance-tests and mail-adapter-tests, which were missing in round 1. WebFetch and WebSearch were denied, so the Resend documentation citation is unconfirmed. M6 remains wontfix as a constructed trigger. The restatement agrees with the task, so no misread was recorded.
