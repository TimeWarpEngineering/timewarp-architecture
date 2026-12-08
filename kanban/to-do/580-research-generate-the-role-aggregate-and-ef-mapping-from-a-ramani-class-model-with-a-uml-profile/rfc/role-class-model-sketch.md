# Sketch: the Role class model with the TimeWarp domain profile applied

**PROPOSAL CODE.** None of this compiles today. It shows the DSL shape that `rfc.md` Decision 1
(lean 1A) and Decision 2 (lean 2B + 2E) would give, and it marks each place where Ramani master
`6b9b217` has no API yet (`GAP G1` to `GAP G5`, listed in `rfc.md` under "Ramani gaps the pilot
hits").

## 1. The profile (lives in timewarp-architecture, not in Ramani)

The profile is ordinary C#. Ramani ships only the mechanism: `Profile`, `Stereotype`,
`[Extends]`, `[StereotypeConstraint]`, and the `Metaclass` enum. The TimeWarp domain profile is
one file in the consumer, next to the generator that reads it.

```csharp
// PROPOSAL CODE (rfc.md Decision 1, lean 1A).
// Suggested home: source/analyzers/timewarp-architecture-attributes/domain-profile/ (web-domain
// already references that project for [TypeStemIdentifier]).
namespace TimeWarp.Architecture.DomainProfile;

using TimeWarp.Ramani.Classes.Profiles;

// UML 2.5.1 §12.3: a Profile is a Package of Stereotypes. Abstract, so it can be a type argument
// of ApplyProfile<T>() and is never instantiated.
[Profile("TimeWarpDomain")]
public abstract class DomainProfile : Profile;

public enum OwnedStorage { SeparateTable, SameTable }

public enum NavigationRead { Field, Custom }

// Stereotype generalization (§12.3.3.4) is C# inheritance. Tagged values are primary-constructor
// parameters: optional-parameter defaults are in metadata, so the generator reads a default
// without running code. An init-property initializer would be IL and invisible to it.
[Extends(Metaclass.Class)]
public record Entity(string? Table = null, string? Schema = null) : Stereotype;

public sealed record AggregateRoot(string? Table = null, string? Schema = null) : Entity(Table, Schema)
{
  // A profile constraint is a C# predicate over the extended element, like a Ramani invariant
  // but compiled (the stereotype type exists before the model, so a lambda is possible here).
  // Build() evaluates it. The generator cannot run it (Decision 1, "Constraints").
  [StereotypeConstraint("ExactlyOneId")]
  public static bool ExactlyOneId(ModelClass extended) =>
    extended.Attributes.Count(attribute => attribute.Has<Id>()) == 1;
}

[Extends(Metaclass.Class)]
public sealed record ValueObject : Stereotype;

// The identity attribute. Its type must carry [TypedId]; the generator checks that from metadata.
[Extends(Metaclass.Property)]
public sealed record Id : Stereotype;

[Extends(Metaclass.Property)]
public sealed record Column
(
  string? Name = null,
  int MaxLength = 0,
  int Precision = 0,
  int Scale = 0,
  bool NonBlank = false
) : Stereotype;

// Applied to the whole's association end of a composition.
[Extends(Metaclass.Property)]
public sealed record Owned
(
  OwnedStorage Storage = OwnedStorage.SeparateTable,
  string? Table = null,
  string? Field = null,
  NavigationRead Read = NavigationRead.Field
) : Stereotype;
```

## 2. The Role model

```csharp
// PROPOSAL CODE (rfc.md Decisions 1 and 2).
// File: source/container-apps/web/features/admin/roles/roles-model.cs. The "-model" layer suffix
// is new (Decision 2, lean 2E): the grammar compiles a -model.cs file into web-domain and
// web-infrastructure, and the file-local class keeps the two copies from clashing.

namespace TimeWarp.Architecture.Features.Admin.Roles;

using TimeWarp.Architecture.DomainProfile;
using TimeWarp.Ramani.Classes;

file static class RolesModel
{
  public static ClassModelDefinition Definition() =>
    ClassModel.Named("roles")
      .ApplyProfile<DomainProfile>()                       // ProfileApplication (§12.3.3.3)
      .Records(RecordEmission.Off)                         // Decision 2: Ramani emits no records
      .Class("Role", static role => role
        .Apply(new AggregateRoot(Table: "roles", Schema: "identity"))
        .Attribute("Id", "RoleId", static id => id.Apply(new Id()))
        .Attribute("Name", "string", static name => name.Apply(new Column(NonBlank: true)))
        .Attribute("Description", "string", static text => text.Apply(new Column(NonBlank: true)))
        .Attribute("IsProductRole", "bool", static flag => flag.Derived())          // GAP G2 (isDerived)
        .Operation("UpdateDetails", static operation => operation                     // GAP G4 (untyped)
          .Parameter("name", "string")
          .Parameter("description", "string"))
        .Operation("SetPermissions", static operation => operation
          .Parameter("permissionIds", "string", "0..*"))
        .Operation("SetAgentScopes", static operation => operation
          .Parameter("scopes", "string", "0..*"))
        .Operation("EnsureRemovable", static _ => { }))
      .Class("PermissionGrant", static grant => grant
        .Apply(new ValueObject())
        .Attribute("PermissionId", "string", static id => id.Apply(new Column(MaxLength: 128, NonBlank: true))))
      .Class("AgentScopeGrant", static grant => grant
        .Apply(new ValueObject())
        .Attribute("Scope", "string", static scope => scope.Apply(new Column(MaxLength: 64, NonBlank: true))))
      .Composition
      (
        "Role", "Permissions", "0..*",
        "PermissionGrant", "Role", "1",
        whole: static end => end.Apply(new Owned(Table: "role_permissions", Field: "PermissionList")),
        part: static end => end.NonNavigable()                                         // GAP G1
      )
      .Composition
      (
        "Role", "AgentScopes", "0..*",
        "AgentScopeGrant", "Role", "1",
        whole: static end => end.Apply(new Owned(Table: "role_agent_scopes", Field: "AgentScopeList", Read: NavigationRead.Custom)),
        part: static end => end.NonNavigable()
      )
      .Build();
}
```

### What the model does not say, on purpose

- `Create(name, description)` and `Create(RoleId, name, description)`. They are static factories.
  Ramani has no `isStatic` (GAP G5), and `RoleId` is not a type an operation parameter may name
  today (`ModelTypes.BuiltIn` plus the model's classifiers, CM009). They stay hand-written and
  outside the model for the pilot.
- The order `AgentScopes` reads back in (`RoleCatalog.AgentScopeRank`, task 478). That is behavior.
  `Read: NavigationRead.Custom` tells the generator to declare the navigation as a partial
  property and leave the body to the hand-written partial.
- `Invariants`. Decision 4 lean keeps them hand-written for the pilot (461 Decision 4B stands).
- Catalog membership (`RoleCatalog.IsPermissionId`). It is an operation rule, so it lives in the
  `SetPermissions` body.
- The foreign key column name `RoleId` in the grant tables. The non-navigable part end plus the
  owner's «Id» give it: owner key column = owner class name + `Id`. That is the generator's
  convention, the same name 473 used, so there is no tag for it.

## 3. What Pele would draw

```text
        «AggregateRoot»
             Role
 {table = roles, schema = identity}
 ----------------------------------
 «Id» Id : RoleId
 «Column» Name : String {nonBlank = true}
 «Column» Description : String {nonBlank = true}
 /IsProductRole : Boolean
 ----------------------------------
 UpdateDetails(name : String, description : String)
 SetPermissions(permissionIds : String [0..*])
 SetAgentScopes(scopes : String [0..*])
 EnsureRemovable()

 Role ◆──────────────► PermissionGrant      «Owned» Permissions 0..*  {table = role_permissions}
 Role ◆──────────────► AgentScopeGrant      «Owned» AgentScopes 0..*  {table = role_agent_scopes}
```

The arrowheads show the part ends as non-navigable (GAP G1). Pele's `RenderClass` support for a
stereotype line and a tagged-value compartment is unverified (rfc.md Decision 1, "Notation").
