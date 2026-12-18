# Round 2 — general
**Date:** 2026-12-18
**Scope reviewed:** fix-pass delta `18fca3992` (docs: clarify when generator support can replace
manual mappings) against round 1 findings M1 and M2; `work.md` `### Fix pass 2` record.

## Summary

The fix pass only changes comments and skill prose. The two generator-gap sentences in
`feedback-item-domain.cs` and `agent-human-link-domain.cs` now say "until the generators support"
them. The ragged wraps in the two payload-row configurations, `domain-profile-model.cs`, and
SKILL.md are reflowed and the words are unchanged. The behavior rule ("Behavior stays hand-written
beside any model.") is kept as a true rule. The fix delta has no new defects.

## Prior findings

- M1: fixed. `feedback-item-domain.cs:40-41` says "Activity stays hand-written until the
  generators support those facets." `agent-human-link-domain.cs:21` says "those mappings stay
  hand-written until the generators support them."
- M2: fixed. `feedback-attachment-bytes-…:8`, `profile-avatar-…:8`, and `domain-profile-model.cs:58`
  are joined onto single lines. SKILL.md:243-246 is reflowed to the section width.

## Issues

None.

## Checks

- `rg 'stays? hand-written\.|stays? outside the domain model|[Dd]eliberately NOT'` outside
  `kanban/`: the remaining hits are behavior rules (`Create` stays hand-written in SKILL.md:225
  and `roles-model.cs:19`) or are unrelated to entity modelling (analyzer and test Design regions).
  None of them makes not modelling an entity a permanent rule.
- Recorded gates: `work.md` `### Fix pass 2` re-records `dev build` 0/0, `dev lint-skills`, and
  `ganda repo audit --fix` on the fixed tree. Comment-only delta; no test applies.
