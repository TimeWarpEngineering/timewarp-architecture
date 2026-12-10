# 4C: generated structural invariants, and invariant messages

**Item:** A generated nested `Invariants` for the structural rules the profile states
(`«Column»` `{NonBlank}` becomes `NotEmpty`, `{MaxLength}` becomes `MaximumLength`), plus a
hand-written partial for the rest. Together with a Ramani decision on invariant messages.
Decision 4C. The pilot shipped 4B.

**Recommendation:** Leave `Invariants` hand-written. Leave `ClassInvariant` as a name and a
predicate. Do not file a Ramani task for a message tag.

## What the profile already enforces

`DomainProfile.Column` carries `MaxLength` and `NonBlank`. The domain emitter uses them in one
place: a value object's constructor (`ThrowIfNullOrWhiteSpace` for `NonBlank`,
`ThrowIfGreaterThan` on `Length` for `MaxLength`). `PermissionGrant` in
`goldens/domain-model/roles/permission-grant.g.cs` is that output. The EF emitter adds
`HasMaxLength` wherever `MaxLength` is set, on an entity or a value object, and it reads the
constant the domain emitter wrote so the length is stated once.

The entity constructor does not check `NonBlank` or `MaxLength`. It assigns the parameters.
`DomainProfile`'s Design region says `NonBlank` makes a value object's constructor refuse a
blank string. It does not mention `Invariants`.

Role's `Invariants` is four rules: `NotEmpty` on `Name` and `Description`, and the two catalog
membership rules with their messages. `Name` and `Description` have no `«Column»` in
`roles-model.cs`. The model says they are required text with no length, because the contracts
cap neither. A generated structural validator would emit nothing for Role's root. The grant
lengths are already constructor checks. Putting `MaximumLength` into `Invariants` as well would
add a save-time failure the hand-written Role does not have. The RFC rejected that for the
pilot. The pilot's result does not add a reason to accept it now.

## Messages

`ClassInvariant` has `Name` and `Predicate` (`uml/class-invariant.cs`). The predicate is a C#
expression pasted into the generated record. There is no message and no error code. The two
catalog rules are the ones that need a message ("Each permission must be in the permission
catalog."). A predicate string cannot say that, and those predicates call `RoleCatalog`, which
is behavior 4B kept out of the model.

Decision 1 did not make UML Constraint an extension target, so a message stereotype on
Constraint is a Ramani profile-mechanism change, not a tag on the domain profile. A third
argument on `Invariant(name, predicate, message)` would store a string the generator has no
consumer for. Role's structural rules are either already constructor checks or absent from the
model. FeedbackItem's validator is mostly behavioral (dense sequences, status matches the last
change, kind-dependent nulls). No aggregate is waiting on a message field.

The statement task 586 recorded stays: the model is the source of structure, not of the rule
set. Profile constraints still fail only in `Definition()`, not in the build. Generated
`Invariants` would make a `«Column»` tag a save-time rule, which is a second meaning for a tag
that already has a meaning on value objects.

## What would make this worth reopening

An aggregate whose hand-written `Invariants` is almost only `NotEmpty` and `MaximumLength` on
strings the model already marks with `«Column»`, and whose messages are the stock validator
text. Role is not that aggregate. FeedbackItem is not either.
