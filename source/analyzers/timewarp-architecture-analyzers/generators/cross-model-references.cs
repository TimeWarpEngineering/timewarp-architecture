#region Purpose
// Resolve explicit property ends after Ramani has validated each local model.
#endregion

#region Design
// A reference reuses a stored attribute. It never participates in the strict ownership graph.
// A library can export a logical key alongside its typed id. Read only that id's assembly,
// so a similarly named class elsewhere cannot satisfy the import. Only local models can
// supply an enforceable target. The optional cascade is for a separately mapped non-root.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static class CrossModelReferences
{
  private const string Prefix = "TimeWarp.Domain.Key:";

  public static string ExportName(string domainModel, string type, string key) => Prefix + domainModel + ":" + type + "." + key;

  public static EquatableArray<string> Exports(IAssemblySymbol assemblySymbol, string displayName)
  {
    List<string> keys = [];
    foreach (AttributeData attributeData in assemblySymbol.GetAttributes())
    {
      if (attributeData.AttributeClass?.ToDisplayString() == "System.Reflection.AssemblyMetadataAttribute"
          && attributeData.ConstructorArguments.Length == 2
          && attributeData.ConstructorArguments[0].Value is string name && name.StartsWith(Prefix, StringComparison.Ordinal)
          && attributeData.ConstructorArguments[1].Value as string == displayName)
      {
        keys.Add(name);
      }
    }

    return new(keys);
  }

  public static DomainModel Resolve
  (
    ClassModelModel classModelModel,
    string profile,
    DomainModel domainModel,
    List<(ClassModelModel Source, DomainModel Model)> definitions,
    EquatableArray<DomainResolvedType> resolvedTypesEquatableArray,
    List<string> errors
  )
  {
    List<DomainClass> classes = [];
    foreach (DomainClass dependentDomainClass in domainModel.ClassesEquatableArray)
    {
      ClassModelClass classModelClass = classModelModel.ClassesEquatableArray.First(candidateClassModelClass => candidateClassModelClass.Name == dependentDomainClass.Name);
      int exports = DomainClassReader.Ours(classModelClass.StereotypesEquatableArray, profile).Count(classModelStereotype => classModelStereotype.Name == "ExportKey");
      if (exports > 1 || (exports == 1 && dependentDomainClass.IdTypeName is null))
      {
        errors.Add(dependentDomainClass.Name + " needs a single «ExportKey» on an entity with a typed Id");
      }

      List<DomainReference> references = [];
      foreach (ClassModelAttribute classModelAttribute in classModelClass.AttributesEquatableArray)
      {
        List<ClassModelStereotype> tags = [.. DomainClassReader.Ours(classModelAttribute.StereotypesEquatableArray, profile).Where(classModelStereotype => classModelStereotype.Name == "Reference")];
        if (tags.Count == 0)
        {
          continue;
        }

        string label = dependentDomainClass.Name + "." + classModelAttribute.Name;
        DomainAttribute? domainAttribute = dependentDomainClass.AttributesEquatableArray.FirstOrDefault(candidateDomainAttribute => candidateDomainAttribute.Name == classModelAttribute.Name);
        if (tags.Count != 1 || domainModel.RelationshipsEquatableArray.Any(domainRelationship => domainRelationship.Dependent == dependentDomainClass.Name && domainRelationship.ForeignKeyName == classModelAttribute.Name))
        {
          errors.Add(label + " has duplicate or conflicting reference declarations. Declare one FK end");
          continue;
        }

        if (dependentDomainClass.IdTypeName is null || domainAttribute is not { IsTypedId: true, IsDerived: false })
        {
          errors.Add(label + " requires a stored typed id on an entity, separate from its key");
          continue;
        }

        ClassModelStereotype classModelStereotype = tags[0];
        string? target = DomainClassReader.StringTag(classModelStereotype, "Model");
        string? type = DomainClassReader.StringTag(classModelStereotype, "Class");
        string? role = DomainClassReader.StringTag(classModelStereotype, "Role");
        string? key = DomainClassReader.StringTag(classModelStereotype, "Key");
        string? policy = DomainClassReader.EnumTag(classModelStereotype, "ReferencePolicy");
        if (string.IsNullOrWhiteSpace(target) || target == domainModel.ModelName || string.IsNullOrWhiteSpace(type)
            || string.IsNullOrWhiteSpace(role) || role + "Id" != domainAttribute.Name || key != "Id")
        {
          errors.Add(label + " requires a different model, target class, role matching the FK property <Role>Id and target key Id");
          continue;
        }

        string destination = target + "." + type + "." + key;
        List<DomainModel> matches = [.. definitions.Select(pair => pair.Model).Where(candidateDomainModel => candidateDomainModel.ModelName == target)];
        int imports = resolvedTypesEquatableArray.Where(candidateDomainResolvedType => candidateDomainResolvedType.ModelTypeName == classModelAttribute.TypeName)
          .Sum(candidateDomainResolvedType => candidateDomainResolvedType.ExportedKeysEquatableArray.Count(name => name == ExportName(target, type, key)));
        if (matches.Count + imports != 1)
        {
          errors.Add(label + " has a missing or ambiguous target " + destination + ". Supply one model or a matching «ExportKey» in the typed id assembly");
          continue;
        }

        DomainModel? localDomainModel = matches.FirstOrDefault();
        DomainClass? principalDomainClass = localDomainModel?.ClassesEquatableArray.FirstOrDefault(candidateDomainClass => candidateDomainClass.Name == type);
        if (localDomainModel is not null && principalDomainClass?.IdTypeName != domainAttribute.TypeName)
        {
          errors.Add(label + " needs " + destination + " to exist with compatible key type " + domainAttribute.TypeName);
          continue;
        }

        bool cascade = policy == "CascadeWhileLinked";
        if (cascade)
        {
          if (domainModel.Strict || dependentDomainClass.DomainClassKind != DomainClassKind.Entity || !domainAttribute.IsOptional
              || principalDomainClass?.DomainClassKind != DomainClassKind.AggregateRoot || role != type
              || references.Exists(domainReference => domainReference.CascadeTarget is not null))
          {
            errors.Add(label + " permits CascadeWhileLinked only for one optional <Target>Id on a separately mapped non-root pointing to a local aggregate root");
            continue;
          }
        }
        else if (policy != "Logical" || domainAttribute.IsOptional)
        {
          errors.Add(label + " needs Logical on a required reference or a valid CascadeWhileLinked end");
          continue;
        }

        references.Add(new(target!, type!, role!, key, domainAttribute.Name, cascade ? localDomainModel!.DomainNamespace + "." + type : null));
      }

      classes.Add(dependentDomainClass with { ExportKey = exports == 1, ReferencesEquatableArray = new(references) });
    }

    return domainModel with { ClassesEquatableArray = new(classes) };
  }
}
