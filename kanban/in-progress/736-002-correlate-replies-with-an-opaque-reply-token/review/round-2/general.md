# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: ee7895335d70d5b1e9e85adb649d10304900bf20..549f693b1224d7ede9bbad7a1b5565c22764eced
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/architecture/architecture-conformance-tests/architecture-package-model.cs:167

Violation, fixed. The ProjectReference from MailInbound to Mail was missing from the architecture allow-list. The model now has new("MailInbound", "Mail", ...) with RFC 736 Decision 2 as its basis. The recorded Results list architecture-conformance-tests as passed, including Check_Should_FindNoRefusedEdge.

### M2 — Severity: bug — Status: fixed

- Location: source/libraries/timewarp-mail-inbound/reply-token.cs:180

Violation, fixed. On a rewritten address, a threading header could turn an unbound reply Invalid once the token was spent or expired. Correlate now builds the bound decision and returns Absent for an unbound rewritten reply before it checks consumption and expiry. A direct id and a bound rewritten reply still return Invalid. Reply_Should_BindBothLookupPathsToTheStoredRecipient covers the consumed and expired cases.

### M3 — Severity: bug — Status: fixed

- Location: source/libraries/timewarp-mail-inbound/reply-token.cs:43

Violation, fixed. IssueReply invented a Message-Id, which the Resend transport rejects. It now keeps the caller's value or leaves it null. RecordReplySend stores the Message-Id from an accepted send and writes the replyParent index in one commit. It can be repeated with the same id, and it refuses an unknown address, a different recipient or a conflicting id. Tests assert the null Message-Id and the rewritten lookup after recording.

### M4 — Severity: suggestion — Status: fixed

- Location: source/libraries/timewarp-mail-inbound/inbound-delivery.cs:67

Opportunity, fixed. Two Design regions gave consumers different idempotency keys. InboxWork.IdempotencyKey now supplies one key: the token's random ActionKey for a NamedAction, and the effect key plus disposition otherwise. Both Design regions agree with it. Action_Should_KeepOneKeyAcrossInterruptedRepliesAndLateParentRecording proves the key is the same across two effects after an interrupted consume.

### M5 — Severity: suggestion — Status: fixed

- Location: source/libraries/timewarp-mail-inbound/inbound-inbox.cs:60

Opportunity, fixed. The command policy was optional, and omitting it silently discarded valid actions. authorize is now a required, null-checked parameter of Replay and Consume, and null throws before any row changes. A policy that returns false still rejects the action. All callers are updated and tests cover null on both methods.

## Reviewer notes

I reviewed the source and test delta from 781e43269 to 549f693b1. I also read the surrounding inbox, trust and store code, EmailMessage, the Resend, SMTP and development senders, the architecture package model, RFC 736 Decision 2 and the recorded Results.

All five earlier findings are fixed. The Message-Id forms built by the SMTP and development senders are accepted by CanonicalMessageId, and Resend returns either the looked-up message_id or null, which RecordReplySend handles. RecordReplySend validates before it writes, so a refused call leaves no partial state in the memory store, and the PostgreSQL store rolls back. Recording the send late does not change ActionKey, so the idempotency key stays stable. Consume re-reads the token inside its commit, so a recording between decide and consume is not lost.

The test edits follow the required policy argument and do not weaken any assertion. No caller of Replay or Consume exists outside the library and its tests. The restated goal matches the task.

I found no new defects. I ran no targeted command beyond read-only searches and git reads.
