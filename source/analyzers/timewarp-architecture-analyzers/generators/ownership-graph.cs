#region Purpose
// Resolves the ownership and reference edges of a strict TimeWarp domain model.
#endregion

#region Design
// Task 724. End 1 of a composition or aggregation is the whole. The part-to-whole multiplicity is
// exactly 1 except for paired 0..1 aggregations to a container and a recursive parent.
// Entity composition uses a marked, required FK for root resolution.
// Aggregation and plain associations keep both ends non-navigable, so the
// whole does not gain a collection of another aggregate. The foreign key of a plain association
// sits on the single-valued end. When both ends are single-valued it sits on end 1 and the mapping
// is one-to-one, so the emitter writes WithOne and that foreign key is unique.
// A «Delete» tag may only repeat the matrix. Aggregation is Restrict. A required association emits
// NoAction and an optional one emits ClientNoAction, because NoAction and Restrict null a tracked
// optional foreign key. Explicit Restrict is kept only when the foreign key is required. A
// value-object composition stays OwnsMany; its cascade is the EF ownership convention, origin
// Convention, and the emitter does not call OnDelete. A strict model also emits a BEFORE UPDATE
// trigger that rejects a change to the owner column. A non-strict model does not. RowForeignKey
// is not an ownership edge.
// Every class except an «ApplicationRoot» aggregate has one owner, and following owners reaches
// that root without a repeat. why: task 724.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static partial class OwnershipGraph
{
  private const string DeleteStereotype = "Delete";

  public static void Map
  (
    IEnumerable<ClassModelAssociation> associations,
    string profileTypeName,
    List<DomainClass> domainClasses,
    Dictionary<string, DomainClassKind> kindByClass,
    List<DomainOwnedCollection> ownedCollections,
    List<DomainRelationship> relationships,
    List<string> ownershipErrors
  )
  {
    Dictionary<string, DomainClass> classByName = new(StringComparer.Ordinal);
    foreach (DomainClass domainClass in domainClasses)
    {
      classByName[domainClass.Name] = domainClass;
    }

    foreach (ClassModelAssociation classModelAssociation in associations)
    {
      MapAssociation(classModelAssociation, profileTypeName, classByName, kindByClass, ownedCollections, relationships, ownershipErrors);
    }

    ReportCollisions(relationships, classByName, ownershipErrors);
    ReportGraph(domainClasses, relationships, classByName, ownershipErrors);
    if (ownershipErrors.Count > 0)
    {
      return;
    }

    for (int index = 0; index < domainClasses.Count; index++)
    {
      DomainClass domainClass = domainClasses[index];
      if (domainClass.DomainClassKind != DomainClassKind.Entity)
      {
        continue;
      }

      DomainOwnedCollection domainOwnedCollection = ownedCollections.Single(candidateDomainOwnedCollection => candidateDomainOwnedCollection.Part == domainClass.Name);
      if (domainClass.Table is not null || domainClass.Schema is not null)
      {
        ownershipErrors.Add("composed «Entity» '" + domainClass.Name + "' cannot specify Table or Schema. Set «Owned» Table on the whole end '" + domainOwnedCollection.Owner + "." + domainOwnedCollection.Role + "' and Schema on the «AggregateRoot»");
        continue;
      }

      domainClasses[index] = domainClass with { Table = domainOwnedCollection.Table, Schema = classByName[domainOwnedCollection.Owner].Schema };
    }
  }

  private static void MapAssociation
  (
    ClassModelAssociation classModelAssociation,
    string profileTypeName,
    Dictionary<string, DomainClass> classByName,
    Dictionary<string, DomainClassKind> kindByClass,
    List<DomainOwnedCollection> ownedCollections,
    List<DomainRelationship> relationships,
    List<string> ownershipErrors
  )
  {
    string label = "association '" + classModelAssociation.Type1 + "." + classModelAssociation.Role1 + "' — '" + classModelAssociation.Type2 + "." + classModelAssociation.Role2 + "'";
    if (!TryReadDelete(classModelAssociation, profileTypeName, label, ownershipErrors, out string? deleteBehavior))
    {
      return;
    }

    if (classModelAssociation.ClassModelAssociationKind == ClassModelAssociationKind.Composite)
    {
      MapComposition(classModelAssociation, profileTypeName, classByName, kindByClass, label, deleteBehavior, ownedCollections, relationships, ownershipErrors);
      return;
    }

    if (classModelAssociation.ClassModelAssociationKind == ClassModelAssociationKind.Shared)
    {
      MapAggregation(classModelAssociation, profileTypeName, classByName, label, deleteBehavior, relationships, ownershipErrors);
      return;
    }

    MapReference(classModelAssociation, profileTypeName, classByName, label, deleteBehavior, relationships, ownershipErrors);
  }

  private static void MapComposition
  (
    ClassModelAssociation classModelAssociation,
    string profileTypeName,
    Dictionary<string, DomainClass> classByName,
    Dictionary<string, DomainClassKind> kindByClass,
    string label,
    string? deleteBehavior,
    List<DomainOwnedCollection> ownedCollections,
    List<DomainRelationship> relationships,
    List<string> ownershipErrors
  )
  {
    if (classModelAssociation.Type1 == classModelAssociation.Type2)
    {
      ownershipErrors.Add(label + " is same-type ownership, which is not generated in this cut");
      return;
    }

    if (!kindByClass.TryGetValue(classModelAssociation.Type2, out DomainClassKind partDomainClassKind))
    {
      ownershipErrors.Add(label + " part '" + classModelAssociation.Type2 + "' is not a class in this model");
      return;
    }

    bool entityPart = partDomainClassKind == DomainClassKind.Entity;
    if (entityPart && classByName[classModelAssociation.Type2].IdTypeName is null)
    {
      ownershipErrors.Add(label + " needs a typed «Id» on the composed «Entity»");
      return;
    }

    if (partDomainClassKind == DomainClassKind.AggregateRoot)
    {
      ownershipErrors.Add(label + " composes an «AggregateRoot»; compose an «Entity» or «ValueObject»");
      return;
    }

    if (partDomainClassKind == DomainClassKind.Row)
    {
      ownershipErrors.Add(label + " composes a «Row»; compose an «Entity» or «ValueObject»");
      return;
    }

    if (deleteBehavior is not (null or "Cascade"))
    {
      ownershipErrors.Add(label + " requires Cascade, so «Delete» " + deleteBehavior + " is not allowed");
      return;
    }

    if (!DomainModelReader.IsExactlyOne(classModelAssociation.SecondClassModelMultiplicity.Text))
    {
      ownershipErrors.Add(label + " has part-to-whole multiplicity '" + classModelAssociation.SecondClassModelMultiplicity.Text + "'; an owner multiplicity is 1");
    }

    int errorsBefore = ownershipErrors.Count;
    DomainOwnedCollection? domainOwnedCollection = DomainModelReader.MapComposition(classModelAssociation, profileTypeName, kindByClass, ownershipErrors);
    if (domainOwnedCollection is null || ownershipErrors.Count != errorsBefore)
    {
      return;
    }

    if (!classByName.TryGetValue(classModelAssociation.Type1, out DomainClass? wholeDomainClass) || wholeDomainClass.IdTypeName is not string idTypeName)
    {
      ownershipErrors.Add(label + " whole '" + classModelAssociation.Type1 + "' has no «Id»");
      return;
    }

    ownedCollections.Add(domainOwnedCollection);
    relationships.Add(new DomainRelationship
    (
      DomainRelationshipKind.Composition,
      classModelAssociation.Type1,
      classModelAssociation.Role1,
      classModelAssociation.Type2,
      classModelAssociation.Role2,
      classModelAssociation.Type2,
      classModelAssociation.Type1,
      wholeDomainClass.Name + "Id",
      idTypeName,
      ForeignKeyRequired: true,
      MatrixBehavior: "Cascade",
      EfDeleteBehavior: entityPart ? "Cascade" : "",
      entityPart ? (deleteBehavior is null ? DomainPolicyOrigin.Default : DomainPolicyOrigin.Explicit) : DomainPolicyOrigin.Convention,
      PartIsValueObject: !entityPart,
      OneToOne: false
    ));
  }

  private static void MapAggregation
  (
    ClassModelAssociation classModelAssociation,
    string profileTypeName,
    Dictionary<string, DomainClass> classByName,
    string label,
    string? deleteBehavior,
    List<DomainRelationship> relationships,
    List<string> ownershipErrors
  )
  {
    bool recursive = classModelAssociation.Type1 == classModelAssociation.Type2;
    bool alternative = classModelAssociation.SecondClassModelMultiplicity.Text == "0..1";
    if (recursive && !alternative)
    {
      ownershipErrors.Add(label + " same-type ownership requires a 0..1 parent and a 0..1 container");
      return;
    }

    if (!classByName.TryGetValue(classModelAssociation.Type1, out DomainClass? wholeDomainClass) || wholeDomainClass.DomainClassKind != DomainClassKind.AggregateRoot)
    {
      ownershipErrors.Add(label + " aggregation whole must be an «AggregateRoot»");
      return;
    }

    if (!classByName.TryGetValue(classModelAssociation.Type2, out DomainClass? partDomainClass) || partDomainClass.DomainClassKind != DomainClassKind.AggregateRoot)
    {
      ownershipErrors.Add(label + " aggregation part must be an «AggregateRoot»");
      return;
    }

    if (HasEndStereotype(classModelAssociation, profileTypeName))
    {
      ownershipErrors.Add(label + " carries a domain stereotype; «Owned» belongs on a value-object composition");
      return;
    }

    if (classModelAssociation.IsNavigable1 || classModelAssociation.IsNavigable2)
    {
      ownershipErrors.Add(label + " needs both ends non-navigable so the whole does not take a collection of another aggregate");
      return;
    }

    if (!alternative && !DomainModelReader.IsExactlyOne(classModelAssociation.SecondClassModelMultiplicity.Text))
    {
      ownershipErrors.Add(label + " has part-to-whole multiplicity '" + classModelAssociation.SecondClassModelMultiplicity.Text + "'; an owner multiplicity is 1");
      return;
    }

    if (wholeDomainClass.IdTypeName is not string idTypeName)
    {
      ownershipErrors.Add(label + " whole '" + wholeDomainClass.Name + "' has no «Id»");
      return;
    }

    if (deleteBehavior is not (null or "Restrict"))
    {
      ownershipErrors.Add(deleteBehavior == "NoAction"
        ? label + " «Delete» NoAction is not allowed on an aggregation"
        : label + " cannot cascade");
      return;
    }

    relationships.Add(new DomainRelationship
    (
      DomainRelationshipKind.Aggregation,
      wholeDomainClass.Name,
      classModelAssociation.Role1,
      partDomainClass.Name,
      classModelAssociation.Role2,
      partDomainClass.Name,
      wholeDomainClass.Name,
      recursive ? "ParentId" : wholeDomainClass.Name + "Id",
      idTypeName,
      ForeignKeyRequired: !alternative,
      MatrixBehavior: "Restrict",
      EfDeleteBehavior: "Restrict",
      deleteBehavior is null ? DomainPolicyOrigin.Default : DomainPolicyOrigin.Explicit,
      PartIsValueObject: false,
      OneToOne: false
    ));
  }

  private static void MapReference
  (
    ClassModelAssociation classModelAssociation,
    string profileTypeName,
    Dictionary<string, DomainClass> classByName,
    string label,
    string? deleteBehavior,
    List<DomainRelationship> relationships,
    List<string> ownershipErrors
  )
  {
    if (HasEndStereotype(classModelAssociation, profileTypeName))
    {
      ownershipErrors.Add(label + " carries a domain stereotype this association does not use");
      return;
    }

    if (!classByName.TryGetValue(classModelAssociation.Type1, out DomainClass? end1DomainClass) || !classByName.TryGetValue(classModelAssociation.Type2, out DomainClass? end2DomainClass))
    {
      ownershipErrors.Add(label + " names a class this model does not declare");
      return;
    }

    if (end1DomainClass.DomainClassKind == DomainClassKind.ValueObject || end2DomainClass.DomainClassKind == DomainClassKind.ValueObject)
    {
      ownershipErrors.Add(label + " has a «ValueObject» end; an association end is an «AggregateRoot» or «Entity»");
      return;
    }

    if (end1DomainClass.DomainClassKind == DomainClassKind.Row || end2DomainClass.DomainClassKind == DomainClassKind.Row)
    {
      ownershipErrors.Add(label + " has a «Row» end; an association end is an «AggregateRoot» or «Entity»");
      return;
    }

    if (classModelAssociation.IsNavigable1 || classModelAssociation.IsNavigable2)
    {
      ownershipErrors.Add(label + " needs both ends non-navigable");
      return;
    }

    bool end1Single = !DomainModelReader.IsMany(classModelAssociation.FirstClassModelMultiplicity.Text);
    bool end2Single = !DomainModelReader.IsMany(classModelAssociation.SecondClassModelMultiplicity.Text);
    DomainClass dependentDomainClass;
    DomainClass principalDomainClass;
    string dependentMultiplicity;
    if (end1Single && !end2Single)
    {
      dependentDomainClass = end1DomainClass;
      principalDomainClass = end2DomainClass;
      dependentMultiplicity = classModelAssociation.FirstClassModelMultiplicity.Text;
    }
    else if (end2Single && !end1Single)
    {
      dependentDomainClass = end2DomainClass;
      principalDomainClass = end1DomainClass;
      dependentMultiplicity = classModelAssociation.SecondClassModelMultiplicity.Text;
    }
    else if (end1Single && end2Single)
    {
      dependentDomainClass = end1DomainClass;
      principalDomainClass = end2DomainClass;
      dependentMultiplicity = classModelAssociation.FirstClassModelMultiplicity.Text;
    }
    else
    {
      ownershipErrors.Add(label + " has both ends many-valued, so the foreign key has no single-valued end");
      return;
    }

    if (principalDomainClass.IdTypeName is not string idTypeName)
    {
      ownershipErrors.Add(label + " principal '" + principalDomainClass.Name + "' has no «Id»");
      return;
    }

    bool required = DomainModelReader.IsRequired(dependentMultiplicity);
    string matrixBehavior;
    string efDeleteBehavior;
    DomainPolicyOrigin domainPolicyOrigin;
    if (deleteBehavior is null or "NoAction")
    {
      matrixBehavior = "NoAction";
      efDeleteBehavior = required ? "NoAction" : "ClientNoAction";
      domainPolicyOrigin = deleteBehavior is null ? DomainPolicyOrigin.Default : DomainPolicyOrigin.Explicit;
    }
    else if (deleteBehavior == "Restrict")
    {
      if (!required)
      {
        ownershipErrors.Add(label + " is an optional association; Restrict nulls a tracked foreign key and is not allowed");
        return;
      }

      matrixBehavior = "Restrict";
      efDeleteBehavior = "Restrict";
      domainPolicyOrigin = DomainPolicyOrigin.Explicit;
    }
    else
    {
      ownershipErrors.Add(label + " cannot cascade");
      return;
    }

    relationships.Add(new DomainRelationship
    (
      DomainRelationshipKind.Association,
      principalDomainClass.Name,
      principalDomainClass == end1DomainClass ? classModelAssociation.Role1 : classModelAssociation.Role2,
      dependentDomainClass.Name,
      dependentDomainClass == end1DomainClass ? classModelAssociation.Role1 : classModelAssociation.Role2,
      dependentDomainClass.Name,
      principalDomainClass.Name,
      principalDomainClass.Name + "Id",
      idTypeName,
      required,
      matrixBehavior,
      efDeleteBehavior,
      domainPolicyOrigin,
      PartIsValueObject: false,
      OneToOne: end1Single && end2Single
    ));
  }

  private static bool HasEndStereotype(ClassModelAssociation classModelAssociation, string profileTypeName) =>
    DomainClassReader.Ours(classModelAssociation.Stereotypes1EquatableArray, profileTypeName).Any()
    || DomainClassReader.Ours(classModelAssociation.Stereotypes2EquatableArray, profileTypeName).Any();

  private static bool TryReadDelete
  (
    ClassModelAssociation classModelAssociation,
    string profileTypeName,
    string label,
    List<string> ownershipErrors,
    out string? deleteBehavior
  )
  {
    deleteBehavior = null;
    List<ClassModelStereotype> endDeletes =
    [
      .. DomainClassReader.Ours(classModelAssociation.Stereotypes1EquatableArray, profileTypeName).Where(static classModelStereotype => classModelStereotype.Name == DeleteStereotype),
      .. DomainClassReader.Ours(classModelAssociation.Stereotypes2EquatableArray, profileTypeName).Where(static classModelStereotype => classModelStereotype.Name == DeleteStereotype),
    ];
    if (endDeletes.Count > 0)
    {
      ownershipErrors.Add(label + " puts «Delete» on an end; «Delete» goes on the association");
      return false;
    }

    List<ClassModelStereotype> deletes =
    [
      .. DomainClassReader.Ours(classModelAssociation.StereotypesEquatableArray, profileTypeName)
        .Where(static classModelStereotype => classModelStereotype.Name == DeleteStereotype),
    ];
    if (deletes.Count > 1)
    {
      ownershipErrors.Add(label + " has more than one «Delete»");
      return false;
    }

    if (deletes.Count == 0)
    {
      return true;
    }

    deleteBehavior = DomainClassReader.EnumTag(deletes[0], "DeleteBehavior");
    if (deleteBehavior is not ("Cascade" or "Restrict" or "NoAction"))
    {
      ownershipErrors.Add(label + " «Delete» needs Cascade, Restrict or NoAction");
      return false;
    }

    return true;
  }
}
