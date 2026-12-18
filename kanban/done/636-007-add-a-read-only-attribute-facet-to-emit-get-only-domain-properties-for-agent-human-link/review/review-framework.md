# Review framework

## Budget (by-diff)

- Lines changed: 161
- Effort: 1
- TCB hits: none
- Roster axes: general
- Turn cap: 80 (--max-turns; cursor uncapped)

## Review framework — task 636-007

**Date:** 2026-12-18
**Host task:** kanban/in-progress/636-007-add-a-read-only-attribute-facet-to-emit-get-only-domain-properties-for-agent-human-link/
**Diff scope:** branch `task/636-007-…` vs base `master` (merge base d705d9817..cd4a6f04f)
**Plan / brief:** `task.md`: an opt-in `«ReadOnly»` domain-profile facet that emits `{ get; }`; AgentHumanLink's three creation values are marked with it
**Effort:** 1 (general only)
**Reviewer roster:** general
**Session IDs:** review oracle (claude, claude-opus-5-5), session not reported

## Ground rules

- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit. Status starts as open
- Apply the `tw-review-standards` **Evidence policy** and **Review rubric**
- Read the diff and the call sites around it. Check claims against the diff and the `## Results` and `### How to validate` record in `work.md`
- Do not re-run a full build, a full test run, an audit, or the hooks
- Prior rounds are immutable; new work goes in `round-(N+1)/`
