# Round 3 — merged findings
**Date:** 2026-12-18
**Sources:** general
**Scope reviewed:** 64a6d9d7b..88a8dffcb (M2 fix delta, kanban files only), plus the 636-007 card on master (87dea7f22)

## Summary

The 636-007 card on master now holds the full follow-up spec, so M2 is fixed. M1 stays fixed.
New nit M3: the published card has no `## Parent` heading, which its sibling cards have. The fix
belongs to the 636-007 claim, not this branch. M3 is wontfix on this id with the reason below.
No findings are open.

## Evidence

No screenshots were listed under evidence/ for this round. None were viewed.

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 1 |

## Issues

### M1 — Severity: suggestion — Status: fixed
- File: source/container-apps/web/features/agent-links/agent-human-link-domain.cs:9
- Description: Three creation values lost compile-time immutability, and the Design region did not
  name the missing facet (round 1).
- Source: general (round 1)
- Disposition notes: Fixed in d8f282fa5 (round 2). This delta changes no source.

### M2 — Severity: suggestion — Status: fixed
- File: kanban (master) to-do/636-007-…/task.md:1
- Description: The follow-up card 636-007 was the empty create template (round 2).
- Source: general (round 2)
- Disposition notes: Fixed. The launcher published the spec from `work.md` in ee90bcfda, landed
  in 87dea7f22, and it is the same on origin/master. The card has Depends on 636-003, the facet
  requirements, the three marked values, the Design-region rewrite, EF reload and pending-model
  checks, and golden regeneration. The missing Parent heading continues as M3.

### M3 — Severity: nit — Status: wontfix
- File: kanban (master) to-do/636-007-…/task.md:1
- Description: The published 636-007 card has no `## Parent` / `636` section. The proposal in
  `work.md` had one, and so do 636-001 through 636-006.
- Suggestion: Add the heading through the 636-007 claim the next time that card is edited.
- Source: general (round 3)
- Disposition notes: wontfix on 636-003. The card is not on this branch and is held by a separate
  claim (session 893309), so a fix pass here cannot change it. That is the same limit the M2 fix
  pass hit. The launcher's resume note in `task.md` says M2 needs no further change on this
  branch. The child id 636-007 already names its parent. Decided by: review oracle round 3,
  following the launcher's resume note.

## Duplicates / conflicts

- None (single reviewer).
