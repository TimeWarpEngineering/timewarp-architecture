# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b4a415b34bea17c3567cce1fcf7d9839651c47c5..4f3e88dad359c8b7926e9dacdad575b71716d8e2
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: bug — Status: open

- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:114

Violation. The generated owner guard targets the wrong table for a value object composed by an entity part when the root has a schema. EmitConfiguration (lines 144-149) gives a composed Entity its root's Schema, but only on a local copy. GuardSql reads ownerDomainClass.Schema from the unmodified model class, which is null for the entity. Trigger: a strict model with AggregateRoot(Schema: "sales") composing an Entity that composes a ValueObject. The reader accepts this shape (wholeIsEntity includes Entity) and ReportGraph passes it. No org model has the nested value object yet, but every product aggregate root sets a Schema (roles, feedback, profiles, agent_links), and this change is what makes the shape generate. Impact: EF maps the nested table to "sales"."Note" while the guard Sql says CREATE TRIGGER ... ON "Note". Apply or the migration then fails with an undefined table, or attaches the trigger to a same-named table on the search path and leaves the real owner column unguarded. Found by reading the code; no command was run. Fix: resolve the effective Table and Schema of a composed entity once, for example when OwnershipGraph.Map builds the model or in one helper, and have both EmitConfiguration and GuardSql use it. Recurrence: a generator test with a root that has a Schema, an Entity part and a nested ValueObject, asserting that the ToTable schema and the guard's table and function schema agree for both collections. The current teaching model sets no schema, so no test covers a schema-qualified entity guard.

### M2 — Severity: suggestion — Status: open

- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:148

Opportunity. A composed Entity's own Table and Schema tags are silently discarded. Line 148 overwrites them with the Owned table and the root's schema, with no diagnostic. The Design region in source/container-apps/web/platform/domain-model/domain-profile-model.cs:35-36 says Table and Schema name the entity's EF table. Line 108 of that file still says a non-root Entity gets no generated EF configuration, which this change makes false for strict composition. Trigger: Apply(new DomainProfile.Entity(Table: "order_lines")) on a composed part. No org model does this today. Impact: the table is named OrderLine instead, with no message, and the profile source shipped to generated apps describes the wrong behavior. Fix: report TWE022 when a composed Entity carries Table or Schema, pointing to Owned(Table) on the whole end and the root's Schema. Update lines 35-36 and 108 of domain-profile-model.cs to state the strict composition rule. Recurrence: a Refuse test in domain-model-ownership-tests.cs for the tagged part.

## Reviewer notes

Reviewed the full diff against the task and the restatement: reader, ownership graph, domain and EF emitters, AggregateDbContext, teaching fixture, generator and PostgreSQL tests, the aggregate skill and its ownership reference, and the recorded results.

Root resolution is correct. The marked foreign key wins over the Customer association, an untracked owner or a changed owner throws before the save, and roots are deduplicated so the version moves once. Value objects under an entity part still walk up to the root.

Non-strict models are unaffected, because any entity composition makes a model strict. The value-object mapping text is unchanged apart from indentation. The changed assertions in existing tests follow from the added composition and do not weaken a check.

The migration, rollback and version-bypass guidance matches the generated trigger and function names. The recorded gates cover the change.

Two gaps remain, both from the entity's effective table and schema being computed only inside EmitConfiguration: the guard SQL does not see the inherited schema (M1), and the entity's own tags are dropped silently while the profile Design region is stale (M2).
