# Review framework

## Budget (by-diff)

- Lines changed: 342
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Framework — task 599

**Date:** 2026-12-12
**Host task:** kanban/in-progress/599-enforce-https-and-block-ssrf-on-ui-configured-ai-chat-target-endpoints/
**Diff scope:** branch `task/599-enforce-https-and-block-ssrf-on-ui-configured-ai` (HEAD af0766f65) vs merge-base with `master` (b1556cce9), `git diff master...HEAD`. 26 files: source/container-apps/web/features/agent-chat/*, web-application and web-server global usings, and web-server integration tests under tests/container-apps/web/web-server-integration-tests/features/agent-chat/.
**Plan / brief:** task.md Requirements and `## Goal (implementer restatement)`. UI-configured (Site/User) chat targets must be https-only. A shared SSRF-safe handler (no redirects, connect-time IP check) serves the probe and Site/User completions. Host `AI:Endpoint` stays operator-trusted.
**Effort:** 2 (by-diff budget)
**Reviewer roster:** general
**Session IDs:** review oracle (claude, claude-opus-5-5), ganda task work review node, round 1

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

## Round 2 scope

**Date:** 2026-12-12
**Diff scope:** fix delta `af0766f65..HEAD` (cd4db203d, the implement-fix-2 pass for M1–M5).
**Reviewer roster:** general, effort 2
**Session IDs:** review oracle (claude, claude-opus-5-5), ganda task work review node, round 2
