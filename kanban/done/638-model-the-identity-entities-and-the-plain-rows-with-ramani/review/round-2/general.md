# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: b7c923ec79f5269ee79cb932b17604603b9d8869..388926cad9745d25d6f9f74984dd74130cdbaa6a
- Round: 2
- Axis: general
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: kanban/in-progress/638-model-the-identity-entities-and-the-plain-rows-with-ramani/work.md:67

The inventory previously omitted store-owned Version preservation. Gap G12 and child 638-004 now require a version-aware constructor. All three identity ports depend on that child and require nonzero version round trips and stale-update rejection.

### M2 — Severity: bug — Status: fixed

- Location: kanban/to-do/638-001-add-a-row-stereotype-for-modelled-persistence-rows/task.md:33

Private generated constructors previously conflicted with external construction. The revised row generator specification requires partial-class factories, and the affected ports identify store caller changes, validation checks and persistence coverage.

### M3 — Severity: bug — Status: fixed

- Location: kanban/to-do/638-001-add-a-row-stereotype-for-modelled-persistence-rows/task.md:28

The row namespace rule previously conflicted with generated suffixes. Child 638-001 now places rows and configurations in their holder namespace and requires fully qualified name assertions. Child 638-007 explicitly handles the role configuration namespace change.

### M4 — Severity: bug — Status: fixed

- Location: kanban/in-progress/638-model-the-identity-entities-and-the-plain-rows-with-ramani/work.md:194

The missing default template smoke gate is now recorded in Results and How to validate. The generated application successfully built against the packed TimeWarp.Identity smoke package.

## Reviewer notes

Reviewed the fix delta against the original task, implementer restatement, prior findings, relevant store and row contracts, child dependencies and recorded validation. The revised specifications address all four findings without weakening the proof requirements. No new defects or scope misreads were found. Disposition is clean.
