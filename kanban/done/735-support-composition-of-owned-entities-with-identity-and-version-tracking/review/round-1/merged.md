# Review round 1 — merged

Written by the host from review/round-1/verdict.json.

- Scope reviewed: b4a415b34bea17c3567cce1fcf7d9839651c47c5..4f3e88dad359c8b7926e9dacdad575b71716d8e2
- Round: 1
- Axis: merged
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked
- Sources: general

## Counts

| Severity | open | fixed | wontfix |
|----------|------|-------|---------|
| bug | 1 | 0 | 0 |
| suggestion | 1 | 0 | 0 |
| nit | 0 | 0 | 0 |

## Issues


### M1 — Severity: bug — Status: open

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:114

Violation. The generated owner guard targets the wrong table for a value object composed by an entity part when the root has a schema. EmitConfiguration (lines 144-149) gives a composed Entity its root's Schema, but only on a local copy. GuardSql reads ownerDomainClass.Schema from the unmodified model class, which is null for the entity. Trigger: a strict model with AggregateRoot(Schema: "sales") composing an Entity that composes a ValueObject. The reader accepts this shape (wholeIsEntity includes Entity) and ReportGraph passes it. No org model has the nested value object yet, but every product aggregate root sets a Schema (roles, feedback, profiles, agent_links), and this change is what makes the shape generate. Impact: EF maps the nested table to "sales"."Note" while the guard Sql says CREATE TRIGGER ... ON "Note". Apply or the migration then fails with an undefined table, or attaches the trigger to a same-named table on the search path and leaves the real owner column unguarded. Found by reading the code; no command was run. Fix: resolve the effective Table and Schema of a composed entity once, for example when OwnershipGraph.Map builds the model or in one helper, and have both EmitConfiguration and GuardSql use it. Recurrence: a generator test with a root that has a Schema, an Entity part and a nested ValueObject, asserting that the ToTable schema and the guard's table and function schema agree for both collections. The current teaching model sets no schema, so no test covers a schema-qualified entity guard.

### M2 — Severity: suggestion — Status: open

- Axis: general
- Location: source/analyzers/timewarp-architecture-analyzers/generators/entity-type-configuration-emitter.cs:148

Opportunity. A composed Entity's own Table and Schema tags are silently discarded. Line 148 overwrites them with the Owned table and the root's schema, with no diagnostic. The Design region in source/container-apps/web/platform/domain-model/domain-profile-model.cs:35-36 says Table and Schema name the entity's EF table. Line 108 of that file still says a non-root Entity gets no generated EF configuration, which this change makes false for strict composition. Trigger: Apply(new DomainProfile.Entity(Table: "order_lines")) on a composed part. No org model does this today. Impact: the table is named OrderLine instead, with no message, and the profile source shipped to generated apps describes the wrong behavior. Fix: report TWE022 when a composed Entity carries Table or Schema, pointing to Owned(Table) on the whole end and the root's Schema. Update lines 35-36 and 108 of domain-profile-model.cs to state the strict composition rule. Recurrence: a Refuse test in domain-model-ownership-tests.cs for the tagged part.

## Reviewer summary

Round 1 review of task 735 at 4f3e88dad found one bug and one suggestion, both open, so a fix pass is needed.

The core of the change is sound. The composition foreign key is marked and resolved before any other principal. A missing tracked owner or a changed owner fails the save. The root version advances once per save. The PostgreSQL tests cover stale rollback, reparenting, null and unknown owners, and all the delete paths.

M1 (bug): the owner-guard SQL ignores the schema an entity part inherits from its root. A value object composed by an entity part gets a trigger on an unqualified table that does not exist there. M2 (suggestion): Table and Schema tags on a composed Entity are silently dropped, and the DomainProfile Design region still describes the old behavior.

I ran no build, test, audit or targeted command. Both findings come from reading the generator code. The recorded results cover the build, targeted tests, template smoke, skill lint, audit and version check. The implementer restatement matches the task, so I recorded no misread. I added a short round 1 note under Results in work.md and left it unstaged.

## Reviewer detail

fix pass needed for open findings M1, M2
