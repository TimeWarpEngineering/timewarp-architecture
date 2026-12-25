# RR-analyzers-08 by grok-4.7 (reviewer-grok)

I'll judge only RR-analyzers-08 against the review standard, the finding's evidence, and the cited code.

The finding says `NonBlank` on an entity string is accepted and ignored. I'll read the reader, emitter, and the Design text that is supposed to reject that.

RR-analyzers-08 Revise

`NonBlank: true` on a non-value-object string is stored and changes no generated code. The reader adds TWE021 only when the attribute is not a string (`domain-class-reader-storage.cs:160-163`), and a model with any such error is dropped (`domain-model-reader.cs:142-150`). `BoolTag` is true only for an explicit `true` (`domain-class-reader.cs:361-362`). `EmitValueObject` is the only use of the flag (`domain-model-emitter.cs:234-236`, `ThrowIfNullOrWhiteSpace`). `EmitEntity` assigns the parameter (`:171-174`) for every other kind, including `«Entity»`, `«AggregateRoot»`, and `«Row»`. The EF emitter never reads `NonBlank`; `HasMaxLength` is separate (`entity-type-configuration-emitter.cs:281-288`) and runs only for roots and rows (`:57-60`). Goldens show the split: `permission-grant.g.cs` and `agent-scope-grant.g.cs` throw, and `role.g.cs` assigns `Name` and `Description`.

The trigger is constructed. The only `NonBlank: true` sites are value objects: `roles-model.cs:71` and `:74`, and `widgets-model.cs:43` and `:46`.

The impact and the cited rule do not hold. `domain-profile-model.cs:72` says `NonBlank` makes a value object's constructor refuse a blank string. It does not say an entity forbids blanks. `domain-model-reader.cs:22-31` is the structural allow-list (one stereotype, no abstract class, no generalization, plain operations, the multiplicity and composition rules). "Anything else is TWE021" is the complement of that list. An entity string with `«Column»` is inside the list, so a clean build does not break that sentence. `Key`, `ReadOnly`, `OmitFromConstructor`, and `CopyOnGetField` are refused outside their scope; `NonBlank` is not. That is a missing refusal, not a model that claims a blank name is impossible.

Generating the check would contradict the emitter Design: entity and row constructors assign (`domain-model-emitter.cs:16-22`); only the value-object constructor checks (`:27-29`). `Table` and `Schema` on a non-root `«Entity»` are a different, already stated gap: no generated mapping (`domain-profile-model.cs:95`, `entity-type-configuration-emitter.cs:44`).

Corrected claim: **Opportunity, constructed.** `Column(NonBlank: true)` on a string of an `«Entity»`, `«AggregateRoot»`, or `«Row»` is accepted and emits neither a constructor check nor a store constraint. No model here sets it outside a value object. Fix: report TWE021 unless the class is a `«ValueObject»`. Recurrence: one reader test for that refusal. Do not add `ThrowIfNullOrWhiteSpace` to entity or row constructors, and do not cover `Table` or `Schema` in that test.

Status: complete
