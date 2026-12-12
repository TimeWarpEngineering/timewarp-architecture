# Review framework — task 603

**Date:** 2026-12-11
**Host task:** kanban/in-progress/603-let-a-linked-person-revoke-an-approved-agent-link/
**Diff scope:** branch `task/603-let-a-linked-person-revoke-an-approved-agent-link` vs merge-base `8a7e0358aafb9772d3b9895583f243c6606488cb` (master). Four commits, 1871 lines. Product diff is the agent-link revoke transition, contract, handler, page, bearer credential check, and `AddAgentHumanLinkRevokedAt` migration.
**Plan / brief:** task.md Description, Requirements, Acceptance criteria, and `## Goal (implementer restatement)`. A linked human can revoke an approved link, and can also revoke that agent's keys only when no other human holds an approved link.
**Effort:** 3 (general only; by-diff budget, no specialist axes)
**Reviewer roster:** general
**Session IDs:** review oracle Grok round 1 `01a265db-9fdc-7b50-8d26-93519142aadc` (2026-12-11). Review oracle Grok round 2 `01a265e7-0b59-75d0-9209-ab815c92a028` (2026-12-11). Review oracle Grok round 3 `01a26740-5961-78d2-a846-5e084d407ae3` (2026-12-12). Implementer session is on task.md.

## Budget (by-diff)

- Lines changed: 2144
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Checks this round

- Goal restatement against the original task (misread would go under `## Learnings`)
- Product pages in `evidence/agent-links-page.png` and `evidence/agent-links-page-revoked.png` (title, placement, copy)
- One targeted comparison: hand-written migration designer `BuildTargetModel` against `PostgresDbContextModelSnapshot.BuildModel` (suspected drift from the noted scaffolder failure). The model bodies match.

## Round 2

Re-review after the M1 fix. Same branch and merge-base. Scope adds commit `451a99d6e` (success-bar plural, page tests, kitchen notes). No specialist axes. No full build, test, or audit. M1 re-verified by reading `KeysRevokedBody` and the two page tests. Product path re-read against the task and the goal restatement. Screenshots judged again. No new findings.

## Round 3

Re-review after the CI fix (`ed29e6ec5`) and the audit / suppression commits since round 2. Same branch and merge-base. By-diff line count is 2144. No specialist axes. No full build, test, or audit. M1 re-verified by reading `KeysRevokedBody` and the two page tests. The rotation test still asserts one active key and adds a 401 on the old token; `## Results` records why. Product path re-read against the task and the goal restatement. Screenshots judged again. No new findings. The goal restatement matches the task.
