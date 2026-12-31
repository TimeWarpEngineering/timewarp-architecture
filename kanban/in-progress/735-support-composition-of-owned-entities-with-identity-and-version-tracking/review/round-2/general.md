# Review round 2 — general

Written by the host from review/round-2/verdict.json.

- Scope reviewed: 4f3e88dad359c8b7926e9dacdad575b71716d8e2..369e2f6bd4e041b96108dca9be112bba1df9966e
- Round: 2
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Done

## Findings


### M1 — Severity: bug — Status: fixed

- Location: source/analyzers/timewarp-architecture-analyzers/generators/ownership-graph.cs:75

Violation, now fixed. The owner guard for a value object composed by an entity part ignored the schema the entity inherits from its root, so the trigger targeted an unqualified table. Fix verified by reading: OwnershipGraph.Map writes the effective Table and Schema into the domain class, the local copy in EmitConfiguration is gone, and GuardSql reads the same class. An entity can only be composed by an aggregate root, so the owner's schema is always the root's own tag and class order does not matter. Recurrence is covered by NestedValueObject_Should_ShareRootSchemaWithEntityAndBothGuards, which asserts the mapping, function and trigger schema for both collections.

### M2 — Severity: suggestion — Status: fixed

- Location: source/analyzers/timewarp-architecture-analyzers/generators/ownership-graph.cs:69

Opportunity, now fixed. Table and Schema tags on a composed Entity were silently discarded and the profile Design region described the old behavior. Fix verified by reading: either tag now reports TWE022, pointing to Owned Table on the whole end and Schema on the AggregateRoot, and no source is generated. The domain-profile-model.cs Design region states the strict composition rule. Recurrence is covered by EntityTable_Should_ReportTwe022 and EntitySchema_Should_ReportTwe022.

## Reviewer notes

Reviewed the fix delta 4f3e88dad..369e2f6bd: the ownership graph, the EF configuration emitter, the profile Design region, three new generator tests and the updated Results record. I also read the code the delta reaches: the model reader, the class reader, the graph checks and the aggregate skill.

The effective table and schema now have one owner, the domain model, and both emitters read it. The new Single lookup is safe: Map returns early on any ownership error, and the graph checks already refuse an entity with no owner, several owners or an ApplicationRoot tag. Entity-in-entity composition is refused, so the inherited schema cannot depend on class order. Non-strict models never enter this path, so an uncomposed Entity keeps its tags and still gets no generated configuration.

The new tests assert the generated text for both collections and both refused tags, and no existing assertion was loosened. The recorded build, generator suite and audit cover the fix delta. No new findings.
