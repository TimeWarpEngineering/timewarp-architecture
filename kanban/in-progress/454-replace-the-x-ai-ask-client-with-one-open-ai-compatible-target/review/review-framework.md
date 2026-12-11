# Review framework — task 454

## Budget (by-diff)

- Lines changed: 7807
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

**Date:** 2026-12-11
**Host task:** kanban/in-progress/454-replace-the-x-ai-ask-client-with-one-open-ai-compatible-target/
**Diff scope:** branch `task/454-replace-the-x-ai-ask-client-with-one-open-ai` vs merge-base `a0c537bf2fe33a3dde8135161e24454be84c63e7` (15 commits ahead of that base, 4 behind `master`). Round 2 re-reads that diff, the post-round-1 delta (`87886ea54` Ramani pin bump, `3d4a719ea` tw-blazor length), and the seven evidence screenshots.
**Plan / brief:** Replace the xAI Ask client with one OpenAI-compatible chat target (endpoint, model, API key) for host, site, and user. See `task.md` requirements and `## Goal (implementer restatement)`.
**Effort:** 3 (general only; roster axes name no specialist)
**Reviewer roster:** general
**Session IDs:** round 2 review oracle is Grok session `01a2637e-64c9-7570-9c3c-6f463c99a9a1`. Round 1 is on `task.md` `## Session`.

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/` and the kitchen files this oracle is allowed to update (`review/disposition.md`, `task.md` `## Results` and `## Session`, and `## Learnings` for a misread)
- Severity: bug | suggestion | nit — Status starts as open
- Do not invent issues to fill space; zero issues is a valid outcome
- Address the diff and surrounding call sites; re-verify falsifiable claims by reading the diff and the kitchen `## Results` and `### How to validate` record
- Do not re-run a full build, a full test run, an audit, or the hooks; those belong to the implementer's recorded results, the host audit node, and CI
- Exception: one targeted command may check one suspected bug; the finding names the command and the reason. A full build, full test run, or audit is never that command
- A missing or thin recorded result is a finding, not a reason to run the gates
- Prior rounds are immutable; new work goes in `round-(N+1)/`
- Judge each screenshot under `evidence/` as a product page (title, placement, copy), and name each viewed file in `round-2/merged.md` `## Evidence`
