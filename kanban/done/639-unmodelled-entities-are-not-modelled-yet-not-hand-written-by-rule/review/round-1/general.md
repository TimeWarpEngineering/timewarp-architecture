# Round 1 — general
**Date:** 2026-12-18
**Scope reviewed:** branch `task/639-unmodelled-entities-are-not-modelled-yet-not-hand` vs `master`
(commit `14b021bbd`): `skills/tw-aggregate-pattern/SKILL.md`, three TimeWarp.Identity Design
regions, `domain-profile-model.cs`, nine plain-row entity-type configurations. Also read the
other Design regions task 636's fold-in (`c53fc2743`) touched, and a repo search for
"stay(s) hand-written", "outside the domain model", "deliberately NOT", and "stays a plain row".

## Summary

Docs and comments only. The skill's "Which types are modelled" section and the twelve Design
regions now say "not modelled yet", name the current gap, and point to task 638 (it exists in
`kanban/backlog/638-…`). The true rules are kept: behavior stays hand-written, and a refused or
not-expressible facet stays hand-written "until supported". The implementer restatement matches
the task, so there is no misread. Risk is low. Two other Design regions written by the 636
fold-in still use the permanent wording that task 639 removes. A few rewrapped comment lines
also leave short orphan lines.

## Issues

### Issue 1 — Severity: nit
- File: source/container-apps/web/features/feedback/feedback-item-domain.cs:40; source/container-apps/web/features/agent-links/agent-human-link-domain.cs:21
- Description: The 636 fold-in added "Activity stays hand-written." and "those mappings stay
  hand-written." beside a generator gap. Requirement 3 keeps that as a true rule only in the form
  "stays hand-written until the generator supports it". The skill now uses that form
  (SKILL.md:145, :243), but these two Design regions still read as permanent. Requirement 4 asks
  for that wording to be changed or recorded as a true rule. The work.md Notes record it as a
  true rule, but the text itself was not given the "until" qualifier. An agent reading
  FeedbackItem's Design region would still take Activity's hand-written status as permanent.
- Suggestion: "Activity stays hand-written until the generators support those facets." and
  "those mappings stay hand-written until the generators support them." Leave "Behavior stays
  hand-written beside any model." as it is, because that one is a true rule.
- Status: open

### Issue 2 — Severity: nit
- File: source/container-apps/web/features/feedback/feedback-attachment-bytes-entity-type-configuration-infrastructure.cs:8; source/container-apps/web/features/profile/profile-avatar-entity-type-configuration-infrastructure.cs:8; source/container-apps/web/platform/domain-model/domain-profile-model.cs:58; skills/tw-aggregate-pattern/SKILL.md:243
- Description: The rewrite left ragged wraps. "// The bytes stay out of" is followed by
  "// the attachment's load." (and "the profile aggregate's load."), and "// A non-root «Entity»
  gets a structural partial and no" is followed by "// generated EF configuration.". On the
  other side, SKILL.md:243 ("one of these, either keep it hand-written until supported or prove
  the port by asserting the generated") runs past the section's ~100-column wrap.
- Suggestion: Reflow each paragraph to the surrounding width. The words stay the same.
- Status: open
