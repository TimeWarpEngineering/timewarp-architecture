# Review round 2 — merged

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 1b238ac92de682d1fb85338d109802f83e1c7940..a5a9ca1987cdee587caf7cabf8cd84113c75baa1
- Round: 2
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 4 | 0 |
| suggestion | 0 | 2 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:32

Violation resolved. Membership discovery previously returned no rows before organization selection. The principal-scoped security-definer function now provides discovery without setting the organization context. Task 729-003 requires PostgreSQL isolation and missing-context cases.

### M2 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:42

Violation resolved. The single-column workspace reference allowed cross-organization associations. The design now requires a deferred composite foreign key and equivalent in-memory enforcement. Tasks 729-002 and 729-003 cover invalid associations and coordinated moves.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:62

Violation. The typed MembershipId resolves the aggregate primary-key problem, but the proposed generated unique index on (OrganizationId, PrincipalId) still cannot compile under the current generator. ownership-graph.cs:270 derives OrganizationId from aggregation. domain-class-reader-storage.cs:28-32 accepts only declared stored attributes or Id in an aggregate index, while ownership-graph-checks.cs:32-34 rejects declaring an attribute with the generated foreign key's name. Specify separate EF configuration for the unique pair and test the resulting EF model, or explicitly scope generator support for indexing generated relationship keys. Update 729-002 and retain the duplicate-membership rejection test.

### M4 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:48

Violation resolved. Conflicting verified host and document slug authorities now cause rejection before rendering or loading tenant data. Task 729-001 covers matching, conflicting, and unknown-slug cases.

### M5 — Severity: bug — Status: fixed

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:88

Violation resolved. Grant discovery now precedes sharing-organization selection. Every use checks revocation, expiry, grantee membership, principal restriction, and scope before establishing the limited context. Task 729-005 covers denial and audited success.

### M6 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:78

Opportunity addressed. The shipped secondary color fails the proposed white-background contrast threshold. Tenancy-enabled composition now supplies #006f96 for the inherited failing color, preserving the threshold and single-tenant default. Task 729-004 requires a name-only override regression case.

### M7 — Severity: suggestion — Status: fixed

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:8

Opportunity addressed. The skill and AGENTS.md now identify tenancy as accepted design pending implementation. Task 729-001 requires updating availability and checking the generated skill against the actual template options and smoke variant.

## Reviewer summary

Round 2 verified all seven prior findings. Six are fixed. M3 remains open because the proposed unique membership index cannot be generated under the current ownership and index rules. The recorded build, skill lint, and audit passed. No gates were rerun. I recorded the review disposition in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M3
