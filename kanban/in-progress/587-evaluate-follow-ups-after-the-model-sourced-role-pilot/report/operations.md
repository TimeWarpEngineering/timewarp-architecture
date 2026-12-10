# Operations in the model as generated partial signatures

**Item:** Q2 (b). Operations in the model, emitted as partial signatures. Needs untyped
operations (G4) in Ramani.

**Recommendation:** File two tasks, Ramani first, then architecture. Briefs are in
[analysis.md](analysis.md).

## What the pilot left

Steven's resolution kept operations out of the pilot model. The four methods stay wholly in
`role-domain.cs`: `UpdateDetails`, `SetPermissions`, `SetAgentScopes`, and `EnsureRemovable`.
`roles-model.cs` says so in its Design region. The revised lean, which Steven accepted, was to
do (b) once G4 exists, because the diagram is half the point of the model.

Pele already draws an operations compartment from `ModelClass.Operations`
(`timewarp-ramani-classes-pele/class-diagram-writer.cs`). With no operations on the class, that
compartment is empty. Nothing else is missing from the diagram for Role.

## Why it does not compile today

`ClassBuilder.Operation<T>` requires `T : class, IModelRecord<T>` (`class-builder.cs`). The
generated record is that `T`. A domain-profile model calls `.Records(RecordEmission.Off)`, so
there is no record to name. Ramani's reader readme says the same thing: a records-off model has
nothing for `Operation<T>`, `Pre`, or `Post` to name, and operations stay out until an untyped
form exists.

Task 044 shipped the reader and the opt-out and recorded G4 as out of scope. No later Ramani
task adds it. The local Ramani tree and the architecture pin are both `1.0.0-beta.29`.

The architecture reader refuses the shape even if the model could say it. `DomainClassReader`
adds TWE021 when `OperationsEquatableArray` is non-empty: "operations stay hand-written and out
of the model (task 580 Q2 (a))".

## What the follow-up should emit

Ramani's own operation emitter (`operation-emitter.cs`) is the wrong shape for Role. It emits a
public method that forwards to a private `NameCore` partial, and with `Guarded` it pastes
`Pre` and `Post` lambdas. Those lambdas are `Func<T, bool>` on the generated record. Role's
methods are the public methods TWA0040 already checks. A second `Core` name would hide them
from that check or duplicate them.

The architecture generator should emit the signature only:

```csharp
public partial void UpdateDetails(string name, string description);
public partial void SetPermissions(IEnumerable<string> permissionIds);
public partial void SetAgentScopes(IEnumerable<string> scopes);
public partial void EnsureRemovable();
```

`role-domain.cs` gains `partial` on those four methods and keeps the bodies. `partial` does not
appear in metadata, so the task 586 member diff still holds. A declaration with no body fails
the build, which is the check Q2 (b) wanted.

The parameter type has to be the type the method already has. Ramani's `TypeOf` rewrites a
collection multiplicity to `IReadOnlyList<T>`. `SetPermissions` takes `IEnumerable<string>`.
The architecture emitter must write the model's type name, and the multiplicity stays for the
diagram (`permissionIds : IEnumerable<string> [0..*]`).

`Create` stays hand-written. The factories are static, they mint ids, and they were not part of
the four operations in the RFC disposition.

## What stays out

`Pre`, `Post`, and `Guarded` stay out of G4 and out of the architecture emitter. The RFC's lean
was untyped operations that allow `Parameter` and `Returns` and not conditions. Role's checks
are catalog lookups and `EnsureDetails`, which are behavior, and 4B already keeps behavior in
`Invariants` and in the method bodies. An untyped operation on a records-on model should be a
CM diagnostic, so the record emitter never has to reconcile an explicit type name with
`TypeOf`.

## Proof the architecture task should meet

Metadata of `Role` unchanged. Existing Role tests unedited. `RolesModel.Definition()` returns
the four operations. `dev build` stays at 0 warnings, so TWA0040 still sees the public
mutations. The golden updates. `has-pending-model-changes` stays clean, because a method is not
a column.
