# Round 1 — merged findings
**Date:** 2026-12-18
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 2 | 0 | 0 |

## Issues

### M1 — Severity: nit — Status: open
- File: source/container-apps/web/features/feedback/feedback-item-domain.cs:40; source/container-apps/web/features/agent-links/agent-human-link-domain.cs:21
- Description: The 636 fold-in wording "Activity stays hand-written." and "those mappings stay
  hand-written." still reads as a permanent rule. Requirement 3 keeps a generator gap as a true
  rule only as "hand-written until the generator supports it", which is the form SKILL.md now
  uses.
- Suggestion: Add the qualifier: "Activity stays hand-written until the generators support those
  facets." and "those mappings stay hand-written until the generators support them." Keep
  "Behavior stays hand-written beside any model." as it is.
- Source: general
- Disposition notes:

### M2 — Severity: nit — Status: open
- File: source/container-apps/web/features/feedback/feedback-attachment-bytes-entity-type-configuration-infrastructure.cs:8; source/container-apps/web/features/profile/profile-avatar-entity-type-configuration-infrastructure.cs:8; source/container-apps/web/platform/domain-model/domain-profile-model.cs:58; skills/tw-aggregate-pattern/SKILL.md:243
- Description: Ragged wraps from the rewrite. Some lines are orphan short lines ("The bytes stay
  out of" / "the … load.", "A non-root «Entity» gets a structural partial and no" / "generated EF
  configuration."). SKILL.md:243 runs past the section's wrap width.
- Suggestion: Reflow those paragraphs to the surrounding width without changing the words.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None. Single reviewer.

## Evidence

- No screenshots under `evidence/` for this task; none viewed.
- No targeted command run. Read-only `git diff`, `git show c53fc2743`, and `rg` searches only.
