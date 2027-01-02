# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9b93d7a0c489e6f3df2c05a8600edad5db426734..9859b0647c45521361700c64c89ea1402c6de0d4
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/libraries/timewarp-mail-inbound/timewarp-mail-inbound.csproj:10

Violation. The new ProjectReference to timewarp-mail is an edge the architecture package model refuses, so the architecture conformance test fails. Trigger (produced): any run of architecture-conformance-tests on this branch. AllowedEdges in tests/architecture/architecture-conformance-tests/architecture-package-model.cs lists MailInbound -> Modules and MailInbound -> Identity, but not MailInbound -> Mail. Confirmed with one targeted command, run because the edge was missing from the allow-list: `./bin/dev test --project architecture-conformance-tests --filter-class Solution_Given_` failed with `MailInbound -> Mail refused by PK010 at source/libraries/timewarp-mail-inbound/timewarp-mail-inbound.csproj:10`. Impact: a repository test that passed for the previous edge set is now red, and the recorded Results do not show it because this project was not run. Fix: the ceremony needs IEmailSender, so add `new("MailInbound", "Mail", <basis>)` beside the other MailInbound edges. Name a real basis, such as a constant saying that the task 736-003 ceremony mails its code through the outbound IEmailSender port. Then run that same targeted command and record the result in Results. Recurrence: the existing PK010 check already catches this; include the conformance project in the recorded validation whenever a project reference changes.

### M2 — Severity: nit — Status: open

- Location: source/libraries/timewarp-mail-inbound/inbound-mail-module.cs:2

Opportunity. Two Purpose regions no longer describe their files. (1) inbound-mail-module.cs says the module opts in to the inbox 'independently of outbound mail', but it now registers PrincipalEmailVerification, whose factory calls GetRequiredService<IEmailSender>(). Trigger: a host registers InboundMailModule without MailModule or another IEmailSender. The inbox works, but resolving PrincipalEmailVerification throws. Impact: the region tells a host author that no outbound sender is needed. (2) postgres-inbox-store.cs:2 says it persists 'delivery, effect and cursor rows', but it now also holds challenge and ceremony rows. Fix: state in the module's region that the inbox needs no outbound mail while address verification needs a registered IEmailSender, and add the verification rows to the store's Purpose. Recurrence: none beyond the Purpose region maintenance rule; no new check is warranted.

## Reviewer notes

Reviewed the full product diff, the inbox, trust policy, memory and PostgreSQL stores, the outbound mail contracts, PrincipalId serialization, the template exclusions, the architecture package model, the tests, and the recorded Results.

Correctness: Confirm checks principal, expiry and a fixed-time digest, then consumes the challenge and appends the ceremony in one commit, so replay and a concurrent double submit succeed once. EmailMessage rejects malformed, multi-recipient and whitespace addresses before any code is sent or stored. Only an Accepted send creates a challenge. Resolve matches the token principal when a token is authentic, and returns nothing for a tokenless mailbox shared by several principals. Decide still re-checks the canonical address and recipient hash. PrincipalId has a fail-closed JSON converter, so the stored rows should round-trip in PostgreSQL. Verification rows are never pending and carry no effect or mailbox, so Replay, Advance and StartScan do not enumerate them.

Task fit: every checklist item is met in code. SetEmail is unchanged, Issue is internal with one production caller, no web InternalsVisibleTo was added, and durable rows sit behind the postgres gate. The restated goal matches the task.

Tests: the replay case moved from a hand-issued credential to the real ceremony, which strengthens it. Replacement, expiry, wrong principal, wrong code, reuse, shared mailbox and memory isolation are covered.

Dependency edges: the new MailInbound -> Mail reference is missing from the package model and the conformance test fails (M1). Two Purpose regions are stale (M2). Concluded that a fix pass is needed.
