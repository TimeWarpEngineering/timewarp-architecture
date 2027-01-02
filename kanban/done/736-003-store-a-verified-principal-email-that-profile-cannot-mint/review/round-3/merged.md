# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: 291c88cf1c221c2ad764ac0b29180c0fa9297285..e5df7413e55d56ed6e6a65bae0cb830b48289ba2
- Round: 3
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 1 | 1 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: tests/architecture/architecture-conformance-tests/architecture-package-model.cs:172

Violation, fixed in round 2 and still fixed after the merge. The ProjectReference from timewarp-mail-inbound to timewarp-mail was an edge the architecture package model refused (PK010). The model still allows MailInbound -> Mail with the task 736-003 basis, and the merge added no new project reference.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: source/libraries/timewarp-mail-inbound/inbound-mail-module.cs:2

Opportunity, fixed in round 2 and unchanged by the merge. The module's Purpose region says the inbox works without outbound mail and address verification needs a registered IEmailSender. The PostgreSQL store's Purpose region names the verification rows.

### M3 — Severity: nit — Status: wontfix

- Axis: general
- Location: tests/architecture/architecture-conformance-tests/architecture-package-model.cs:172

Opportunity. AllowedEdges lists MailInbound -> Mail twice, at line 169 (RFC 736 Decision 2, from 736-002) and line 172 (MailVerificationBasis, from this task). Trigger (produced): both branches added the same edge and the merge kept both lines. Impact: removing one entry later would not withdraw the permission, because the other still grants it. Nothing fails today. I ran one targeted command, `./bin/dev test --project architecture-conformance-tests --filter-class Model_Given_`, because fix pass 3 recorded no conformance run and the definition validator might have refused a duplicate. It passed. Fix: keep one entry whose basis names both reasons. Recurrence: a Model_Given_ assertion that client and supplier pairs are distinct. Wontfix rationale: both reasons are true, the model validates, and the duplicate changes no verdict, so it does not justify another fix pass. Delete one entry the next time this list is edited.

## Reviewer summary

Round 3 reviewed the delta since round 2 (d7fecc355..e5df7413e). That delta is the merge of origin/master 291c88cf1, which brought in the 736-002 reply tokens, plus its conflict resolution. I found no bugs, and nothing is open.

The merge is correct. Reply correlation now looks up the sender credential from the stored ceremonies, first with no token and again once a token row is found. It does this before the check on rewritten replies. A credential or token fact supplied by the mail adapter is always overwritten. A token selects its own principal even when several principals confirmed the same mailbox. An unbound rewritten reply falls back to tokenless handling.

The tests changed from hand-issued credentials to the real confirmation ceremony, which makes them stricter. VerificationBoundary.Issue still has one production caller, and the web application still gets no InternalsVisibleTo.

I recorded one new nit, M3, as wontfix. The merge left two MailInbound -> Mail entries in the architecture package model, one from each task. Fix pass 3 did not record a conformance run, so I ran one targeted command to see whether the duplicate breaks the model: `./bin/dev test --project architecture-conformance-tests --filter-class Model_Given_`. It passed.

M1 and M2 remain fixed. The restated goal matches the task, so there is no misread to record. I updated the review disposition in work.md Results to accepted-exceptions and left the file unstaged for the host.

I ran no build, full test run, audit or hooks. CI on PR #958 was still running when I checked: fast, integration, publish and template-smoke were all pending, on merge commit 01498bb13. The PostgreSQL restart case has not been run locally on the merged code, so the integration job is its only proof.

Follow-up, not a finding: RequestAsync has no rate limit, so whoever adds the in-app endpoint must limit how often a signed-in user can send codes.
