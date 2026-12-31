#region Purpose
// Checks a strict ownership graph for colliding foreign keys, missing owners, and cycles.
#endregion

#region Design
// Task 724. A plain association is not an owner. «ApplicationRoot» belongs on an aggregate and
// cannot also have an owner. Every other class has one effective owner. A recursive
// aggregate pairs optional container and self links. Exactly one is set per instance.
// Walk the container edge for the type graph and check instance paths in PostgreSQL.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static partial class OwnershipGraph
{
  private static void ReportCollisions
  (
    List<DomainRelationship> relationships,
    Dictionary<string, DomainClass> classByName,
    List<string> ownershipErrors
  )
  {
    HashSet<string> seen = new(StringComparer.Ordinal);
    foreach (DomainRelationship domainRelationship in relationships)
    {
      if (domainRelationship.PartIsValueObject)
      {
        continue;
      }

      DomainClass dependentDomainClass = classByName[domainRelationship.Dependent];
      if (dependentDomainClass.AttributesEquatableArray.Any(domainAttribute => domainAttribute.Name == domainRelationship.ForeignKeyName))
      {
        ownershipErrors.Add("'" + dependentDomainClass.Name + "' already has an attribute named '" + domainRelationship.ForeignKeyName + "'");
      }

      if (!seen.Add(domainRelationship.Dependent + "." + domainRelationship.ForeignKeyName))
      {
        ownershipErrors.Add("'" + dependentDomainClass.Name + "' has two foreign keys named '" + domainRelationship.ForeignKeyName + "'");
      }
    }
  }

  private static void ReportGraph
  (
    List<DomainClass> domainClasses,
    List<DomainRelationship> relationships,
    Dictionary<string, DomainClass> classByName,
    List<string> ownershipErrors
  )
  {
    foreach (IGrouping<string, DomainRelationship> alternatives in relationships
      .Where(static edgeDomainRelationship => edgeDomainRelationship.IsOwnerAlternative).GroupBy(static edgeDomainRelationship => edgeDomainRelationship.Part, StringComparer.Ordinal))
    {
      if (alternatives.Count() != 2 || alternatives.Count(static edgeDomainRelationship => edgeDomainRelationship.IsRecursiveParent) != 1 ||
          alternatives.Any(edgeDomainRelationship => !edgeDomainRelationship.IsRecursiveParent && !classByName[edgeDomainRelationship.Whole].IsApplicationRoot) ||
          relationships.Any(edgeDomainRelationship => edgeDomainRelationship.Part == alternatives.Key && !edgeDomainRelationship.IsOwnerAlternative &&
            edgeDomainRelationship.DomainRelationshipKind != DomainRelationshipKind.Association))
      {
        ownershipErrors.Add("'" + alternatives.Key + "' needs exactly one optional application root and one optional recursive parent. Otherwise an owner multiplicity is 1");
      }
    }

    Dictionary<string, List<string>> incoming = new(StringComparer.Ordinal);
    foreach (DomainRelationship domainRelationship in relationships)
    {
      if (domainRelationship.DomainRelationshipKind == DomainRelationshipKind.Association || domainRelationship.IsRecursiveParent)
      {
        continue;
      }

      if (!incoming.TryGetValue(domainRelationship.Part, out List<string>? wholes))
      {
        wholes = [];
        incoming[domainRelationship.Part] = wholes;
      }

      wholes.Add(domainRelationship.Whole);
    }

    foreach (KeyValuePair<string, List<string>> incomingPair in incoming)
    {
      if (incomingPair.Value.Count > 1)
      {
        ownershipErrors.Add("'" + incomingPair.Key + "' has owners '" + string.Join("' and '", incomingPair.Value) + "'");
      }
    }

    foreach (DomainClass domainClass in domainClasses)
    {
      bool hasOwner = incoming.TryGetValue(domainClass.Name, out List<string>? wholes) && wholes.Count > 0;
      if (domainClass.IsApplicationRoot && domainClass.DomainClassKind != DomainClassKind.AggregateRoot)
      {
        ownershipErrors.Add("'" + domainClass.Name + "' carries «ApplicationRoot», which belongs on an «AggregateRoot»");
        continue;
      }

      if (domainClass.IsApplicationRoot && hasOwner)
      {
        ownershipErrors.Add("'" + domainClass.Name + "' is «ApplicationRoot» and also has an owner");
      }
      else if (!domainClass.IsApplicationRoot && !hasOwner)
      {
        ownershipErrors.Add("'" + domainClass.Name + "' has no owner and is not «ApplicationRoot»");
      }
    }

    HashSet<string> reportedCycles = new(StringComparer.Ordinal);
    foreach (DomainClass domainClass in domainClasses)
    {
      if (!incoming.TryGetValue(domainClass.Name, out List<string>? wholes) || wholes.Count != 1)
      {
        continue;
      }

      List<string> seen = [domainClass.Name];
      string current = wholes[0];
      while (true)
      {
        if (seen.Exists(name => name == current))
        {
          seen.Add(current);
          string key = string.Join("|", seen.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal));
          if (reportedCycles.Add(key))
          {
            ownershipErrors.Add("'" + domainClass.Name + "' does not reach an application root (" + string.Join(" → ", seen) + ")");
          }

          break;
        }

        seen.Add(current);
        DomainClass currentDomainClass = classByName[current];
        if (currentDomainClass.IsApplicationRoot && currentDomainClass.DomainClassKind == DomainClassKind.AggregateRoot)
        {
          break;
        }

        if (!incoming.TryGetValue(current, out List<string>? next) || next.Count != 1)
        {
          break;
        }

        current = next[0];
      }
    }
  }
}
