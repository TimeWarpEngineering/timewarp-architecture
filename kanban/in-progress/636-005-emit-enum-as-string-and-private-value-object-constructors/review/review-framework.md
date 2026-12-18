# Review framework

## Budget (by-diff)

- Lines changed: 282
- Effort: 2
- TCB hits: none
- Roster axes: general
- Turn cap: 120 (--max-turns; cursor uncapped)

## Scope and ground rules (review oracle, 2026-12-18)

- **Host task:** kanban/in-progress/636-005-emit-enum-as-string-and-private-value-object-constructors/
- **Diff scope:** branch `task/636-005-emit-enum-as-string-and-private-value-object` vs merge base `c0caf0388` (commits 8bf0c6d02..aab9483aa; product commit 79a2f327c)
- **Plan / brief:** `task.md` (G4 enum-as-string with max length; G5 owned value object with subset key, optional and derived attributes, private constructor)
- **Reviewer roster:** general (orchestrator, claude-opus-5-5)
- Reviewers are read-only on product code; they write only under `review/round-N/`
- Severity: bug | suggestion | nit; Status starts open
- Apply the `tw-review-standards` Evidence policy and Review rubric
- No full build, test run, audit, or hooks; the implementer's `## Results` record is the gate evidence
- Prior rounds are immutable; new work goes in `round-(N+1)/`
