# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3999a8232bf0fe2550f16917564051ae5cc126a5..a890c9d4b08d6e35d9d2665cb3a4d4d0b2d01bd9
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 0 | 0 | 0 |
| suggestion | 3 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: suggestion — Status: open

- Axis: general
- Location: skills/tw-aggregate-pattern/SKILL.md:199

Opportunity (documentation drift; the task says Propagation: required).

After this port, the 'Which types are modelled' section still lists `ProfileAvatar` under 'not modelled yet' (line 199, beside FeedbackAttachmentBytes). The «Row» bullet (lines 239-248) still says 'The class and EF configuration share the holder namespace' and documents RowForeignKey without the new `UsePrincipalMapping` option. The skill ships in generated apps, so the next agent will think the avatar is still hand-written and will not know the option exists.

Fix:
- Move ProfileAvatar into the modelled list, naming the holder `web/features/profile/profiles-model.cs` and the partial `profile-avatar-domain.cs`, as the ProtectedSecret, PrincipalRoleAssignment and ledger bullets do.
- Document `RowForeignKey(..., UsePrincipalMapping: true)` in the «Row» bullet. Say that it puts the row and its mapping in the principal configuration's Infrastructure namespace, reuses the principal's SchemaName (same named schema, aggregate-root principal, refused otherwise), and keeps lengths as literals in the mapping with no public MaxLength constants on the row.
- Add a why: note for 638-010.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/domain-model-emitter.cs:32

Opportunity (Design region drift).

- domain-model-emitter.cs lines 32-37 say each «Column» with MaxLength > 0 gets a public const on its class, which the EF configuration reads, so the length is written once. Lines 45-46 say MaxLengthConstant returns null only when the attribute has no MaxLength. Since this change, MaxLengthConstant also returns null for a row with RowForeignKey UsePrincipalMapping.
- entity-type-configuration-emitter.cs line 21 says HasMaxLength reads the class's MaxLength constant. It now also writes a literal (the new `else if (domainAttribute.MaxLength > 0)` branch at line 282).
- entity-type-configuration-emitter.cs line 13 says SchemaName is emitted whenever Schema is set. A UsePrincipalMapping row now emits none and passes `<Principal>EntityTypeConfiguration.SchemaName` to ToTable.

Only domain-profile-model.cs's Design region was updated. Fix: add the UsePrincipalMapping exception to both emitters' Design regions: no constant, a literal HasMaxLength, the principal's SchemaName, and the Infrastructure namespace for the row.

### M3 — Severity: suggestion — Status: open

- Axis: general
- Location: .template.config/template.json:149

Opportunity (validation record gap).

The change deletes the `(!postgres)` exclusions for profile-avatar-infrastructure.cs and profile-avatar-entity-type-configuration-infrastructure.cs. As a result, the renamed partial profile-avatar-domain.cs, the new profile-avatar-limits-ids.cs and the moved profile-id-ids.cs now compile in a postgres-off app, together with a ProfilesModel that uses the new UsePrincipalMapping path. work.md says the partial compiles 'in a generated web app without Postgres'. However, How to validate records only `./bin/dev template-smoke`, whose default variant has postgres on (template.json postgres defaultValue true).

AGENTS.md asks for `--matrix` on a template-symbol change, and sibling 638-006 round 1 M2 raised the same gap. Fix: run `./bin/dev template-smoke --matrix`, or at least the postgres-off variant. Record the result under ### How to validate, confirming that SmokeNoPostgres builds with the generated ProfileAvatar row and partial, and has no EF configuration.

## Reviewer summary

Round 1 review of task 638-010 (effort 2, general axis) at a890c9d4b. I reviewed the task's product commit b136ba8c2 (3999a8232..HEAD) against task.md, the Goal restatement and the implementer's Results and How to validate record. Per the contract I ran no build, test, audit or hook; my commands were ganda context, read-only git and grep/read.

The Goal restatement repeats the task almost word for word, so there is no misread.

The port is correct:
- ProfilesModel now defines the ProfileAvatar «Row»: key ProfileId, a required one-to-one cascade RowForeignKey to Profile, ContentType 32, Hash 16, Bytes as bytea.
- The hand-written partial (renamed to profile-avatar-domain.cs) keeps Replace and RequireText. It adds Create, which keeps the null-bytes check, over the generated private constructor, and EfProfileAvatarStore calls Create.
- The row and its generated configuration stay in Profiles.Infrastructure. The configuration keeps TableName, uses ProfileEntityTypeConfiguration.SchemaName, the key, ValueGeneratedNever, the cascade FK and bytea. The hand-written configuration is deleted.
- The length limits keep one source. ProfileAvatarLimits in web-ids feeds both the ProfileAvatarRules constants and the model facets.
- ProfileId moves to web-ids under the same full name, because of TWA0009. The skill's path reference was updated.
- The member diff was checked and stated: constructor accessibility, public members, no Version.
- has-pending-model-changes is recorded clean.
- The tests cover Create's checks, Definition() lists both classes, the generator test covers the shared namespace and schema and refuses a schema mismatch, and the recorded Postgres persistence test round-trips an avatar.
- The goldens are committed.

The new generator knob is RowForeignKey(UsePrincipalMapping: true). It does three things:
- puts the row and its mapping in the principal's Infrastructure namespace;
- reuses the principal's SchemaName;
- drops the public MaxLength constants and has the mapping write the length literal.
It is validated to need an aggregate root in the same named schema.

Three findings are open, all suggestions:
- M1: skills/tw-aggregate-pattern still lists ProfileAvatar as not modelled yet. It does not document UsePrincipalMapping, and it says a row's class and configuration always share the holder namespace. The task says Propagation: required.
- M2: the Design regions of domain-model-emitter.cs and entity-type-configuration-emitter.cs still say every MaxLength gets a public constant that the mapping reads, and that SchemaName is emitted whenever Schema is set. Under UsePrincipalMapping neither is true any more.
- M3: the change removes the (!postgres) template exclusions for the avatar files. profile-avatar-domain.cs and the new web-ids file now compile in the postgres-off variant, and work.md claims they do, but only the default (postgres-on) template-smoke is recorded. AGENTS.md asks for --matrix on a template-symbol change, and sibling 638-006 took the same finding.

A fix pass is needed.

## Reviewer detail

fix pass needed for open findings M1 M2 M3
