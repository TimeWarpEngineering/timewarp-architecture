# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 871c1f9b63bd96eb350590ef8e98fb90bb4c2d11..c2204cbccc9164f53be1323ab4d2628c94221ffd
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/container-apps/web/features/agent-links/ef-agent-human-link-store-infrastructure.cs:100

Violation, now fixed. The two link stores failed differently when an update moved a link onto an occupied open pair: in-memory threw InvalidOperationException and EF let DbUpdateException escape. EF AddUnderLockAsync and UpdateUnderLockAsync now both save through SaveLinkAsync, which maps the unique violation to InvalidOperationException and detaches the tracked entry. The shared case Transfer_to_an_occupied_pair_preserves_both_links has a wrapper in both suites and checks the human and status of both stored links after the rejected transfer. The wrapper coverage check prevents either wrapper from being dropped.

### M2 — Severity: nit — Status: fixed

- Location: kanban/in-progress/686-run-one-list-of-store-tests-against-both-versions-of-the-role-and-link-stores/work.md:53

Opportunity, now fixed. The recorded validation omitted the template smoke gate and the account-merge tests. The Round 1 fixes section of work.md now records passing runs of ./bin/dev template-smoke and account-merge-tests.cs, along with both store contract suites, a clean build and the audit.

### M3 — Severity: nit — Status: fixed

- Location: source/container-apps/web/features/agent-links/agent-human-link-domain.cs:10

Opportunity, now fixed. The design rationale had stayed in the EF store after ApplyUpdate moved to the domain class. The domain Design region now covers Snapshot, the ignored status changes and why the grant replay passes DateTimeOffset.MinValue. The EF store's Design region points to AgentHumanLink.ApplyUpdate.

## Reviewer notes

Reviewed the fix delta 256f020df..c2204cbcc: the EF link store, the domain Design region, the new shared case with its two wrappers, and the updated work.md record. Also read the in-memory link store, PrincipalWriteGuard, EfMergeBoundary, AgentLinkMergeStep and both callers of AccountMerger.MergeAsync.

The shared save helper keeps the earlier insert behavior and gives transfers the same error mapping. On a failed transfer it detaches the stored row, so a later save on the same context cannot retry the rejected change. The exception message names the target human, as the in-memory store's does. Concurrency conflicts are not caught by the unique-violation filter, so the merge boundary still maps them to ConcurrencyConflictException. Both merge callers already catch InvalidOperationException and return AccountNotMergeable.

The new test asserts the exception type and the unchanged state of both links on each store. No assertion or check was weakened. The comments match the code. The recorded results cover the delta. No new findings, and M1, M2 and M3 are fixed.
