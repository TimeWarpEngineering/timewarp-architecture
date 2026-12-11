# Generate Role's four operation signatures as partial declarations from the model

## Description

From task 587, which evaluated the follow-ups to the Role pilot. Steven approved this on 2026-12-11. The Role class model (task 586) holds
structure only. This task adds Role's four operation signatures to the model and generates them as
`partial` declarations, so the class diagram shows them and a missing body fails the build.

Blocked until timewarp-ramani task 047 (untyped operations, G4) is merged and released to
nuget.org. Move the `TimeWarp.Ramani.Classes` and `TimeWarp.Ramani.Classes.Generators.Sources`
pins to that release in this change.





`TimeWarp.Ramani.Classes.Generators.Sources` pins moved to that release in the same change.

**Scope:**

- Lift the TWE021 in `domain-class-reader.cs` that refuses every operation. An operation is
  allowed on a domain-profile class. `Pre`, `Post`, and a guarded operation stay TWE021, because
  G4 does not carry them and this generator must not invent bodies.
- Emit `public partial void Name(<parameters>);` on the generated class partial. The parameter
  type is the bound `TypeName`, not Ramani's `TypeOf` rewrite (`0..*` becomes
  `IReadOnlyList<T>` there). Role's setters take `IEnumerable<string>`, and the partials have to
  match the methods that already exist. No return type when the model omits `Returns`.
- Put the four operations on `RolesModel`: `UpdateDetails(string, string)`,
  `SetPermissions(IEnumerable<string>)`, `SetAgentScopes(IEnumerable<string>)`,
  `EnsureRemovable()`. Add `partial` to those four methods in `role-domain.cs`. The bodies stay.
  `Create` stays hand-written. `partial` is not part of the metadata signature.
- A throwaway model in the generator tests covers a missing body (the declaration alone does not
  satisfy the partial) and a `Pre` (TWE021). Role is the switch, in the same task, because the
  proof is that Role's surface does not change.

**Proof:** metadata diff of `Role` unchanged, including the four methods; existing Role tests
unedited; `RolesModel.Definition()` reports the four operations; `dev build` 0 warnings
(TWA0040 still sees the public mutations); golden regenerated; `dotnet ef migrations
has-pending-model-changes` clean, since a method is not a column.

**Out of scope:** operation bodies, preconditions, postconditions, factories, and any other
aggregate.


## Checklist

- [ ] Ramani pins moved to the release that ships 047
- [ ] TWE021 lifted for plain operations; `Pre`, `Post` and guarded operations stay TWE021
- [ ] Generator emits `public partial void Name(<parameters>);` from the bound `TypeName`
- [ ] Four operations on `RolesModel`; `partial` added to the four methods in `role-domain.cs`
- [ ] Throwaway-model generator tests: missing body fails, `Pre` gets TWE021
- [ ] Proof: Role metadata diff unchanged; existing Role tests unedited; golden regenerated;
      `has-pending-model-changes` clean; `dev build` 0 warnings
