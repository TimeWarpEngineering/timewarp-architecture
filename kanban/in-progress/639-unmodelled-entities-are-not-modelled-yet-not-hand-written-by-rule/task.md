# Unmodelled entities are not modelled yet, not hand-written by rule

## Description

Steven (2026-12-18): every entity will be modelled with Ramani (task 638). Task 636's fold-in
(commit `c53fc2743` on `task/636-…`, merging with 636) states the types it didn't port as a
permanent rule. An agent reading the skill or those Design regions will then argue against
modelling them. Change that wording so it says where things stand today: not modelled yet, and
why.

Docs and comments only. No behavior, model, or generator change.

## Requirements

1. In `skills/tw-aggregate-pattern/SKILL.md` ("Which types are modelled" and anywhere else the 636
   fold-in wrote it), replace "stay hand-written" / "stay outside the domain model" for
   `Principal`, `Credential`, `SiteSettings`, and the nine plain rows with "not modelled yet". Name
   the gap that blocks each one today, state that the goal is to model them, and point to task
   638.
2. Same change in the Design regions of
   `source/libraries/timewarp-identity/principals/principal.cs`, `credentials/credential.cs`,
   `settings/site-settings.cs`, and any plain-row entity-type configuration the 636 fold-in
   annotated. "Deliberately NOT" and "cannot reference the web domain profile" become the current
   gap, not a reason it can't be done.
3. Keep the parts that are true rules: domain behavior stays hand-written, and a shape the
   generators refuse (TWE021) stays hand-written until the generator supports it.
4. Search the repo (skills, Design regions, `rfc/rfc.md` resolutions excluded) for other wording
   that makes "hand-written" a rule for an entity, and change it the same way.

## Depends on

- 636

## Checklist

- [ ] Skill wording changed; points to 638
- [ ] Identity Design regions changed
- [ ] Plain-row Design regions changed where 636 annotated them
- [ ] Repo search for other "stays hand-written" rules; changed or recorded as true rules
- [ ] `dev build` 0/0; `dev lint-skills`; `ganda repo audit`

## Session

- Created: 8617ceed-affd-42a4-9e40-3771671ae1d6 (2026-12-18), Steven: "make the rewording its own card right after 636".
