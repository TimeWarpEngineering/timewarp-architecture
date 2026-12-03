# Review framework

## Budget (by-diff)

- Lines changed: 1942
- Effort: 3
- TCB hits: none
- Roster axes: general
- Turn cap: 200 (--max-turns; cursor uncapped)

# Review framework — task 565-004

**Date:** 2026-12-03
**Host task:** kanban/in-progress/565-004-test-projects-prove-whether-jaribu-discovers-internal-test-classes-then-act-on-it/
**Diff scope:** branch `task/565-004-test-projects-prove-whether-jaribu-discovers`, task commits `bd69dd9f4..99fd21b4c` (the 565-001 merge `bd69dd9f4` is the start; earlier branch commits belong to 565-001)
**Plan / brief:** prove Jaribu discovers internal test classes on both shapes, then make test types internal, drop the tests-tree CA1515 opt-out, and rewrite the co-located runfile `.editorconfig` section
**Effort:** 3 (by-diff budget above); roster axis general only
**Reviewer roster:** general (review oracle, inline)
**Session IDs:** review oracle Claude Code, claude-opus-5-5 (session id not exposed to this oracle)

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
