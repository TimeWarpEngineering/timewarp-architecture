# Review round 3 — merged

Written by the host from review/round-3/verdict.json.

- Scope reviewed: a5a9ca1987cdee587caf7cabf8cd84113c75baa1..a26d67789bf59cbfb595381d1cfcbbff126e0971
- Round: 3
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Done
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 5 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:32

Violation resolved. Principal-scoped membership discovery works before organization selection. Task 729-003 requires PostgreSQL isolation and missing-context cases.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:42

Violation resolved. A deferred composite foreign key and equivalent in-memory enforcement prevent cross-organization workspace associations. Tasks 729-002 and 729-003 cover invalid associations and coordinated moves.

### M3 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:64

Violation resolved. The generator cannot index the aggregation-derived OrganizationId through an «Index» declaration. A separate IEntityTypeConfiguration<Membership> now owns the unique organization and principal pair. Task 729-002 requires an assertion on the built EF model and duplicate-membership rejection.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:48

Violation resolved. Conflicting verified host and document slug authorities cause rejection before rendering or tenant data access. Task 729-001 covers matching, conflicting, and unknown slugs.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:90

Violation resolved. Grant discovery precedes sharing-organization selection. Each use checks revocation, expiry, grantee membership, principal restrictions, and scope. Task 729-005 covers denial and audited success.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:80

Opportunity addressed. Tenant-enabled brand composition replaces the inherited failing secondary color with #006f96 while preserving the contrast threshold and single-tenant default. Task 729-004 requires a name-only override regression case.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:8

Opportunity addressed. The skill and AGENTS.md identify tenancy as accepted design pending implementation. Task 729-001 requires updating availability and checking the generated skill against template options and smoke coverage.

## Reviewer summary

Round 3 is clean. All seven findings are fixed. The membership uniqueness correction matches the generator constraints and EF configuration discovery. The recorded build, skill lint, and audit passed. No gates were rerun. I recorded the disposition in work.md and left it unstaged.
