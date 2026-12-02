# Review framework

## Budget (by-diff)

- Lines changed: 1123
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

## Framework — task 559

**Date:** 2026-12-02
**Host task:** kanban/in-progress/559-add-url-to-app-agent-bootstrap-skill-ramani-use-case-model-and-sandbox-test/
**Diff scope:** branch `task/559-add-url-to-app-agent-bootstrap-skill-ramani-use` vs `master` (merge base), commits `f96b6ac09..70124ab8e` (product commit `970862aa6`)
**Plan / brief:** task.md Requirements 1–4 and `## Goal (implementer restatement)`: Ramani use case model + Jaribu model tests, `skills/tw-architecture-start/SKILL.md`, root readme install section, clean-sandbox runfile.
**Effort:** 3 (by-diff budget); roster axes: general
**Reviewer roster:** general
**Session IDs:** review oracle (Claude Code, claude-opus-5-5), session id not exposed in print mode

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
