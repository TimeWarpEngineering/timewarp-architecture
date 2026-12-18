# Round 2 — merged findings
**Date:** 2026-12-18
**Sources:** general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 0 | 0 | 0 |
| nit | 0 | 2 | 0 |

## Issues

### M1 — Severity: nit — Status: fixed
- File: source/container-apps/web/features/feedback/feedback-item-domain.cs:40; source/container-apps/web/features/agent-links/agent-human-link-domain.cs:21
- Description: The generator-gap sentences read as a permanent hand-written rule.
- Source: general (round 1)
- Disposition notes: Fixed in `18fca3992`. Both sentences now say "until the generators support"
  the facets or mappings. The behavior rule is unchanged.

### M2 — Severity: nit — Status: fixed
- File: feedback-attachment-bytes and profile-avatar configurations :8; domain-profile-model.cs:58; skills/tw-aggregate-pattern/SKILL.md:243
- Description: Ragged comment and prose wraps.
- Source: general (round 1)
- Disposition notes: Fixed in `18fca3992`. Reflowed and the words are unchanged.

## Duplicates / conflicts

- None. Single reviewer. No new findings in the fix delta.

## Evidence

- No screenshots under `evidence/` for this task; none viewed.
- No targeted command run. Read-only `git show 18fca3992`, `git diff`, and `rg` only.
