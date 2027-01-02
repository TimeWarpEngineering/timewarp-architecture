# Review round 3 — general

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 291c88cf1c221c2ad764ac0b29180c0fa9297285..e5df7413e55d56ed6e6a65bae0cb830b48289ba2
- Round: 3
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: tests/architecture/architecture-conformance-tests/architecture-package-model.cs:172

Violation, fixed in round 2 and still fixed after the merge. The ProjectReference from timewarp-mail-inbound to timewarp-mail was an edge the architecture package model refused (PK010). The model still allows MailInbound -> Mail with the task 736-003 basis, and the merge added no new project reference.

### M2 — Severity: nit — Status: fixed

- Location: source/libraries/timewarp-mail-inbound/inbound-mail-module.cs:2

Opportunity, fixed in round 2 and unchanged by the merge. The module's Purpose region says the inbox works without outbound mail and address verification needs a registered IEmailSender. The PostgreSQL store's Purpose region names the verification rows.

### M3 — Severity: nit — Status: wontfix

- Location: tests/architecture/architecture-conformance-tests/architecture-package-model.cs:172

Opportunity. AllowedEdges lists MailInbound -> Mail twice, at line 169 (RFC 736 Decision 2, from 736-002) and line 172 (MailVerificationBasis, from this task). Trigger (produced): both branches added the same edge and the merge kept both lines. Impact: removing one entry later would not withdraw the permission, because the other still grants it. Nothing fails today. I ran one targeted command, `./bin/dev test --project architecture-conformance-tests --filter-class Model_Given_`, because fix pass 3 recorded no conformance run and the definition validator might have refused a duplicate. It passed. Fix: keep one entry whose basis names both reasons. Recurrence: a Model_Given_ assertion that client and supplier pairs are distinct. Wontfix rationale: both reasons are true, the model validates, and the duplicate changes no verdict, so it does not justify another fix pass. Delete one entry the next time this list is edited.

## Reviewer notes

Reviewed the delta d7fecc355..e5df7413e: the merge commit 01498bb13 with its conflict resolution, the merged inbox, reply-token and verification code, the changed tests, the architecture package model, and the fix pass 3 record.

Correctness: Correlate clears the adapter's token facts and overwrites its credential with one resolved from stored ceremonies. Once a token row is found, it resolves again with the token's principal before TokenIsBound runs. Removing the old Resolve call from Record is therefore right, because Correlate covers every path. A tokenless mailbox shared by several principals still resolves to nothing. An unbound rewritten reply returns the tokenless decision, and a spent or expired token returns Invalid. Issue keeps its single production caller, and the store's internal property exposes nothing to the web application.

Tests: reply-token-tests and the shared replay case now run the real request and confirm ceremony instead of issuing credentials by hand. They cover another principal confirming the same mailbox, a different address of the same principal, both lookup paths, and a spent token after restart. No assertion was weakened. The equality check between the two lookup paths became explicit checks of hash, principal and disposition on each path.

Dependency edges: the merge left a duplicate MailInbound -> Mail entry (M3). One targeted model check passed, so it is harmless and recorded as wontfix.

Record: fix pass 3 covers the build, the three mail-inbound runfiles and the audit. It leaves the PostgreSQL restart case to CI, which was still pending when I checked. The goal restatement matches the task. Concluded that nothing is open.
