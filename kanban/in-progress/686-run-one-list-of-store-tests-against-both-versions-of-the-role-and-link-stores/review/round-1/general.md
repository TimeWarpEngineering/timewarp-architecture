# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1131fca847106334a2fab08e8ae62e25c1781956..871c1f9b63bd96eb350590ef8e98fb90bb4c2d11
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/container-apps/web/features/agent-links/ef-agent-human-link-store-infrastructure.cs:97

Violation. The two link stores fail differently when an update moves a link onto an occupied open pair, and no shared case covers it. Trigger (produced by a race): AgentLinkMergeStep lists the open links, the agent's RequestAgentHumanLink then adds an open link to the target human, and the step's UpdateAsync transfers the winner onto that pair. The new in-memory EnsureUniqueOpenPair call in UpdateUnderLockAsync throws InvalidOperationException. The EF UpdateUnderLockAsync calls SaveChangesAsync with no unique-violation mapping, so the caller gets DbUpdateException; only AddUnderLockAsync maps 23505. Impact: this change adds a new difference between the stores, while the task asks for shared coverage of duplicates and for matching behavior. Results claims open-pair uniqueness on transfer, but no test on either store proves it. Fix: in EF UpdateUnderLockAsync, catch DbUpdateException when IsUniqueViolation, detach the stored entry and throw the same InvalidOperationException as Add. Add a shared case to AgentHumanLinkStoreCases with wrappers in both suites: two open links from one agent to two humans, transfer one onto the other's human, expect InvalidOperationException and both stored rows unchanged. Recurrence: the shared case plus the new wrapper coverage check.

### M2 — Severity: nit — Status: open

- Location: kanban/in-progress/686-run-one-list-of-store-tests-against-both-versions-of-the-role-and-link-stores/work.md:40

Opportunity. The recorded validation does not cover two parts of the change. (1) AGENTS.md lists `dev template-smoke` as a gate when template output changes. This change edits shipped source under source/container-apps/web and adds shipped files under tests/common/timewarp-testing and web-infrastructure-tests, but Results records no smoke run. (2) The EF update replay moved into AgentHumanLink.ApplyUpdate. The existing tests that drive it through an account merge, including Link_collisions_preserve_only_the_winning_original_grant in tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs, are not in the list of files run. Impact: a break in the generated app or in the merge path would first show in CI. Fix: run `./bin/dev template-smoke` and `./bin/dev test tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs`, then record both results under How to validate. Recurrence: CI's template smoke and test jobs already cover both.

### M3 — Severity: nit — Status: open

- Location: source/container-apps/web/features/agent-links/agent-human-link-domain.cs:62

Opportunity. The Design rationale did not move with the code. ApplyUpdate now lives in the domain class and is shared by both stores, but that file's Design region mentions neither ApplyUpdate nor Snapshot. The reason for passing DateTimeOffset.MinValue as `now` to SetGrant is still only in the Design region of ef-agent-human-link-store-infrastructure.cs (the task 409 grant replay note), which no longer contains that code. Also unstated: ApplyUpdate silently ignores a status change that is not Pending to Approved, Pending to Denied or Approved to Revoked, which the new shared case Update_cannot_skip_approval_to_revoke_pending_link now pins. Trigger: a reader edits the domain method and sees an unexplained MinValue and a silent no-op. Impact: the expiry guard could be 'fixed' in a way that breaks saves that cross the expiry instant. Fix: move the grant replay note to the domain Design region, add one line on ignored transitions and on Snapshot, and leave a short pointer in the EF store. Recurrence: none needed beyond the Design region.

## Reviewer notes

Reviewed the full diff, both role stores, both link stores, the link domain class and its generated partial, the merge step and merge boundary, the link handlers, the Postgres write guard and retry policy, the account contract suite, and the template exclusions. The implementer restatement matches the task, so no misread was recorded.

What holds: the in-memory link store now stores and returns snapshots and replaces entries under its lock, so lock-free readers never see a partial change. ApplyUpdate is the former EF replay moved without a behavior change, and both stores call it. No handler relies on the old live object; each one finds, mutates and calls UpdateAsync. The delegation tests were adjusted to save explicitly, which corrects their reliance on the fault and does not weaken them. The removed role and link tests are covered by shared cases, and the EF-only checks for version, child rows and invariants remain. The coverage check compares declared static wrappers with the public instance cases, and it fails if a whole account group has no fixture. All 41 account cases have wrappers in both suites. The new web test files are excluded with the rest of web-infrastructure-tests when postgres or web is off. RR-authz-03 is listed in Results as separate, as the task asked, and the missing remove operation on the link store is noted.

What does not hold: updating a link onto an occupied open pair throws different exception types in the two stores and has no shared case (M1). Two smaller gaps are the unrecorded template smoke and account-merge runs (M2) and Design text left behind in the EF store (M3).

The conclusions come from reading the code and the recorded results. No gate or targeted command was run.
