# Round 1 — general
**Date:** 2026-12-18
**Scope reviewed:** d705d9817..cd4a6f04f (branch vs master merge base; product diff, goldens, and the kitchen record)

## Summary

The change adds a `«ReadOnly»` property stereotype to `DomainProfile`. The reader turns it into `DomainAttribute.IsReadOnly`. The domain emitter then writes `{ get; }`, and the EF configuration emitter maps the property explicitly. AgentHumanLink marks AgentPrincipalId, HumanPrincipalId and CreatedAt with it, and the Design region is updated. The goldens show exactly those three properties changing, plus three explicit `builder.Property` lines. The work is correct for the one current consumer. The recorded Results cover regenerate, build, the generator test, the live fresh-context round trip, the pending-model-changes check, and the audit, so every checklist item has evidence. The goal restatement copies the task verbatim, so nothing was misread. One gap: the reader accepts `«ReadOnly»` in combinations where it is meaningless or produces a property no code can assign. Every other facet in this reader refuses its illegal combinations.

## Issues

### Issue 1 — Severity: suggestion
- File: source/analyzers/timewarp-architecture-analyzers/generators/domain-class-reader-storage.cs:161
- Description: Opportunity (types over discipline). `«ReadOnly»` is read with a bare `Exists(...)` and never validated against the other facets. Trigger: `.Attribute("ArchivedAt", "DateTimeOffset", "0..1", a => a.Apply(new Column(OmitFromConstructor: true)).Apply(new ReadOnly()))`. `OmitFromConstructor` drops the attribute from the constructor (domain-model-emitter.cs:105), and `IsReadOnly` emits `{ get; }` (domain-model-emitter.cs:146). The result is a get-only auto-property that neither the constructor nor the hand-written partial can ever assign; only EF can, through the backing field. That breaks the facet's own stated intent in the `domain-profile-model.cs` Design region: "A stored entity property assigned at construction." The generator emits it silently, and a domain author only finds out when the partial fails to compile with CS0200, far from the model line. `«ReadOnly»` on a derived attribute (already `{ get; }` and ignored by EF) or on a `«ValueObject»` attribute (records are already get-only) is a silent no-op that hides a modelling mistake. No current model hits these paths, so nothing is broken today.
- Suggestion: In the reader, next to the `OmitFromConstructor` check, add `errors.Add(attributeLabel + " needs a stored, constructor-assigned entity attribute for «ReadOnly»")` when `ReadOnly` is combined with `omitFromConstructor`, `classModelAttribute.IsDerived`, or `isValueObject`. Add a `ShouldRefuse(ProbeWith(...), "for «ReadOnly»")` case beside the existing `OmitFromConstructor` refusal (domain-model-source-generator-tests.cs:300). Recurrence: the reader diagnostic plus that refusal test.
- Status: open
