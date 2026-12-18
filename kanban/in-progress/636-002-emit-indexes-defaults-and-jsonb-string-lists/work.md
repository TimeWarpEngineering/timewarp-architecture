## Session

- Implementation by Codex (2026-12-18)
- Implement oracle: implemented by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns uncapped (no --max-turns flag; bound 500), Done — 2026-12-18T06:11:06Z
- Review oracle round 1: Claude Opus 5.5 (tw-implementation-review, effort 2, roster general), session id not exposed — 2026-12-18; 2 open findings (M1 bug, M2 nit), fix pass requested
- Review oracle: review by reviewer-claude (claude, vendor anthropic, model claude-opus-5-5, response model claude-opus-5-5), session 4de92970-b7fb-4210-9957-3e56ed7aab19, max-turns 120, artifacts general.md, merged.md — 2026-12-18T06:14:20Z
- Implement oracle: implement-fix-2 by implementer-codex (codex, vendor openai, model gpt-6.3-astra), session not reported, max-turns 500, Done — 2026-12-18T06:24:17Z
- Review oracle round 2: Claude Opus 5.5 (tw-implementation-review, effort 2, roster general, turn cap 120), session id not exposed — 2026-12-18; M1 and M2 fixed, no new findings, disposition clean

## Goal (implementer restatement)

Teach the domain profile and the generators the three facets AgentHumanLink's mapping uses including indexes, column defaults, and a many-valued string attribute stored as jsonb. This task does not port AgentHumanLink. 636-003 does that, and it depends on this one.

The rule is `skills/tw-aggregate-pattern` ("Which types are modelled"), folded in on 636.

Propagation: required

- G1. An index on an aggregate, including a unique index and a filtered index. The consumer shape is AgentHumanLink's unique index on `(AgentPrincipalId, HumanPrincipalId)` with `OpenLinkIndexFilter` in `agent-human-link-entity-type-configuration-infrastructure.cs`.
- G2. A column default: `HasDefaultValue` and `HasDefaultValueSql`. The consumer shape is `GrantsAllPermissions` defaulting to false, and `GrantedPermissionIds` defaulting to `'[]'::jsonb`.
- G3. A many-valued attribute whose element is `string`, stored as jsonb, with a named value converter and a value comparer. This is `IReadOnlyList<string>`. It is not a list of a structured value (`SiteSettings.EntraAcceptedTenants` stays out).
- A model that uses one of these compiles. Keep the two kinds of gap apart (`skills/tw-aggregate-pattern`, "Refused vs. not expressible"):
  - Reader errors stay TWE021. A many-valued attribute whose element is not `string`, an optional or derived «ValueObject» attribute, and a single-valued owned part (OwnsOne) still fail the build.
  - Facets with no profile tag produce no diagnostic, so a clean build proves nothing about them: enum storage, a value-object key that is not every attribute, value-object constructor visibility, generated EF configuration for a non-root «Entity», copy-on-get `byte[]`, shadow properties, and check constraints. Do not claim they are TWE021.
- Before this task, an index or a default is not expressible: a model without it compiles and the configuration simply lacks it. The tests prove G1 and G2 by asserting the generated configuration text, not by a clean build.
- FeedbackAttachment is not a consumer. Do not add an index facet in order to map it.
- Tests live with the analyzers (Jaribu). Cover one unique filtered index, one `HasDefaultValue`, one SQL default, and one jsonb string list whose converter name is the one the model names. Each asserts the generated `IEntityTypeConfiguration` text. One more asserts a many-valued non-string attribute is still TWE021.
- Update "Refused vs. not expressible" in `skills/tw-aggregate-pattern`: take the index and the column default out of *Not expressible*, and take the jsonb string list out of the many-valued attribute under *Refused* (a many-valued non-string attribute stays refused). Check both lists against this task's generated-output and TWE021 tests, so each facet sits in exactly one place. Run `dev lint-skills`. Role's golden stays the same unless a Role model uses a new facet. Run `dev regenerate-generated` when a golden changes.
- Generators live in `source/analyzers/timewarp-architecture-analyzers/generators/`. The profile is `source/container-apps/web/platform/domain-model/domain-profile-model.cs`.

- Profile stereotypes and emitter support for G1, G2, and G3
- TWE021 still refuses the reader errors this task does not add; generated mapping asserted for G1–G3
- Analyzer tests
- Skill section "Refused vs. not expressible" updated; `dev lint-skills`

- M1. Let «Index» name a static member of the configuration partial for the filter, emit `.HasFilter(<member>)`, assert it in the generator test and document the form in Aggregate storage.
- M2. Update both Design regions to the emitted statements and the new tags.

## Spec corrections

The description says “the current emitters refuse (TWE021)” for all three facets. As the requirements clarify, only the many-valued attribute was refused. Indexes and defaults previously had no tags.

## Results

Aggregate models can now declare ordered indexes with optional uniqueness and SQL filters, Boolean or SQL column defaults, and required jsonb string lists. An index can reference a static filter through `FilterMember` so the configuration can use `nameof` and enum casts. The model names the converter and comparer supplied by the infrastructure configuration partial. The analyzer tests compile a representative model and check the emitted mapping and the remaining TWE021 cases. No aggregate was ported.

### How to validate

- Smoke by running the generator tests below. Expect a unique filtered composite index, an explicit false default, an empty jsonb array SQL default and the named converter and comparer on the list. Expect TWE021 for non-string lists, optional or derived value-object attributes and single-valued owned parts.
- Smoke the member-only index without a list. Expect a partial configuration with `.HasFilter(OpenLinkIndexFilter)` and TWE021 for invalid or conflicting tags.
- `./bin/dev build` passed with zero warnings and zero errors.
- `./bin/dev test tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-source-generator-tests.cs tests/container-apps/web/web-infrastructure-tests/agent-human-link-open-index-tests.cs` passed in one call. Both project files lack the JARIBU_MULTI guard and the CLI selected their classes by file.
  - `domain-model-source-generator-tests.cs` passed 30 tests across three classes.
  - `agent-human-link-open-index-tests.cs` passed three tests including both live Postgres cases.
- `./bin/dev lint-skills` passed all 17 skills and both evaluation files.
- `./bin/dev regenerate-generated` passed with no golden changes, including Role.
- `./bin/dev check-version` passed for 2.0.0-beta.43.
- `./bin/dev template-smoke` passed for the default generated app.
- `ganda repo audit --fix` passed all 47 checks with zero warnings.

### Review

- Round 1 (2026-12-18), effort 2, roster general. Counts: bug 1 open, nit 1 open; 0 fixed, 0 wontfix.
- M1 (bug): the «Index» Filter is literal SQL only, so AgentHumanLink's `OpenLinkIndexFilter`
  (nameof plus enum casts, task 606) cannot be expressed; let «Index» name a configuration-partial
  member for the filter, as «JsonbStringList» does.
- M2 (nit): the EF emitter Design region and the profile's `Column:` Design entry do not describe
  the new statements and tags.
- Disposition: pending, fix pass requested for M1 and M2. No misread: the Goal restatement matches
  `task.md`, and the Spec corrections note (only the list was TWE021 before) is accurate.
- Paths: `review/review-framework.md`, `review/round-1/general.md`, `review/round-1/merged.md`.
- Round 2 (2026-12-18), effort 2, roster general, scope: fix commit 85f736a9a. M1 fixed («Index»
  `FilterMember` names a configuration-partial member; TWE021 refuses it with `Filter` or when it is
  not an identifier; the generator test compiles the partial). M2 fixed (Design regions updated).
  No new findings.
- Final counts: bug 0 open / 1 fixed / 0 wontfix; suggestion 0 / 0 / 0; nit 0 open / 1 fixed / 0 wontfix.
- Disposition: **clean** (2 rounds, 0 open, no wontfix, no escalations). Goal restatement matches
  `task.md`, so no misread was recorded.
- Paths: `review/round-2/general.md`, `review/round-2/merged.md`, `review/disposition.md`.

## Review

- Round 1: Blocked — open M1, M2

### Fix pass 2

- M1 addressed by supporting a static filter member alongside the existing literal SQL option. The tests compile the configuration partial and verify the emitted expression.
- M2 addressed by updating the reader, emitter and profile Design regions and the Aggregate storage guidance.
- Round 2: Done
