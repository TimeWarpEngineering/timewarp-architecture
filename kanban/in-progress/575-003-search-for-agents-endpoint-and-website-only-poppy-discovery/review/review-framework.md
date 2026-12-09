# Review framework

## Budget (by-diff)

- Lines changed: 260
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Framework — task 575-003

**Date:** 2026-12-09
**Host task:** kanban/in-progress/575-003-search-for-agents-endpoint-and-website-only-poppy-discovery/
**Diff scope:** branch `task/575-003-search-for-agents-endpoint-and-website-only-poppy` vs `master` (`git diff master...HEAD`, head 0bfea5778)
**Plan / brief:** task.md Requirements 1–5 and `## Goal (implementer restatement)`: `/.well-known/search` Markdown API backed by `IAgentSiteSearchService`, HTML `agent:` metas and the Markdown front matter, website-only `/.well-known/poppy.json`, the OpenAPI exclusions, discovery docs, and tests.
**Effort:** 3 (by-diff budget)
**Reviewer roster:** general
**Session IDs:** reviewer claude (Opus 5.5, claude-opus-5-5), ganda task-work review oracle, round 1

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2

**Date:** 2026-12-09
**Diff scope:** fix delta `0bfea5778..c449e1850` (commit c57a5bc35, round-1 fix pass)
**Effort:** 2 (by-diff budget, 260 lines)
**Reviewer roster:** general
**Session IDs:** reviewer claude (Opus 5.5, claude-opus-5-5), ganda task-work review oracle, round 2
