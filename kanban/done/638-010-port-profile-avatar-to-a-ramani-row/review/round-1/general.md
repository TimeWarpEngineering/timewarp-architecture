# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 3999a8232bf0fe2550f16917564051ae5cc126a5..a890c9d4b08d6e35d9d2665cb3a4d4d0b2d01bd9
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-5)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: skills/tw-aggregate-pattern/SKILL.md:199

Opportunity (documentation drift; the task says Propagation: required).

After this port, the 'Which types are modelled' section still lists `ProfileAvatar` under 'not modelled yet' (line 199, beside FeedbackAttachmentBytes). The «Row» bullet (lines 239-248) still says 'The class and EF configuration share the holder namespace' and documents RowForeignKey without the new `UsePrincipalMapping` option. The skill ships in generated apps, so the next agent will think the avatar is still hand-written and will not know the option exists.

Fix:
- Move ProfileAvatar into the modelled list, naming the holder `web/features/profile/profiles-model.cs` and the partial `profile-avatar-domain.cs`, as the ProtectedSecret, PrincipalRoleAssignment and ledger bullets do.
- Document `RowForeignKey(..., UsePrincipalMapping: true)` in the «Row» bullet. Say that it puts the row and its mapping in the principal configuration's Infrastructure namespace, reuses the principal's SchemaName (same named schema, aggregate-root principal, refused otherwise), and keeps lengths as literals in the mapping with no public MaxLength constants on the row.
- Add a why: note for 638-010.

### M2 — Severity: suggestion — Status: open

- Location: source/analyzers/timewarp-architecture-analyzers/generators/domain-model-emitter.cs:32

Opportunity (Design region drift).

- domain-model-emitter.cs lines 32-37 say each «Column» with MaxLength > 0 gets a public const on its class, which the EF configuration reads, so the length is written once. Lines 45-46 say MaxLengthConstant returns null only when the attribute has no MaxLength. Since this change, MaxLengthConstant also returns null for a row with RowForeignKey UsePrincipalMapping.
- entity-type-configuration-emitter.cs line 21 says HasMaxLength reads the class's MaxLength constant. It now also writes a literal (the new `else if (domainAttribute.MaxLength > 0)` branch at line 282).
- entity-type-configuration-emitter.cs line 13 says SchemaName is emitted whenever Schema is set. A UsePrincipalMapping row now emits none and passes `<Principal>EntityTypeConfiguration.SchemaName` to ToTable.

Only domain-profile-model.cs's Design region was updated. Fix: add the UsePrincipalMapping exception to both emitters' Design regions: no constant, a literal HasMaxLength, the principal's SchemaName, and the Infrastructure namespace for the row.

### M3 — Severity: suggestion — Status: open

- Location: .template.config/template.json:149

Opportunity (validation record gap).

The change deletes the `(!postgres)` exclusions for profile-avatar-infrastructure.cs and profile-avatar-entity-type-configuration-infrastructure.cs. As a result, the renamed partial profile-avatar-domain.cs, the new profile-avatar-limits-ids.cs and the moved profile-id-ids.cs now compile in a postgres-off app, together with a ProfilesModel that uses the new UsePrincipalMapping path. work.md says the partial compiles 'in a generated web app without Postgres'. However, How to validate records only `./bin/dev template-smoke`, whose default variant has postgres on (template.json postgres defaultValue true).

AGENTS.md asks for `--matrix` on a template-symbol change, and sibling 638-006 round 1 M2 raised the same gap. Fix: run `./bin/dev template-smoke --matrix`, or at least the postgres-off variant. Record the result under ### How to validate, confirming that SmokeNoPostgres builds with the generated ProfileAvatar row and partial, and has no EF configuration.

## Reviewer notes

Scope: 3999a8232..a890c9d4b, product commit b136ba8c2. I reviewed:
- template.json, the two profiles goldens and profiles-model.cs;
- profile-avatar-domain.cs, which replaces profile-avatar-infrastructure.cs, and the deleted hand-written configuration;
- profile-avatar-limits-ids.cs, ProfileAvatarRules and the ProfileId move to web-ids;
- the EfProfileAvatarStore call site;
- the generator changes (DomainRowForeignKey.UsePrincipalMapping in the reader, model, domain emitter and EF emitter, and the domain-profile-model stereotype and Design region);
- the new avatar Create test, the row generator test and the updated definition test.

The checks pass:
- The generated configuration matches the deleted one in table, schema, key, ValueGeneratedNever, lengths 32 and 16, bytea and the cascade one-to-one FK. The added IsRequired on the FK and the dropped explicit UpdatedAtUtc IsRequired are no-ops for EF, and has-pending-model-changes is recorded clean.
- The constructor parameter names and order are unchanged, and it is now private.
- ProfileId stays get-only and the other four properties keep private setters.
- Create, Replace and RequireText behave as before. The only call site uses Create.
- The length numbers keep one source, ProfileAvatarLimits.
- ProfileId keeps its full name.
- The reader refuses UsePrincipalMapping unless the principal is an aggregate root in the same named schema, so the unqualified `<Principal>EntityTypeConfiguration.SchemaName` reference always resolves in the shared namespace.
- The Goal restatement matches the task, so there is no misread.

No Violations. Three Opportunities are open: M1, tw-aggregate-pattern skill drift; M2, emitter Design-region drift for the UsePrincipalMapping exceptions; M3, no postgres-off template smoke recorded although the change makes the avatar files compile in that variant.
