# Review round 1 — general

Written by the host from review/round-1/verdict.json.

- Scope reviewed: 8cc8bc2ea4b6cde0d4f1f41672f36caabf3c29e4..d1c3f8da4c44faf5828f8c6bc242a58c9c4644ae
- Round: 1
- Axis: general
- Reviewer: reviewer-claude (claude-opus-5-6)
- Answer: Blocked

## Findings


### M1 — Severity: suggestion — Status: open

- Location: source/analyzers/timewarp-architecture-analyzers/generators/cross-model-references.cs:68

Opportunity (deletion). The clause `domainModel.RelationshipsEquatableArray.Any(... Dependent == ... && ForeignKeyName == classModelAttribute.Name)` can never decide the outcome. Trigger (produced by reading the paths): OwnershipGraph.ReportCollisions (ownership-graph-checks.cs:31) already adds a TWE022 error when a dependent has an attribute with the relationship's FK name. DomainModelReader.Read then drops that model before it reaches `definitions`, so Resolve never sees it. The only relationships ReportCollisions skips have a value-object part, and that dependent has no IdTypeName, so the next check refuses it anyway. Impact: the conflict rule appears to have two owners, and the 'conflicting reference declarations' message cannot appear for a conflict with a local association. Fix: delete the clause, keep `tags.Count != 1`, and reword the message to cover duplicates only. Recurrence: add one generator test with a strict model whose «Reference» property shares its name with an association FK, and assert the existing TWE022. That covers the task's 'conflicting' criterion, which no test covers today.

### M2 — Severity: suggestion — Status: open

- Location: tests/analyzers/timewarp-architecture-sourcegenerator-tests/domain-model-reference-tests.cs:63

Opportunity (missing test coverage). The generator tests resolve only local models. Both OwnerPrincipalId references use the other path, which reads the AssemblyMetadata key exported from the typed id's assembly (CrossModelReferences.Exports and the `imports` count). Only the positive case runs, and only as a side effect of building the app. Trigger: a change to the export prefix match, the id display-name comparison or the ambiguity count. Impact: a wrong or duplicate exported key could be accepted, or a valid one refused, with no analyzer test failing. The task asks for positive and negative generator tests for missing, ambiguous and incompatible targets. Also untested: «ExportKey» on a class with no typed Id, a duplicate «ExportKey», and a Logical policy on an optional property. Fix: add an assembly-level AssemblyMetadata key to the fixture's ids assembly (WidgetIdsSource already compiles separately), for example for CustomerId. Then assert that: a Logical reference to it resolves with no local model; a wrong class or a key exported for a different id type reports 'missing or ambiguous'; a local model plus a matching export is ambiguous; and the ExportKey and optional-Logical misuses report TWE021. Recurrence: those tests.

### M3 — Severity: suggestion — Status: open

- Location: source/container-apps/web/platform/domain-model/domain-profile-model.cs:144

Opportunity (documentation drift). The new shapes are missing from the regions and tables that list every shape. (1) The domain-profile-model.cs Design region describes each stereotype but not ExportKey, Reference or ReferencePolicy, and it still says only strict composition generates EF configuration for a non-root entity. (2) The domain-model-model.cs Design region lists each record but not DomainReference, DomainClass.ExportKey, DomainClass.ReferencesEquatableArray or DomainResolvedType.ExportedKeysEquatableArray. (3) In entity-type-configuration-emitter.cs, the Purpose and the 'Emit' entry omit the <Entity>References source now emitted for a non-composed entity. (4) The domain-model-reader.cs Design region does not mention the second pass that resolves references after every model is mapped. (5) The TWE021 row in AnalyzerReleases.Unshipped.md does not mention cross-model reference failures. (6) In ownership-and-deletion.md, the matrix row 'Typed id, no line | None | None | No foreign key' now contradicts a typed id tagged CascadeWhileLinked. Impact: an agent reading the profile or the matrix learns that these tags do not exist, or that a typed id never has an FK. Fix: add a short entry in each place, and limit the matrix row to a typed id with no «Reference», pointing to the Cross-model references section. Recurrence: none proposed; this is prose judgement under tw-agent-context-regions.

## Reviewer notes

I read the full diff outside the kitchen, plus the unchanged code it depends on: DomainModelReader, DomainClassReader, OwnershipGraph and its checks, both generators, the EF emitter, the feedback mapping and models, the ownership guidance and the generator test fixture.

Resolution: references are resolved after all models are mapped, so discovery order does not matter. Bound type names are de-duplicated per model, so an exported key is not double counted. A model that is also compiled into web-infrastructure resolves locally there. Diagnostics come only from the domain generator, so an error is reported once. EquatableArray treats a default value as empty, so the new init properties are safe for caching.

Mapping: the generated HasOne/WithMany/HasForeignKey/IsRequired(false)/Cascade matches the removed handwritten mapping. CascadeWhileLinked is refused on strict models, on roots, on required properties, on non-root targets, on imported targets and on a second cascade. Ordinary association Cascade is still refused in OwnershipGraph. Owner references produce no FK.

Tests: the PostgreSQL tests use the real mappings and check the catalog, fresh contexts, four delete modes in both directions, stale principals, unlinked and pending uploads, and rollback. The recorded Results cover the build, targeted tests, regenerate, version check, skill lint, template smoke and audit.

Conclusion: no behaviour bug found. Three suggestions remain: an unreachable conflict clause (M1), missing generator tests for the exported-key path and related refusals (M2), and stale Design regions and guidance rows (M3). The implementer restatement matches the task, so there is no misread.
