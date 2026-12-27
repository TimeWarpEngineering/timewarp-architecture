# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 871c1f9b63bd96eb350590ef8e98fb90bb4c2d11..c2204cbccc9164f53be1323ab4d2628c94221ffd
- Round: 2
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 1 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 2 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/agent-links/ef-agent-human-link-store-infrastructure.cs:100

Violation, now fixed. The two link stores failed differently when an update moved a link onto an occupied open pair: in-memory threw InvalidOperationException and EF let DbUpdateException escape. EF AddUnderLockAsync and UpdateUnderLockAsync now both save through SaveLinkAsync, which maps the unique violation to InvalidOperationException and detaches the tracked entry. The shared case Transfer_to_an_occupied_pair_preserves_both_links has a wrapper in both suites and checks the human and status of both stored links after the rejected transfer. The wrapper coverage check prevents either wrapper from being dropped.

### M2 — Severity: nit — Status: fixed

- Axis: general
- Location: kanban/in-progress/686-run-one-list-of-store-tests-against-both-versions-of-the-role-and-link-stores/work.md:53

Opportunity, now fixed. The recorded validation omitted the template smoke gate and the account-merge tests. The Round 1 fixes section of work.md now records passing runs of ./bin/dev template-smoke and account-merge-tests.cs, along with both store contract suites, a clean build and the audit.

### M3 — Severity: nit — Status: fixed

- Axis: general
- Location: source/container-apps/web/features/agent-links/agent-human-link-domain.cs:10

Opportunity, now fixed. The design rationale had stayed in the EF store after ApplyUpdate moved to the domain class. The domain Design region now covers Snapshot, the ignored status changes and why the grant replay passes DateTimeOffset.MinValue. The EF store's Design region points to AgentHumanLink.ApplyUpdate.

## Reviewer summary

Round 2 review of c2204cbcc, covering the fix delta since 256f020df. All three round 1 findings are fixed and I found no new ones.

- M1: the Postgres link store now saves inserts and transfers through one helper. It turns a unique violation into the same InvalidOperationException the in-memory store throws, and stops tracking the rejected row. A new shared case runs on both stores and checks that both links are unchanged after the rejected transfer.
- M2: work.md now records passing runs of the template smoke and the account-merge tests.
- M3: the domain class's Design region now explains Snapshot, the ignored status changes and the grant replay. The Postgres store points to it.

The implementer's restatement matches the task, plus the round 1 fixes, so there is no misread to record.

I also checked the two callers that merge accounts. Both already catch InvalidOperationException, so a transfer conflict would now return a handled problem response instead of an unhandled database error.

This was a read-only review: I ran no build, tests, audit or targeted command, and relied on the results recorded in work.md. I added a review disposition section under Results in work.md and left it unstaged for the host. The rule against saving from an old copy (RR-authz-03) remains a separate change, as the task asks.
