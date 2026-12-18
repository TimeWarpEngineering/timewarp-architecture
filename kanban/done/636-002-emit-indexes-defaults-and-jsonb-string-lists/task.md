# Emit indexes, defaults, and jsonb string lists

## Parent

636

## Description

Teach the domain profile and the generators the three facets AgentHumanLink's mapping uses
and the current emitters refuse (TWE021): indexes, column defaults, and a many-valued string
attribute stored as jsonb. This task does not port AgentHumanLink. 636-003 does that, and it
depends on this one.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled"), folded in on 636.

Propagation: required

## Requirements

- G1. An index on an aggregate, including a unique index and a filtered index. The consumer
  shape is AgentHumanLink's unique index on `(AgentPrincipalId, HumanPrincipalId)` with
  `OpenLinkIndexFilter` in
  `agent-human-link-entity-type-configuration-infrastructure.cs`.
- G2. A column default: `HasDefaultValue` and `HasDefaultValueSql`. The consumer shape is
  `GrantsAllPermissions` defaulting to false, and `GrantedPermissionIds` defaulting to
  `'[]'::jsonb`.
- G3. A many-valued attribute whose element is `string`, stored as jsonb, with a named value
  converter and a value comparer. This is `IReadOnlyList<string>`. It is not a list of a
  structured value (`SiteSettings.EntraAcceptedTenants` stays out).
- A model that uses one of these compiles. Keep the two kinds of gap apart (`skills/tw-aggregate-pattern`,
  "Refused vs. not expressible"):
  - Reader errors stay TWE021. A many-valued attribute whose element is not `string`, an
    optional or derived «ValueObject» attribute, and a single-valued owned part (OwnsOne)
    still fail the build.
  - Facets with no profile tag produce no diagnostic, so a clean build proves nothing about
    them: enum storage, a value-object key that is not every attribute, value-object
    constructor visibility, generated EF configuration for a non-root «Entity», copy-on-get
    `byte[]`, shadow properties, and check constraints. Do not claim they are TWE021.
- Before this task, an index or a default is not expressible: a model without it compiles and
  the configuration simply lacks it. The tests prove G1 and G2 by asserting the generated
  configuration text, not by a clean build.
- FeedbackAttachment is not a consumer. Do not add an index facet in order to map it.
- Tests live with the analyzers (Jaribu). Cover one unique filtered index, one `HasDefaultValue`,
  one SQL default, and one jsonb string list whose converter name is the one the model names.
  Each asserts the generated `IEntityTypeConfiguration` text. One more asserts a many-valued
  non-string attribute is still TWE021.
- Update "Refused vs. not expressible" in `skills/tw-aggregate-pattern`: take the index and
  the column default out of *Not expressible*, and take the jsonb string list out of the
  many-valued attribute under *Refused* (a many-valued non-string attribute stays refused).
  Check both lists against this task's generated-output and TWE021 tests, so each facet sits
  in exactly one place. Run `dev lint-skills`. Role's golden stays the same unless a Role model uses a
  new facet. Run `dev regenerate-generated` when a golden changes.
- Generators live in `source/analyzers/timewarp-architecture-analyzers/generators/`. The profile
  is `source/container-apps/web/platform/domain-model/domain-profile-model.cs`.

## Checklist

- [x] Profile stereotypes and emitter support for G1, G2, and G3
- [x] TWE021 still refuses the reader errors this task does not add; generated mapping asserted for G1–G3
- [x] Analyzer tests
- [x] Skill section "Refused vs. not expressible" updated; `dev lint-skills`

## Session

- Created: 2777564 (2026-12-18)

## Notes

- Parent 636. No `## Depends on`. 636-003 and 636-006 wait on this id.
- Out of scope: porting any aggregate, and G4/G5 (that is 636-005).
