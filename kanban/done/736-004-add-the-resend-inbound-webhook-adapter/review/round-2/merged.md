# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: c7c87d28e64f0bdcc7522450f12d9bba182a53b5..85ba944011c2f8b6afc94aded48eacf334a6434e
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 1 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/tools/dev-cli-tests/release-packages-tests.cs:72

Violation in round 1: the packable TimeWarp.Mail.Inbound.Resend project was missing from the exact release-package list. Fixed in 239ae5ee9. The id is in the expected list, and the count is gone from the Purpose text and the method name, so a new package needs one edit. The assertion is still an exact set match. work.md records a passing run of release-packages-tests.cs.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: kanban/in-progress/736-004-add-the-resend-inbound-webhook-adapter/work.md

Round 1: one validation command was recorded as the literal text `undefined`. Fixed. work.md now gives the exact ./bin/dev test command for the PostgreSQL inbox, architecture conformance and release-package classes, with a result for each. The word `undefined` no longer appears in the file.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/libraries/timewarp-mail-inbound-resend/resend-inbound-module.cs:6

Opportunity. The module's Design region is out of date after the merge. Trigger (produced): c077b7158 deleted the adapter's own ReplyBinding record and the reply-id lookup on IResendInboxHandler, but lines 6-7 still say hosts "supply IResendInboxHandler for their stored reply bindings and idempotent effects". InboundInbox now issues, stores and resolves the binding (IssueReply, Correlate). The handler only resolves the verified sender credential, authorizes a named action and consumes effects. Impact: this region is the adapter's host setup instruction, so it sends a host author to build a second binding store that nothing reads. It also contradicts the Design region in resend-receiver.cs and the Notes in work.md. Fix: reword the sentence to say that hosts register InboundMailModule with PostgreSQL, issue replies through InboundInbox, and supply IResendInboxHandler for verified sender credentials, named-action authorization and idempotent effects. Keep the ProviderId sentence. Comment-only edit. Recurrence: none proposed; no check can compare this prose with the interface.

## Reviewer summary

Round 2 review of 85ba94401, effort 3, general axis. The scope was the change since round 1 (c7c87d28e): the M1/M2 fix commit, and the merge with master that moves reply binding into the shared inbox.

M1 and M2 are fixed. One new finding is open.

M3 (nit): the Design region in resend-inbound-module.cs still tells hosts that IResendInboxHandler supplies "their stored reply bindings". After the merge the inbox stores and resolves those bindings, and the handler supplies the verified sender credential, the named-action authorization and idempotent effects. This needs a comment-only edit.

I found no behaviour defect in the merge. The accepted local part now goes through the inbox's own token lookup. That adds expiry and single use, and authorization runs when the action is consumed. Provider-scoped replay and SPF evidence survived the merge. No test was weakened.

I ran no build, test suite, audit or targeted command; this was a read of the diff and the recorded results. After the merge, the implementer recorded a clean build, an audit with 0 failures, and five mail test selections. The architecture conformance and release-package tests were last recorded before the merge. The merge adds no adapter dependency edge and no packable project, so I raise no finding and leave that recheck to CI.

The restatement matches the task, so I recorded no misread. I left work.md unchanged. The review disposition still has to go into its Results once M3 closes.

## Reviewer detail

fix pass needed for open findings M3
