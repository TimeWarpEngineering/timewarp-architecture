# Review framework

## Budget (by-diff)

- Lines changed: 2641
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Round 1 framework (review oracle)

**Date:** 2026-12-12
**Host task:** kanban/in-progress/604-bind-agent-tokens-to-the-agent-key-and-keep-the-key-in-the-os-keychain/
**Diff scope:** branch `task/604-bind-agent-tokens-to-the-agent-key-and-keep-the` vs merge-base `2950caa3b` (commit e86d5ea8f plus kanban commits)
**Plan / brief:** task.md `## Goal (implementer restatement)` and `## Requirements`: RFC 9449 DPoP binding on every agent token, CLI proof signing and OS-keychain custody with 0600 file fallback, MCP `agent_authentication` tool, docs.
**Effort:** 3 (by-diff budget), roster axis general
**Reviewer roster:** general (review oracle, Claude Opus 5.5)
**Session IDs:** review oracle session under `ganda task work` (Claude Code, print mode)

### Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit. Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading
  the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to
  the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the
  command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`

## Round 2 framework (review oracle)

**Date:** 2026-12-12
**Diff scope:** fix delta `b11d60798` (round-1 fix pass) plus kanban commit `a7264d502`; re-verify M1–M8 and scan the delta for new defects
**Effort:** 3 (by-diff budget, 993 lines), roster axis general
**Reviewer roster:** general (review oracle, Claude Opus 5.5)
**Session IDs:** review oracle round 2 under `ganda task work` (Claude Code, print mode)
**Ground rules:** same as round 1; round-1 files are frozen

## Round 3 framework (review oracle)

**Date:** 2026-12-12
**Diff scope:** merge commit `347be4600` (origin/master `7e9277254` into the branch; conflict resolutions read via `git show --remerge-diff`) plus kanban commit `536d49ed5`; agent-token callers master added since base `2950caa3b`; re-verify M1–M8
**Effort:** 3 (by-diff budget, 2641 lines), roster axis general
**Reviewer roster:** general (review oracle, Claude Opus 5.5)
**Session IDs:** review oracle round 3 under `ganda task work` (Claude Code, print mode)
**Ground rules:** same as round 1; round-1 and round-2 files are frozen. The one targeted command was `./bin/dev test source/container-apps/web/features/agentic-checkout/credit-pack-checkout-tests.cs`, run to confirm M9
