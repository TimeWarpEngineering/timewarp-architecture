# Review framework

## Budget (by-diff)

- Lines changed: 566
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope — task 568

**Date:** 2026-12-05
**Host task:** kanban/in-progress/568-web-mcp-tool-hints-read-only-hint-and-untrusted-content-hint-on-published-tools/
**Diff scope:** branch `task/568-web-mcp-tool-hints-read-only-hint-and-untrusted` vs merge-base `1d8a500a3` (`git diff 1d8a500a3...HEAD`, head `60c6ee49e`). Product and test diff is 526 insertions / 40 deletions across 20 files. Kitchen `review/` is untracked and not part of that diff.
**Plan / brief:** task.md `## Description` (original task) and `## Goal (implementer restatement)`: WebMCP `readOnlyHint`, `untrustedContentHint`, and contract `title` / `destructiveHint` / `openWorldHint` on tools the SPA publishes.
**Effort:** 2 (by-diff budget), roster general only
**Reviewer roster:** general
**Session IDs:** review oracle round 1 — Grok, session `dfc5230c-8785-4edb-ae80-ce26dcecf78b`, ganda session `1790133`

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
