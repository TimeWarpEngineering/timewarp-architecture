#region Purpose
// The TimeWarp domain profile (UML profile "TimeWarpDomain"): the stereotypes a Ramani class model
// applies so the domain and EF mapping generators can emit an aggregate from it.
#endregion

#region Design
// Task 580 Decision 1 (lean 1A) and task 585. Ramani ships the UML 2.5.1 profile mechanism; this
// file is an ordinary profile that lives with its consumer. A model applies it with
// `.ApplyProfile<DomainProfile>()` and turns Ramani's record emitter off with
// `.Records(RecordEmission.Off)`, because the architecture generators own the model's code.
// Stereotypes are records nested in the profile: Ramani reads a profile's stereotypes from its
// public nested types, and a stereotype outside a Profile is CM016. Tags are primary-constructor
// parameters, so a default is an optional-parameter default that the generators read from
// metadata without running code. Every tag value is a compile-time constant.
// Home: a -model.cs file (sharedLayers, task 584), so the profile compiles into web-domain and
// web-infrastructure beside the models that apply it. It is internal because it compiles twice,
// and because a public profile would need public nested types (CA1034). Task 585's card named the
// attributes project; that home fails CA1034 for every stereotype, and a suppression is not an
// option, so the profile moved here. web-domain-tests sees it through InternalsVisibleTo.
// Ramani types are written fully qualified: a global using of TimeWarp.Ramani.Classes would bring
// Ramani's Profile into every web-domain file next to the Profiles slice's own types.
// The generators match the profile by its UML name ("TimeWarpDomain") and each stereotype by its
// simple name, not by namespace, so a generated app that renames the root namespace still matches.
//
// Row:
// A standalone persistence class without an identity base or Version. Both the class and its EF
// configuration default to the holder namespace. UsePrincipalMapping puts both alongside the
// aggregate root configuration, shares its schema, and keeps length limits in the mapping
// without adding public constants to the dependent row.
// Column(Key: true) selects the key in attribute order. The private constructor only assigns,
// leaving validation and creation to the hand-written partial. RowForeignKey shares the entire
// key with the principal without navigations. CheckConstraint carries SQL for a row or root table.
//
// Entity:
// A class with identity: one «Id» attribute, private-set attributes, owned collections. An aggregate
// root names its EF table with Table and Schema. A composed entity inherits the root schema
// and takes Table from «Owned» on the whole end. Omitted table names default to the class name.
//
// UseHolderNamespace on any entity selects the holder namespace for the whole model, including
// value objects and enums. Otherwise domain types use the .Domain suffix.
// StoreOwnedVersion adds a trailing long version and forwards it to base(id, version) for stores
// that rehydrate snapshots themselves. The default base(id) starts at version zero.
//
// Entity.ExactlyOneId:
// An entity has exactly one «Id» attribute. Build() reports a failure as CM017. The generators
// refuse the same shape at compile time (TWE021), because they cannot run this predicate.
//
// AggregateRoot:
// An «Entity» that is the root of its aggregate: IAggregateRoot and its own EF configuration.
//
// ExportKey:
// Publishes the model, class and typed Id in assembly metadata for logical references from
// other compilations that bind the same id type.
//
// Reference:
// On an existing <Role>Id property. Model, Class and Key identify the target entity's Id.
// The property remains outside the ownership graph.
//
// ReferencePolicy:
// Logical keeps a required id without an FK. CascadeWhileLinked maps one optional <Class>Id
// on a separately mapped non-root to an aggregate root in another model in this compilation.
//
// Index:
// Comma-separated stored property names in key order on an aggregate or row. Use literal SQL
// in Filter or name a static string member on the configuration partial in FilterMember.
//
// ReadOnly:
// A stored entity or row property assigned at construction. EF maps it explicitly because
// convention discovery skips properties without a setter.
//
// JsonbStringList:
// On a many-valued string attribute. Converter and Comparer name static members of the
// infrastructure configuration partial, keeping EF dependencies out of the domain.
//
// ValueObject:
// An immutable record with equality by value. As the part of a composition it is an owned row
// keyed by the owner id plus the Key columns or, by default, all required stored attributes.
// PrivateConstructor reserves construction for factories on the partial.
//
// Id:
// The identity attribute. It is named Id, single-valued, and its type is a [TypedId].
//
// Column:
// Storage facets of an attribute. Name renames the column. MaxLength, Precision and Scale are
// emitted only when above zero. NonBlank makes a value object's constructor refuse a blank string.
// EnumAsString converts an enum to its name for storage. Key selects a row or owned key member.
// CopyOnGetField names the readonly field for a stored byte[] on a row or entity. The
// constructor takes ownership of the array. Only the public getter copies it.
// OmitFromConstructor leaves an optional or value-type entity property at its CLR default
// on creation. EF still maps it and restores its stored value on materialization.
//
// DefaultValue sets a Boolean default. DefaultValueSql supplies a SQL expression instead.
//
// Owned:
// On the whole end of a composition whose part is a «ValueObject». Table names the owned table
// (null takes the part class name). Field names the private backing list (null takes the role
// name plus "List"). NavigationRead says whether the generator writes the navigation body (Field)
// or declares it partial for a hand-written body (Custom).
//
// NavigationRead:
// How an owned navigation is read: straight from the backing list, or by a hand-written body.
//
// ApplicationRoot:
// The logical application singleton owns this aggregate. There is no owner foreign key and no
// seed row. The type must be an «AggregateRoot», and it must not also be the part of an ownership
// edge. Task 724.
//
// Delete:
// On an association, not on an end. The value may only repeat the matrix: Restrict on an
// aggregation or a required plain association, NoAction on a plain association, Cascade on a
// value-object composition (the emitter still does not call OnDelete; the cascade is EF's
// ownership convention). ClientNoAction is not a tag. The emitter chooses it for an optional
// association whose matrix name is NoAction, because NoAction nulls a tracked optional foreign key.
//
// TimeWarp.Identity:
// This file is the only source. The library's CompileDomainProfile target compiles a copy under
// TimeWarp.Identity.DomainModel, and web-infrastructure sees the library's internals, so the same
// full name in both would conflict. Keep the namespace line as it is: the target replaces that
// exact text and fails the build when it is missing. The library runs the domain model generator
// only; its entities' EF mapping stays in the web app.
// A non-root «Entity» gets a structural partial. Strict composition also generates its full
// EF configuration. Setting Table or Schema on the composed «Entity» reports TWE022.
// CascadeWhileLinked generates <Entity>References.Configure for a handwritten mapping.
#endregion

namespace TimeWarp.Architecture.DomainModel;

[global::TimeWarp.Ramani.Classes.Profile("TimeWarpDomain")]
internal abstract class DomainProfile : global::TimeWarp.Ramani.Classes.Profile
{
  public enum NavigationRead
  {
    Field,

    Custom,
  }

  [global::TimeWarp.Ramani.Classes.Extends(global::TimeWarp.Ramani.Classes.Metaclass.Class)]
  public record Entity(string? Table = null, string? Schema = null, bool UseHolderNamespace = false, bool StoreOwnedVersion = false) : global::TimeWarp.Ramani.Classes.Stereotype
  {
    [global::TimeWarp.Ramani.Classes.StereotypeConstraint("ExactlyOneId")]
    public static bool ExactlyOneId(global::TimeWarp.Ramani.Classes.Uml.ModelClass modelClass)
    {
      ArgumentNullException.ThrowIfNull(modelClass);
      return modelClass.Attributes.Count(static modelAttribute => modelAttribute.Stereotypes.Any(static appliedStereotype => appliedStereotype.Is(typeof(Id)))) == 1;
    }
  }

  public sealed record AggregateRoot(string? Table = null, string? Schema = null, bool UseHolderNamespace = false) : Entity(Table, Schema, UseHolderNamespace);

  [global::TimeWarp.Ramani.Classes.Extends(global::TimeWarp.Ramani.Classes.Metaclass.Class)]
  public sealed record ApplicationRoot : global::TimeWarp.Ramani.Classes.Stereotype;

  [global::TimeWarp.Ramani.Classes.Extends(global::TimeWarp.Ramani.Classes.Metaclass.Class)]
  public sealed record Row(string Table, string Schema) : global::TimeWarp.Ramani.Classes.Stereotype;

  [global::TimeWarp.Ramani.Classes.Extends(global::TimeWarp.Ramani.Classes.Metaclass.Class)]
  public sealed record ExportKey : global::TimeWarp.Ramani.Classes.Stereotype;

  public enum ReferencePolicy
  {
    Logical,
    CascadeWhileLinked,
  }

  [global::TimeWarp.Ramani.Classes.Extends(global::TimeWarp.Ramani.Classes.Metaclass.Property)]
  public sealed record Reference(string Model, string Class, string Role, string Key, ReferencePolicy ReferencePolicy) : global::TimeWarp.Ramani.Classes.Stereotype;

  public enum DeleteBehavior
  {
    Cascade,
    Restrict,
    NoAction,
  }

  [global::TimeWarp.Ramani.Classes.Extends(global::TimeWarp.Ramani.Classes.Metaclass.Association)]
  public sealed record Delete(DeleteBehavior DeleteBehavior) : global::TimeWarp.Ramani.Classes.Stereotype;

  [global::TimeWarp.Ramani.Classes.Extends(global::TimeWarp.Ramani.Classes.Metaclass.Class)]
  public sealed record RowForeignKey(string Principal, DeleteBehavior DeleteBehavior, bool UsePrincipalMapping = false) : global::TimeWarp.Ramani.Classes.Stereotype;

  [global::TimeWarp.Ramani.Classes.Extends(global::TimeWarp.Ramani.Classes.Metaclass.Class)]
  public sealed record CheckConstraint(string Name, string Sql) : global::TimeWarp.Ramani.Classes.Stereotype;

  [global::TimeWarp.Ramani.Classes.Extends(global::TimeWarp.Ramani.Classes.Metaclass.Class)]
  public sealed record ValueObject(bool PrivateConstructor = false) : global::TimeWarp.Ramani.Classes.Stereotype;

  [global::TimeWarp.Ramani.Classes.Extends(global::TimeWarp.Ramani.Classes.Metaclass.Property)]
  public sealed record Id : global::TimeWarp.Ramani.Classes.Stereotype;

  [global::TimeWarp.Ramani.Classes.Extends(global::TimeWarp.Ramani.Classes.Metaclass.Property)]
  public sealed record ReadOnly : global::TimeWarp.Ramani.Classes.Stereotype;

  [global::TimeWarp.Ramani.Classes.Extends(global::TimeWarp.Ramani.Classes.Metaclass.Property)]
  public sealed record Column
  (
    string? Name = null,
    int MaxLength = 0,
    int Precision = 0,
    int Scale = 0,
    bool NonBlank = false,
    bool? DefaultValue = null,
    string? DefaultValueSql = null,
    bool EnumAsString = false,
    bool Key = false,
    bool OmitFromConstructor = false,
    string? CopyOnGetField = null
  ) : global::TimeWarp.Ramani.Classes.Stereotype;

  [global::TimeWarp.Ramani.Classes.Extends(global::TimeWarp.Ramani.Classes.Metaclass.Property)]
  public sealed record JsonbStringList(string Converter, string Comparer) : global::TimeWarp.Ramani.Classes.Stereotype;

  [global::TimeWarp.Ramani.Classes.Extends(global::TimeWarp.Ramani.Classes.Metaclass.Class)]
  public sealed record Index(string Properties, bool Unique = false, string? Filter = null, string? FilterMember = null) : global::TimeWarp.Ramani.Classes.Stereotype;

  [global::TimeWarp.Ramani.Classes.Extends(global::TimeWarp.Ramani.Classes.Metaclass.Property)]
  public sealed record Owned
  (
    string? Table = null,
    string? Field = null,
    NavigationRead NavigationRead = NavigationRead.Field
  ) : global::TimeWarp.Ramani.Classes.Stereotype;
}
