# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: ee7895335d70d5b1e9e85adb649d10304900bf20..549f693b1224d7ede9bbad7a1b5565c22764eced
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
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/architecture/architecture-conformance-tests/architecture-package-model.cs:167

Violation, fixed. The ProjectReference from MailInbound to Mail was missing from the architecture allow-list. The model now has new("MailInbound", "Mail", ...) with RFC 736 Decision 2 as its basis. The recorded Results list architecture-conformance-tests as passed, including Check_Should_FindNoRefusedEdge.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-mail-inbound/reply-token.cs:180

Violation, fixed. On a rewritten address, a threading header could turn an unbound reply Invalid once the token was spent or expired. Correlate now builds the bound decision and returns Absent for an unbound rewritten reply before it checks consumption and expiry. A direct id and a bound rewritten reply still return Invalid. Reply_Should_BindBothLookupPathsToTheStoredRecipient covers the consumed and expired cases.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-mail-inbound/reply-token.cs:43

Violation, fixed. IssueReply invented a Message-Id, which the Resend transport rejects. It now keeps the caller's value or leaves it null. RecordReplySend stores the Message-Id from an accepted send and writes the replyParent index in one commit. It can be repeated with the same id, and it refuses an unknown address, a different recipient or a conflicting id. Tests assert the null Message-Id and the rewritten lookup after recording.

### M4 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-mail-inbound/inbound-delivery.cs:67

Opportunity, fixed. Two Design regions gave consumers different idempotency keys. InboxWork.IdempotencyKey now supplies one key: the token's random ActionKey for a NamedAction, and the effect key plus disposition otherwise. Both Design regions agree with it. Action_Should_KeepOneKeyAcrossInterruptedRepliesAndLateParentRecording proves the key is the same across two effects after an interrupted consume.

### M5 — Severity: suggestion — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-mail-inbound/inbound-inbox.cs:60

Opportunity, fixed. The command policy was optional, and omitting it silently discarded valid actions. authorize is now a required, null-checked parameter of Replay and Consume, and null throws before any row changes. A policy that returns false still rejects the action. All callers are updated and tests cover null on both methods.

## Reviewer summary

I reviewed the fix pass for M1 to M5 at commit 549f693b1. All five findings are fixed and I found no new defects, so the disposition is clean.

M1: the architecture model now allows the MailInbound to Mail project reference and cites RFC 736 Decision 2. The recorded results say the conformance test passed.

M2: on a rewritten address, the principal and recipient hash are now checked before expiry or consumption. A reply from someone else to a spent or expired token is Absent, so its text is no longer dropped as Invalid. Tests cover both cases.

M3: IssueReply no longer invents a Message-Id, so the Resend transport accepts issued mail. The new RecordReplySend method stores the Message-Id the transport assigns and enables the threading lookup.

M4: consumers now have one InboxWork.IdempotencyKey. A named action keeps the same key across competing replies and retries.

M5: the command policy is now a required, null-checked argument on Replay and Consume.

The implementer restatement matches the task, so there is no misread to record. I ran no build, test or audit; this rests on reading the code and the recorded results. I added a review disposition section to Results in work.md and left it unstaged.

Two things to know:
- If a host sends mail but crashes before calling RecordReplySend, replies to the original address still work, but replies whose address was rewritten cannot be matched. The work.md notes already accept direct-only replies when no Message-Id is recorded.
- The recorded test line says six selections passed, but the command lists five files. The listed files cover the change, so I did not raise it as a finding.
