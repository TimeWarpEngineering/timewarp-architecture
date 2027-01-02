# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 7cdb0e5fda8a5541a73ae2c037d8bb321d92d042..ee7895335d70d5b1e9e85adb649d10304900bf20
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 3 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/libraries/timewarp-mail-inbound/timewarp-mail-inbound.csproj:10

Violation. The new ProjectReference to timewarp-mail is an edge the architecture package model does not allow. Trigger (produced): the model in tests/architecture/architecture-conformance-tests/architecture-package-model.cs is an allow-list, and its Design region says an edge no Depends names is refused (PK010). Lines 167-168 allow MailInbound only to Modules and Identity, and this change does not touch the file. Impact: Solution_Given_.Check_Should_FindNoRefusedEdge should fail in CI. The recorded Results list only the mail and Postgres test files, so the gap was not seen. I read this from the model and did not run the test. Fix: add new("MailInbound", "Mail", <basis>) to AllowedEdges with a basis that names RFC 736 Decision 2 (the inbox issues the outbound Reply-To). Then run the architecture-conformance-tests project and record the result in work.md. Recurrence: that existing conformance test is the check; run it whenever a ProjectReference changes.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: source/libraries/timewarp-mail-inbound/reply-token.cs:126

Violation. On the rewritten-address path, In-Reply-To or References selects a token row before the recipient hash and principal are checked. The task and RFC 736 Decision 2 say those headers may select the row only when the stored hash matches and the stored PrincipalId equals the verified principal. Correlate tests ConsumedBy and ExpiresAt first and returns Invalid, and TokenIsBound runs only afterwards. Trigger (produced): a different verified person replies to a thread whose parent is our action mail, the address was rewritten, and the message is read by mailbox scan. While the token is live the result is Absent, so Decide returns UntrustedText. Once the token is spent or expired the same reply is Invalid, so it is Rejected and its text is dropped. Impact: an unbound header changes the trust result, and legitimate mail is lost depending on token age. Fix: read the row, build boundDecision, and when the path is not direct and TokenIsBound is false return Absent before the consumed and expiry check. Keep Invalid for a direct id and for a bound rewritten reply. Recurrence: add cases to Reply_Should_BindBothLookupPathsToTheStoredRecipient for an unbound rewritten reply to a consumed token and to an expired token, both expecting Absent.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: source/libraries/timewarp-mail-inbound/reply-token.cs:43

Violation. Mail returned by IssueReply cannot be sent through Resend. IssueReply fabricates a Message-Id when the caller gives none, and source/libraries/timewarp-mail-resend/resend-transport.cs:34 throws InvalidOperationException for any message whose MessageId is not null. Trigger (produced): call IssueReply, then send the result with the Resend adapter, one of the two live transports in this repo. Task 736-004 makes Resend the first inbound webhook adapter, and NamedAction is webhook-only. Impact: the reply loop cannot send its own request on that provider. work.md Notes records the restriction but leaves it with no follow-up. Fix: when the caller supplies no Message-Id, leave it null on the returned message and on the token row. Direct-id correlation does not need it. Add one method that stores EmailSendResult.MessageId on the row and writes the replyParent index after the send. ReplyBinding then needs a stable per-token idempotency key that does not depend on Message-Id (see M4). Recurrence: a test that an issued message with no caller-supplied Message-Id keeps MessageId null, and that recording the send result enables the rewritten lookup.

### M4 — Severity: suggestion — Status: open

- Axis: general
- Location: source/libraries/timewarp-mail-inbound/inbound-inbox.cs:8

Opportunity. Two Design regions give consumers different idempotency keys. inbound-inbox.cs still says consumers use (EffectKey, Disposition). reply-token.cs says named-action writes use the outbound Message-Id. Only the second is safe for a named action. Trigger (produced): the host commits the external command, then crashes before the inbox commit, so the token is still unspent. A second reply with a different Message-Id is then processed first under a different EffectKey, and the action runs again. Impact: a host that follows the inbox Design region runs a single-use action twice. Fix: change the inbound-inbox.cs Design text to say a NamedAction is keyed by the token, and (EffectKey, Disposition) applies to the other dispositions. Better, put one IdempotencyKey on InboxWork, computed by the inbox as the token key for NamedAction and the effect key plus disposition otherwise, so the host has no choice to make. Recurrence: that single property replaces both prose rules.

### M5 — Severity: suggestion — Status: open

- Axis: general
- Location: source/libraries/timewarp-mail-inbound/inbound-inbox.cs:59

Opportunity. The command policy on Replay is an optional argument, and omitting it destroys valid actions silently. Trigger (produced by a one-argument omission): a host calls Replay(retrieve, consume) and an authentic bound NamedAction arrives. authorize?.Invoke(...) == true is false, so Consume demotes the evidence to Rejected, marks the effect Consumed and clears the webhook row's pending flag. Impact: failing closed is right, but the reply is finalised as Rejected with no error, and a later Replay with the policy does not recover it. Fix: make authorize a required, null-checked parameter of Replay and Consume and update the test callers. A policy that returns false should still reject. Recurrence: the required parameter makes the omission a compile error.

## Reviewer summary

I reviewed commit ee7895335 against the task and RFC 736 Decision 2. The implementer restatement matches the task, so there is no misread to record. Minting, case-insensitive lookup, recipient-hash binding on the direct path, and single-use named-action consumption in the same commit as the effect are all correct. Five findings are open.

M1: the new project reference from Mail.Inbound to Mail is missing from the architecture allow-list. The conformance test should refuse it, and the recorded Results never ran that test.

M2: a threading header selects a spent or expired token before the recipient binding is checked. A reply from someone else then becomes Invalid instead of Absent, and its text is lost.

M3: IssueReply always sets a Message-Id, and the Resend transport rejects any message that has one. No issued reply can therefore go out through Resend, which is the first planned inbound provider.

M4: two Design regions tell consumers to use different idempotency keys, and the older one allows a named action to run twice after a crash.

M5: leaving out the optional policy argument permanently discards an authorised action without an error.

I ran no build, test or audit. All findings come from reading the code, the recorded Results and the RFC. I wrote no files.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5
