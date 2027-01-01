# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 409e0daf0ce56045bdce8c7387f5a0da8255f3cb..074f5ea2ff93958fddc245eab7794f5317c0e64b
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/tools/dev-cli-tests/release-packages-tests.cs:59

Violation. The release package guard was not updated for the two new packable projects. Trigger (produced): Repository_Should_PackTheThirteenPackages evaluates every csproj under source/ and compares the packable ids with an exact 13-item list. timewarp-mail-resend.csproj and timewarp-mail-smtp.csproj set IsPackable=true, so the set is now 15. Impact: dev-cli-tests is in the fast group, so ci (fast) fails. Found by reading the test; it was not run. The recorded Results name only the adapter runfile, not this project. Fix: add TimeWarp.Mail.Resend and TimeWarp.Mail.Smtp to the expected list, rename the test, and correct the stated count of 13 in that file's Purpose region and in source/Directory.Build.props:13. The 12 platform pins stay as they are, because generated apps do not pin the adapters. Then run `./bin/dev test --project dev-cli-tests` and record it. Recurrence: this test is the guard; the recorded validation must include it.

### M2 — Severity: bug — Status: open

- Location: tests/architecture/architecture-conformance-tests/architecture-package-model.cs:80

Violation. The architecture package model does not declare the two projects added to timewarp-architecture.slnx. Trigger (produced): Solution_Given_.Check_Should_FindNoRefusedEdge requires every solution project to resolve through FindPackageByBoundName, and its Design region says unclaimed projects are rejected. timewarp-mail-resend and timewarp-mail-smtp have no PackageDeclaration and no AllowedEdge. Impact: the conformance test, also in the fast group, fails. Found by reading the test; it was not run. Fix: declare both packages under Libraries and allow each one's edge to Mail with a stated basis. Also add documented refusals for WebServer, WebApplication and WebSpa to either adapter, sourced from task 726 Decision 1. That turns the checklist rule that the host references neither package into an enforced check. Run `./bin/dev test --project architecture-conformance-tests` and record it. Recurrence: the refusals plus this existing test.

### M3 — Severity: bug — Status: open

- Location: tests/libraries/mail-adapters/mail-adapter-tests.cs:1

Violation. CI never runs the adapter tests. Trigger (produced): `dev test` and its groups execute every csproj under tests/ (test-command.cs Purpose region). This file is a standalone runfile in a folder with no csproj, and no aggregator, tool or workflow names it. It runs only when someone passes its path. Impact: the coverage for idempotent replay, Svix verification, the SMTP unrestricted refusal and header rejection can regress with green CI. Fix: give the tests a csproj like tests/libraries/timewarp-402-tests, for example tests/libraries/timewarp-mail-adapters-tests, listed in the slnx and the architecture package model. Keep InternalsVisibleTo in timewarp-mail-smtp.csproj matched to the test assembly name, and update the template.json exclude if the folder moves. Recurrence: a dev-cli-tests check that every JARIBU_MULTI runfile under tests/ is compiled by some test csproj or explicitly listed as manual.

### M4 — Severity: suggestion — Status: open

- Location: source/libraries/timewarp-mail-resend/resend-transport.cs:61

Opportunity. The adapter returns a Message-ID it has not shown Resend to keep. It puts Message-ID in the custom headers object, returns that value as EmailSendResult.MessageId, and ignores the response body. The RFC says the result carries the MessageId used on the wire so that a later reply can thread, and that a transport which cannot preserve a threading header fails closed. Hypothesis, not verified: Resend's delivery backend may replace a caller-supplied Message-ID, as Amazon SES is known to do. Web search was denied in this review, and the test only checks the outgoing JSON. Trigger: any send whose result is later used as an In-Reply-To parent. Impact if true: the returned id matches no delivered message and replies do not thread. Fix: check Resend's documentation and cite it in the Design region. If the header is kept, no code change is needed. If it is replaced, do not report the local value as the wire id, and refuse a message whose caller set MessageId explicitly. Recurrence: a Design note naming the source, plus a test for the chosen behavior.

### M5 — Severity: suggestion — Status: open

- Location: tools/dev-cli/services/template-smoke/template-smoke-generated-app-checks.cs:41

Opportunity. VendoredPlatformRelativeTrees lists the platform trees that must be absent from a generated app, but not the new ones. Trigger: a later edit drops one of the three new excludes from .template.config/template.json. Impact: adapter source or its tests ship in every generated app and this check still passes. Fix: add source/libraries/timewarp-mail-resend, source/libraries/timewarp-mail-smtp and the adapter test folder to the array. Add the two source folders to IsExcludedTree in tools/dev-cli/services/analyzer-exception-inventory.directives.cs:306 as well, since its prefix `source/libraries/timewarp-mail/` does not match them. Recurrence: derive both lists from the template.json excludes, so that there is one owner.

### M6 — Severity: nit — Status: wontfix

- Location: source/libraries/timewarp-mail-resend/resend-transport.cs:64

Violation, constructed. A second HttpClient timeout leaves SendAsync as a TaskCanceledException even though the caller did not cancel. Trigger (constructed): a host that registers the adapter without the standard resilience handler, so that HttpClient.Timeout fires on both attempts. The org's web-server calls AddServiceDefaults, whose handler is expected to report its timeouts as TimeoutRejectedException. Impact: the feedback and test-mail callers catch everything except OperationCanceledException, so a provider timeout would escape as a cancellation instead of a failed send. Fix: on the last attempt, convert an OperationCanceledException to TimeoutException when the caller's token is not cancelled. Recurrence: a test whose handler times out twice. Constructed trigger, recorded once; does not block.

## Reviewer notes

Reviewed the full diff against the task, the implementer restatement and RFC 726 Decisions 1 and 5. Also read the core mail library, the web-server mail wiring and startup validation, the service-default HTTP resilience setup, the feedback and test-mail callers, and the repository guards for packages, architecture and template output.

Adapter behavior matches the task. Resend posts to /emails with one key and one serialized payload per send. It replays at most once on a timeout or 5xx, waits on 429, and does not replay a 409. The webhook authenticates the raw bytes, checks freshness, compares in fixed time and writes only through the suppression and opt-out ports. SMTP connects over TLS, makes one attempt with an explicit envelope, refuses headers it cannot preserve, and fails options validation for unrestricted delivery. Keyed registration keeps LiveEmailSender, and so the fence, in front of both transports. MailOptions gains no vendor fields and no host project references either package.

The defects are in repository integration. The exact release package list (M1) and the architecture model (M2) were not updated, and CI does not discover the new tests (M3). M4 asks for evidence that the returned Message-ID is the one delivered. M5 extends the generated-app leak check. M6 is a constructed timeout case recorded as wontfix.

The recorded gates cover build, the adapter runfile, version check, template smoke, pack and audit. They do not cover the fast test group, where M1 and M2 would have shown. No gates or targeted commands were run for this review. The restatement agrees with the task, so no misread was recorded.
