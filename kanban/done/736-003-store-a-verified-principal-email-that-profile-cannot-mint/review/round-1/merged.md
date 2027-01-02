# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 9b93d7a0c489e6f3df2c05a8600edad5db426734..9859b0647c45521361700c64c89ea1402c6de0d4
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 1 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/libraries/timewarp-mail-inbound/timewarp-mail-inbound.csproj:10

Violation. The new ProjectReference to timewarp-mail is an edge the architecture package model refuses, so the architecture conformance test fails. Trigger (produced): any run of architecture-conformance-tests on this branch. AllowedEdges in tests/architecture/architecture-conformance-tests/architecture-package-model.cs lists MailInbound -> Modules and MailInbound -> Identity, but not MailInbound -> Mail. Confirmed with one targeted command, run because the edge was missing from the allow-list: `./bin/dev test --project architecture-conformance-tests --filter-class Solution_Given_` failed with `MailInbound -> Mail refused by PK010 at source/libraries/timewarp-mail-inbound/timewarp-mail-inbound.csproj:10`. Impact: a repository test that passed for the previous edge set is now red, and the recorded Results do not show it because this project was not run. Fix: the ceremony needs IEmailSender, so add `new("MailInbound", "Mail", <basis>)` beside the other MailInbound edges. Name a real basis, such as a constant saying that the task 736-003 ceremony mails its code through the outbound IEmailSender port. Then run that same targeted command and record the result in Results. Recurrence: the existing PK010 check already catches this; include the conformance project in the recorded validation whenever a project reference changes.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: source/libraries/timewarp-mail-inbound/inbound-mail-module.cs:2

Opportunity. Two Purpose regions no longer describe their files. (1) inbound-mail-module.cs says the module opts in to the inbox 'independently of outbound mail', but it now registers PrincipalEmailVerification, whose factory calls GetRequiredService<IEmailSender>(). Trigger: a host registers InboundMailModule without MailModule or another IEmailSender. The inbox works, but resolving PrincipalEmailVerification throws. Impact: the region tells a host author that no outbound sender is needed. (2) postgres-inbox-store.cs:2 says it persists 'delivery, effect and cursor rows', but it now also holds challenge and ceremony rows. Fix: state in the module's region that the inbox needs no outbound mail while address verification needs a registered IEmailSender, and add the verification rows to the store's Purpose. Recurrence: none beyond the Purpose region maintenance rule; no new check is warranted.

## Reviewer summary

Round 1 reviewed commit 9859b0647 against the task, the restated goal and RFC 736 Decision 3. One bug blocks the walk, and there is one documentation nit.

The ceremony itself is sound. A random code goes to the requested address. The signed-in principal enters it in the app, it expires after 15 minutes, and it is consumed in one inbox transaction. VerificationBoundary.Issue has one production caller, and it reads only stored ceremonies. Inbound trust overwrites any credential the adapter supplies. Profile.SetEmail is untouched, Issue stays internal, and the web application gets no InternalsVisibleTo. Memory and PostgreSQL storage share the existing store and its postgres gate.

The bug (M1): the change adds a project reference from timewarp-mail-inbound to timewarp-mail, but the architecture package model does not allow that edge. I ran one targeted check to confirm it: `./bin/dev test --project architecture-conformance-tests --filter-class Solution_Given_`. It failed with "MailInbound -> Mail refused by PK010 at timewarp-mail-inbound.csproj:10". The implementer's recorded tests did not include this project.

The nit (M2): two Purpose regions no longer match the code.

I ran no build, full test run, audit or hooks. The PostgreSQL restart path was checked by reading only; the implementer's record leaves it to CI. The restated goal matches the task, so I recorded no misread. The review is not disposed yet, so I did not add a disposition to Results.

Follow-up for whoever adds the in-app endpoint: RequestAsync has no rate limit, so the host must limit how often a signed-in user can send codes.

## Reviewer detail

fix pass needed for open findings M1, M2
