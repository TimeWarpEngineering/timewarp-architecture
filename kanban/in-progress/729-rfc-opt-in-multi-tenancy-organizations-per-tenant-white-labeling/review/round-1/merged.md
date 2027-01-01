# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: cc9301d996fb84ced609fe04433f25fc22d845c1..1b238ac92de682d1fb85338d109802f83e1c7940
- Round: 1
- Axis: merged
- Reviewer: reviewer-codex (gpt-6.3-astra)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 5 | 0 | 0 |
| suggestion | 2 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:24

Violation. The proposed membership discovery query runs before an organization is selected, but the FOR ALL policy matches no rows without an organization setting. A principal-scoped application predicate cannot override that database policy. Define a narrowly scoped database read path that exposes only the authenticated principal’s memberships, preserve fail-closed tenant writes, and require a PostgreSQL test for initial discovery and isolation in 729-003.

### M2 — Severity: bug — Status: open

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:32

Violation. An optional WorkspaceId association alone allows an organization’s business row to reference another organization’s workspace. The current emitter generates a single-column foreign key at entity-type-configuration-emitter.cs:447-448, and the RFC acknowledges that foreign-key checks bypass row security. Require a same-organization constraint or equivalent enforced invariant on writes and moves, with matching in-memory behavior. Add cross-organization association rejection cases to 729-002 and 729-003.

### M3 — Severity: bug — Status: open

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:46

Violation. Membership is specified as an aggregated root keyed by organization and principal. The current model reader requires exactly one typed Id for an aggregate root at domain-class-reader.cs:135-138, and the emitter maps that Id as the primary key at entity-type-configuration-emitter.cs:200. The composite-key Row shape cannot participate in aggregation under ownership-graph.cs:224-226. Specify a typed MembershipId plus a unique organization/principal constraint, or explicitly scope generator support for the proposed key. Require generated mapping and duplicate-membership tests in 729-002.

### M4 — Severity: bug — Status: open

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:36

Violation. A verified hostname for organization A and a document path naming organization B provide two conflicting authorities. The original lean requires agreement, but the binding resolution and 729-001 leave the conflict undefined. Require rejection before rendering or loading tenant data when both resolve and disagree. Add matching, conflicting, and unknown-slug document cases to 729-001.

### M5 — Severity: bug — Status: open

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:64

Violation. The accepted Decision 6 option requires current expiry, grantee identity, optional principal restriction, and scope checks, but the authoritative skill and 729-005 only require checking revocation. They also omit how an authenticated grantee obtains a narrowly authorized sharing-organization context while the grant itself is filtered by the sharing organization. Carry those checks and the authorization sequence into the skill and child task. Require denial tests for expired, wrong-grantee, wrong-principal, out-of-scope, and revoked grants, plus an audited successful use.

### M6 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:55

Opportunity. Saving a product-name-only override inherits the shipped Secondary value #0085b2 from web-server/appsettings.json:58. Its contrast on white is 4.2018:1, below the proposed 4.5:1 threshold. I checked the suspected default-color incompatibility with python3 -c 'print(1.05/(0.05+sum(w*((x/255+0.055)/1.055)**2.4 for w,x in [(0.7152,133),(0.0722,178)])))'. Define how tenancy-enabled applications obtain passing defaults without weakening the contrast rule. Add a name-only override case using the shipped defaults to 729-004.

### M7 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-tenancy/SKILL.md:8

Opportunity. The shipped skill presents --tenancy true and an explicit smoke variant as available today. The template currently declares five other feature flags, and template-smoke-matrix.cs has no tenancy variant. Both additions belong to 729-001. Label the guidance as the accepted design pending implementation and have 729-001 update the availability statement when the flag and smoke coverage land. Verify the generated skill against the actual template options.

## Reviewer summary

Reviewed task 729’s RFC, three ballots, resolution, shipped guidance, five child tasks, and recorded validation. The restatement matches the original task. Five bugs and two suggestions require a fix pass. The implementation record reports a clean build, three passing targeted tests, passing skill lint, and a passing audit. I did not rerun those gates. I recorded the review disposition in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2, M3, M4, M5, M6, M7
