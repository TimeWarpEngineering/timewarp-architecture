# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 1131fca847106334a2fab08e8ae62e25c1781956..871c1f9b63bd96eb350590ef8e98fb90bb4c2d11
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
| nit | 2 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/container-apps/web/features/agent-links/ef-agent-human-link-store-infrastructure.cs:97

Violation. The two link stores fail differently when an update moves a link onto an occupied open pair, and no shared case covers it. Trigger (produced by a race): AgentLinkMergeStep lists the open links, the agent's RequestAgentHumanLink then adds an open link to the target human, and the step's UpdateAsync transfers the winner onto that pair. The new in-memory EnsureUniqueOpenPair call in UpdateUnderLockAsync throws InvalidOperationException. The EF UpdateUnderLockAsync calls SaveChangesAsync with no unique-violation mapping, so the caller gets DbUpdateException; only AddUnderLockAsync maps 23505. Impact: this change adds a new difference between the stores, while the task asks for shared coverage of duplicates and for matching behavior. Results claims open-pair uniqueness on transfer, but no test on either store proves it. Fix: in EF UpdateUnderLockAsync, catch DbUpdateException when IsUniqueViolation, detach the stored entry and throw the same InvalidOperationException as Add. Add a shared case to AgentHumanLinkStoreCases with wrappers in both suites: two open links from one agent to two humans, transfer one onto the other's human, expect InvalidOperationException and both stored rows unchanged. Recurrence: the shared case plus the new wrapper coverage check.

### M2 — Severity: nit — Status: open

- Axis: general
- Location: kanban/in-progress/686-run-one-list-of-store-tests-against-both-versions-of-the-role-and-link-stores/work.md:40

Opportunity. The recorded validation does not cover two parts of the change. (1) AGENTS.md lists `dev template-smoke` as a gate when template output changes. This change edits shipped source under source/container-apps/web and adds shipped files under tests/common/timewarp-testing and web-infrastructure-tests, but Results records no smoke run. (2) The EF update replay moved into AgentHumanLink.ApplyUpdate. The existing tests that drive it through an account merge, including Link_collisions_preserve_only_the_winning_original_grant in tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs, are not in the list of files run. Impact: a break in the generated app or in the merge path would first show in CI. Fix: run `./bin/dev template-smoke` and `./bin/dev test tests/container-apps/web/web-infrastructure-tests/account-merge-tests.cs`, then record both results under How to validate. Recurrence: CI's template smoke and test jobs already cover both.

### M3 — Severity: nit — Status: open

- Axis: general
- Location: source/container-apps/web/features/agent-links/agent-human-link-domain.cs:62

Opportunity. The Design rationale did not move with the code. ApplyUpdate now lives in the domain class and is shared by both stores, but that file's Design region mentions neither ApplyUpdate nor Snapshot. The reason for passing DateTimeOffset.MinValue as `now` to SetGrant is still only in the Design region of ef-agent-human-link-store-infrastructure.cs (the task 409 grant replay note), which no longer contains that code. Also unstated: ApplyUpdate silently ignores a status change that is not Pending to Approved, Pending to Denied or Approved to Revoked, which the new shared case Update_cannot_skip_approval_to_revoke_pending_link now pins. Trigger: a reader edits the domain method and sees an unexplained MinValue and a silent no-op. Impact: the expiry guard could be 'fixed' in a way that breaks saves that cross the expiry instant. Fix: move the grant replay note to the domain Design region, add one line on ignored transitions and on Snapshot, and leave a short pointer in the EF store. Recurrence: none needed beyond the Design region.

## Reviewer summary

Round 1 review of 871c1f9b6 against master, as one general axis. The change does most of what the task asks. Six role cases and six link cases run on both the in-memory and Postgres stores. A coverage check fails when a wrapper is missing, and it also covers all 41 account cases. The in-memory link store no longer hands out its live object and now shares the Postgres store's update logic. The implementer's restatement matches the task, so there is no misread to record.

Three findings are open:
- M1 (bug): the in-memory store now rejects moving a link onto a human who already has an open link with the same agent, but it throws a different exception type than the Postgres store. No shared case covers this.
- M2 (nit): the recorded validation omits the template smoke gate and the account-merge tests that exercise the refactored Postgres update path.
- M3 (nit): the explanation of the update replay stayed in the Postgres store's Design region after the code moved to the domain class.

I reviewed by reading only. I ran no build, tests or audit, and no targeted command. M1 comes from reading both stores, the write guard and the retry policy. The recorded results show a clean build, 37 passing test selections, a passing audit and a demonstrated missing-wrapper failure. I edited no files.

## Reviewer detail

fix pass needed for open findings M1, M2, M3
