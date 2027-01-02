# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c7c87d28e64f0bdcc7522450f12d9bba182a53b5..85ba944011c2f8b6afc94aded48eacf334a6434e
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/tools/dev-cli-tests/release-packages-tests.cs:72

Violation in round 1: the packable TimeWarp.Mail.Inbound.Resend project was missing from the exact release-package list. Fixed in 239ae5ee9. The id is in the expected list, and the count is gone from the Purpose text and the method name, so a new package needs one edit. The assertion is still an exact set match. work.md records a passing run of release-packages-tests.cs.

### M2 — Severity: nit — Status: fixed

- Location: kanban/in-progress/736-004-add-the-resend-inbound-webhook-adapter/work.md

Round 1: one validation command was recorded as the literal text `undefined`. Fixed. work.md now gives the exact ./bin/dev test command for the PostgreSQL inbox, architecture conformance and release-package classes, with a result for each. The word `undefined` no longer appears in the file.

### M3 — Severity: nit — Status: open

- Location: source/libraries/timewarp-mail-inbound-resend/resend-inbound-module.cs:6

Opportunity. The module's Design region is out of date after the merge. Trigger (produced): c077b7158 deleted the adapter's own ReplyBinding record and the reply-id lookup on IResendInboxHandler, but lines 6-7 still say hosts "supply IResendInboxHandler for their stored reply bindings and idempotent effects". InboundInbox now issues, stores and resolves the binding (IssueReply, Correlate). The handler only resolves the verified sender credential, authorizes a named action and consumes effects. Impact: this region is the adapter's host setup instruction, so it sends a host author to build a second binding store that nothing reads. It also contradicts the Design region in resend-receiver.cs and the Notes in work.md. Fix: reword the sentence to say that hosts register InboundMailModule with PostgreSQL, issue replies through InboundInbox, and supply IResendInboxHandler for verified sender credentials, named-action authorization and idempotent effects. Keep the ProviderId sentence. Comment-only edit. Recurrence: none proposed; no check can compare this prose with the interface.

## Reviewer notes

Reviewed the change since c7c87d28e: fix commit 239ae5ee9, and merge c077b7158 read as a re-merge diff so the conflict resolutions were visible. Also read the full adapter, the merged inbox, reply token and trust function, the tests, the work.md record and RFC 736 Decisions 2, 3 and 6.

Earlier findings: M1 and M2 are both fixed, and the package test stays an exact match.

Merge: both conflicted source files keep both sides. InboundMessage carries the delivered local part and threading fields as well as Spf. Replay takes the authorize callback in both the general and the provider-scoped form. The project file keeps every test assembly's access.

Reply binding: the adapter passes only a well-formed reply local part from a single accepted `to` address, and always starts from an Absent token. Record then calls Correlate, which sets token state, purpose, principal and recipient hash from the stored row, so the host handler can no longer assert a binding. An unknown, spent or expired id becomes Invalid. Correlate lowercases the local part, so lookup ignores case. A missing credential, or one for another principal, gives BrowserConfirmation. Header To and received_for are still ignored. Named actions are authorized in the consume transaction against the stored binding.

Tests: they now issue a real reply address through the inbox instead of a stub binding, and a new case covers named-action authorization. No assertion was loosened.

Open: the module's Design region still describes the old handler role, which is M3. The implementer restatement matches the task.
