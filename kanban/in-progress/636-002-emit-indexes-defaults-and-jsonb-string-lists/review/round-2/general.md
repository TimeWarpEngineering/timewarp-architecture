# Round 2 — general
**Date:** 2026-12-18
**Scope reviewed:** fix delta since round 1, commit 85f736a9a (`fix: let generated indexes reuse
rename-safe configuration filters`), plus the updated `## Results` / `### How to validate` in
`work.md`. Rubric: `tw-review-standards` Evidence policy and Review rubric.

## Summary

The fix adds an optional `FilterMember` tag to «Index». The reader refuses it (TWE021) when it is
set with `Filter` or is not a valid identifier. The EF emitter makes the configuration `partial`
when any index names a member and emits `.HasFilter(<member>)`. A new generator test compiles a
partial that supplies `OpenLinkIndexFilter` with `nameof`, and asserts the partial class and the
emitted `HasIndex(...).IsUnique().HasFilter(OpenLinkIndexFilter)` line. Two refusal tests cover a
conflicting tag and an invalid identifier. The reader, emitter and profile Design regions and the
skill's Aggregate storage bullet now describe the new statements and tags. Risk is low.

## Prior findings

- **M1 (bug) — fixed.** «Index» can now name a configuration-partial member
  (`domain-profile-model.cs:118`, `domain-class-reader-storage.cs:35-43`,
  `entity-type-configuration-emitter.cs:73-74,161-164`). The member form is asserted by
  `IndexFilterMember_Should_UseConfigurationPartialWithoutJsonbList`, which compiles the
  partial with no jsonb list, so the partial rule covers the index-only case. The form is
  documented in `skills/tw-aggregate-pattern/SKILL.md` "Aggregate storage". 636-003 can keep
  AgentHumanLink's rename-safe `OpenLinkIndexFilter`.
- **M2 (nit) — fixed.** The emitter Design now names the partial rule, jsonb conversion,
  HasDefaultValue / HasDefaultValueSql and HasIndex with IsUnique / HasFilter. The profile Design
  documents `DefaultValue` and `DefaultValueSql` and the two filter forms.

## Issues

None new. Checked and dismissed:
- `SyntaxFacts.IsValidIdentifier` accepts a keyword such as `class`. A member with that name would
  fail at compile time in generated code rather than as TWE021. That is a typo with a clear
  compiler error. It does not justify a finding.
- Role's golden uses no «Index», so `goldens/domain-model/` is unchanged, which matches the
  recorded `regenerate-generated` result.
- The recorded gates cover the delta: build, the generator tests (30) together with
  `agent-human-link-open-index-tests.cs`, lint-skills, regenerate-generated, check-version,
  template-smoke and audit, all recorded as passing after the fix.
