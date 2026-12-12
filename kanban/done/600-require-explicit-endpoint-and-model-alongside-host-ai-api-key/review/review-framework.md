# Review framework

## Budget (by-diff)

- Lines changed: 503
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope — task 600

**Date:** 2026-12-12
**Host task:** kanban/in-progress/600-require-explicit-endpoint-and-model-alongside-host-ai-api-key/
**Diff scope:** branch `task/600-require-explicit-endpoint-and-model-alongside-host` vs `master` (`git diff master...HEAD`, head 727b47ea9)
**Plan / brief:** task.md `## Goal (implementer restatement)` and `## Requirements`: the host chat target is an atomic (AI:Endpoint, AI:Model, AI:ApiKey) triplet with no xAI fallback; startup validation and `dev run` preflight name the missing keys; Admin → AI, Profile and Ask show host endpoint and model, never the key.
**Effort:** 3 (by-diff budget), roster axis general only
**Reviewer roster:** general (review oracle, Claude Opus 5.5)
**Evidence viewed:** evidence/ai-page.png, evidence/profile-page.png, evidence/agent-ask.png

## Round 2 scope

**Diff scope:** fix delta `727b47ea9..e4fd075a8` (commit 646b1f003) plus the recaptured evidence. Each prior ID (M1–M8) is checked again.
**Effort:** 2 (by-diff budget, 503 lines), roster axis general only, turn cap 120
**Reviewer roster:** general (review oracle, Claude Code, model claude-opus-5-5)
**Evidence viewed:** evidence/ai-page.png, evidence/profile-page.png, evidence/agent-ask.png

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
