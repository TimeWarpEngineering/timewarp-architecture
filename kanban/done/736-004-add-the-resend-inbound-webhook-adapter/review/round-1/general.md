# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3f06d72e71dabc314a8dfb18dfcda0cff847ee97..c7c87d28e64f0bdcc7522450f12d9bba182a53b5
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: tests/tools/dev-cli-tests/release-packages-tests.cs:55

Violation. The new packable project breaks the release package-set test. Trigger (produced): running CandidateProjectPaths_Given_.Repository_Should_PackTheSixteenPackages on this branch. It enumerates every csproj under source/, keeps those with IsPackable true, and compares the ids with an exact 16-item list that lacks TimeWarp.Mail.Inbound.Resend. Targeted command, run to confirm this one suspected bug: `dotnet msbuild source/libraries/timewarp-mail-inbound-resend/timewarp-mail-inbound-resend.csproj -getProperty:IsPackable,PackageId,PackageVersion` returned IsPackable true and PackageId TimeWarp.Mail.Inbound.Resend, so the actual set has 17 ids. Impact: the dev-cli-tests project fails, and the recorded validation missed it because that test was not in the run. Fix: add "TimeWarp.Mail.Inbound.Resend" to the expected list, change the count in the Purpose region (line 2) and the method name (line 36) from 16 to 17, or drop the count from both, then run that test and record it in work.md. Recurrence: this exact-list test is already the check. Removing the count from the name and the Purpose text leaves one place to edit for each new package.

### M2 — Severity: nit — Status: open

- Location: kanban/in-progress/736-004-add-the-resend-inbound-webhook-adapter/work.md:40

Violation. Under `### How to validate`, the command for the PostgreSQL inbox and architecture conformance results is recorded as the literal text `undefined`. Trigger (produced): reading the recorded validation. Impact: the run that covers live PostgreSQL commit, duplicate POST and restart, and the run that confirmed the PK010 fix, cannot be repeated from the record. Fix: replace `undefined` with the exact command that was run, and add the release-packages test run from M1. Recurrence: none proposed for a single record error.

## Reviewer notes

Reviewed the full diff, the inbox, stores and trust function it calls, the outbound Resend package it shares code with, the packaging and architecture registrations, the tests, the work.md record, and RFC 736 Decisions 1 to 6.

Intake: the signature is checked over the raw bytes with the Svix id and timestamp before any JSON is parsed. A bad signature returns 401 and a malformed body returns 400, both with no row. The job commits before 200, a repeat id does not insert a second row, and volatile storage returns 503. Moving the verifier into a shared source file keeps the outbound behaviour, except that a malformed base64 secret now rejects the delivery where it used to throw.

Retrieval: the worker replays at startup and every 30 seconds, and a failed GET leaves the job pending. Replay is limited to webhook rows of the configured provider, so other providers and mailbox rows are untouched. A failure on one delivery does not stop the others.

Trust: verdicts come only from the `authentication` object, and null, unknown and processing_failed all map to Unavailable. SPF is carried for information and never affects the decision. The reply id comes from a single accepted `to` address; header To and received_for are ignored. An unknown id is Invalid and a missing id is Absent, as the RFC requires. The RFC treats the retrieve response's `to` as the envelope recipient. I could not recheck that on Resend's site because web fetch was denied.

Packaging: web-server does not reference the adapter, no vendor SDK or template symbol was added, and the directory is in the existing (true) exclude list. The exact release-package list was not updated, which is M1. The validation record has one lost command, which is M2. The implementer restatement matches the task.
