# Round 2 — merged findings
**Date:** 2026-12-18
**Sources:** general
**Scope reviewed:** 043b8224a..64a6d9d7b (M1 fix delta), plus follow-up card 636-007 on master

## Summary

The Design region now records the missing read-only facet, and the code matches it: the three
creation values are set only through the constructor. M1 is fixed. The follow-up M1 asked for was
created as 636-007, but its card is still the empty create template. Its scope exists only in this
task's `work.md`. That is new finding M2.

## Evidence

No screenshots were listed under evidence/ for this round. None were viewed.

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 1 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/agent-links/agent-human-link-domain.cs:9
- Description: Three creation values lost compile-time immutability, and the Design region did not
  name the missing facet (round 1).
- Suggestion: Name the facet gap in Design and file a follow-up.
- Source: general (round 1)
- Disposition notes: Fixed in d8f282fa5. The Design region lines 9-11 name the facet gap, the
  private setters and the no-reassignment rule. I checked against the partial and found no
  assignment outside the constructor. The follow-up half continues as M2.

### M2 — Severity: suggestion — Status: open
- File: kanban (master) …/636-007-add-a-read-only-attribute-facet-to-emit-get-only-domain-properties-for-agent-human-link/task.md:1
- Description: Follow-up 636-007 landed (497242da2, 97be37daf) with only the template text and
  no `## Parent` 636. Its scope lives only in 636-003 `work.md` ("M1 fix pass"). A walk on 636-007
  would start with no spec. The card also does not ask for the AgentHumanLink Design sentence to
  be rewritten when the facet lands.
- Suggestion: Write the 636-007 card: Parent 636, the description, the requirements and the
  checklist from the M1 fix-pass note, plus "update the AgentHumanLink Design region when the
  properties become get-only". Then land it.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None (single reviewer).
