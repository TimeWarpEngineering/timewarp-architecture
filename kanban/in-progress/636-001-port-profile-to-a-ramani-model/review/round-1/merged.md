# Round 1 — merged findings
**Date:** 2026-12-18
**Sources:** general
**Scope reviewed:** 659ed8690..149292797

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues

### M1 — Severity: suggestion — Status: open
- File: .template.config/template.json:153
- Description: The postgres-off exclusion list still names the deleted
  `source/container-apps/web/features/profile/profile-entity-type-configuration-infrastructure.cs`.
  This change made the entry obsolete. It matches nothing and implies Profile still has a
  hand-written mapping. It is the only remaining reference to that path outside `kanban/`.
- Suggestion: Delete the line. A proposed recurrence check is a template-smoke or audit rule
  that every literal `exclude` path in `template.json` exists.
- Source: general
- Disposition notes:

## Duplicates / conflicts

- None (single reviewer).
