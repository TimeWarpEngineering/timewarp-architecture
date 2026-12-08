# Review framework — task 581

**Date:** 2026-12-08
**Host task:** kanban/in-progress/581-surface-actionable-x-ai-upstream-errors-in-ask-chat-ui/
**Diff scope:** branch `task/581-surface-actionable-x-ai-upstream-errors-in-ask` vs `master` (18 files changed, 708 insertions, 49 deletions)
**Plan / brief:** Surface actionable xAI upstream errors in Ask chat UI — server-side classification by HTTP status/JSON body with key-origin-aware copy (`XaiUpstreamFailure`, `XaiByokCopy`, `AgentChatProblems`, `XaiChatUpstream`), client-side `AskTurnFooter` rendering `AgentContext.Error` with `Retry` and prose-first `RelayChatClient` errors, dark-mode contrast token mapping (`--sc-ai-color-error-bg`), and server + SPA tests plus Playwright evidence.
**Effort:** 2 (general)
**Reviewer roster:** general
**Session IDs:** d19a6a63-53ad-47bc-8237-baa0682b3027

## Budget (by-diff)

- Lines changed: 757
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
