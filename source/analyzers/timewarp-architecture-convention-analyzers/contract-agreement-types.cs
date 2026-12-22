#region Purpose
// Type and member rules the contract-agreement analyzer (TWA0039–TWA0043) uses to decide whether
// a contract member and an aggregate-root member agree: name lookup, compatible types, collection
// element types, value-wrapper unwrapping, mirrored enums, and the disagreement messages.
#endregion

#region Design
// Names match exactly (ordinal). The one name rule is the key: a contract member named
// "<RootName>Id" (RoleId on a role response) maps to the root's "Id" when the root declares no
// member of that exact name, because every Entity<TId> exposes its key as Id while contracts name
// the key after the resource. Nothing else is renamed: drift is reported, never mapped.
// Compatible types, in order:
//   1. The same type (SymbolEqualityComparer.Default), and the same nullable annotation when both
//      sides carry one (string vs string? is drift; oblivious metadata is not judged).
//   2. The root type is a value wrapper and the contract type is compatible with what it wraps. A
//      wrapper is a non-System type with a public instance property named Value (typed ids: RoleId
//      wraps Guid) or with exactly one public instance property (a single-value child record:
//      PermissionGrant wraps its PermissionId string). System types never unwrap, so Nullable<T>
//      (Value + HasValue) does not make Guid? agree with Guid. Unwrapping stops after two levels.
//   3. Both sides are collections (IEnumerable<T>, not string) with compatible element types:
//      List<string> agrees with IReadOnlyList<PermissionGrant> and with IEnumerable<string>.
// 4. Both sides are enums with the same member names. Contracts must not reference
//      domain, so a wire enum mirrors the domain enum (FeedbackStatus in Features.Feedback and in
//      Features.Feedback.Domain); the names are what travel. Values are not compared.
//   5. Both sides are Nullable<T> of compatible T (FeedbackStatus? and the domain's FeedbackStatus?).
// Write side (TWA0039 details, TWA0040 Set elements): Guid? against Guid is still drift, because a
// contract that may send null would write null into a member the root says is never null. Only the
// two-sided form unwraps.
// Read side (TWA0041 projections, ReadCompatible): the contract may widen a root T to T? (Guid? for
// Guid, string? for string). A handler may redact a projected value for one audience:
// FeedbackActivityEntry.AuthorPrincipalId is null on the filer's copy. The member still projects
// from the root, so it is checked, not [Computed]. Narrowing (T against a root T?) is still drift.
// A class-typed member that none of these accepts may still project member by member; that walk
// belongs to ContractAgreementProjection. Messages use the short type name unless both sides
// print the same, which is the mirrored-type case; then they use the full name.
// Contract members come from metadata or source alike; the analyzer only reads symbols, never
// syntax or validator bodies. Metadata is enough.
// ContractProperties walks the type and base types in the same assembly. Foundation bases
// (BaseResponse, ListResponse) live in another assembly and are skipped.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static class ContractAgreementTypes
{
  private const string KeyMemberName = "Id";
  private const string WrapperValueName = "Value";
  private const int MaxUnwrapDepth = 2;

  public static string Display(ITypeSymbol typeSymbol) =>
    typeSymbol.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);

  public static Dictionary<string, IPropertySymbol> PublicProperties(INamedTypeSymbol namedTypeSymbol)
  {
    Dictionary<string, IPropertySymbol> properties = new(StringComparer.Ordinal);
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      foreach (IPropertySymbol propertySymbol in DeclaredPublicProperties(currentNamedTypeSymbol))
      {
        properties.TryAdd(propertySymbol.Name, propertySymbol);
      }
    }

    return properties;
  }

  public static List<IPropertySymbol> ContractProperties(INamedTypeSymbol namedTypeSymbol)
  {
    List<IPropertySymbol> properties = [];
    HashSet<string> seen = new(StringComparer.Ordinal);
    for (INamedTypeSymbol? currentNamedTypeSymbol = namedTypeSymbol; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (!SymbolEqualityComparer.Default.Equals(currentNamedTypeSymbol.ContainingAssembly, namedTypeSymbol.ContainingAssembly)) break;

      foreach (IPropertySymbol propertySymbol in DeclaredPublicProperties(currentNamedTypeSymbol))
      {
        if (seen.Add(propertySymbol.Name))
        {
          properties.Add(propertySymbol);
        }
      }
    }

    return properties;
  }

  public static List<IPropertySymbol> InterfaceProperties(INamedTypeSymbol contractInterfaceNamedTypeSymbol)
  {
    List<IPropertySymbol> properties = [];
    HashSet<string> seen = new(StringComparer.Ordinal);
    foreach (INamedTypeSymbol currentNamedTypeSymbol in new[] { contractInterfaceNamedTypeSymbol }.Concat(contractInterfaceNamedTypeSymbol.AllInterfaces))
    {
      foreach (IPropertySymbol propertySymbol in currentNamedTypeSymbol.GetMembers().OfType<IPropertySymbol>())
      {
        if (!propertySymbol.IsStatic && !propertySymbol.IsIndexer && seen.Add(propertySymbol.Name))
        {
          properties.Add(propertySymbol);
        }
      }
    }

    return properties;
  }

  public static IPropertySymbol? FindRootMember(
    INamedTypeSymbol rootNamedTypeSymbol,
    Dictionary<string, IPropertySymbol> rootProperties,
    string contractMemberName)
  {
    if (rootProperties.TryGetValue(contractMemberName, out IPropertySymbol? exactPropertySymbol)) return exactPropertySymbol;

    bool namesTheKey = string.Equals(contractMemberName, rootNamedTypeSymbol.Name + KeyMemberName, StringComparison.Ordinal);
    return namesTheKey && rootProperties.TryGetValue(KeyMemberName, out IPropertySymbol? keyPropertySymbol) ? keyPropertySymbol : null;
  }

  public static bool Compatible(ITypeSymbol contractTypeSymbol, ITypeSymbol rootTypeSymbol) => Compatible(contractTypeSymbol, rootTypeSymbol, depth: 0);

  public static bool ReadCompatible(ITypeSymbol contractTypeSymbol, ITypeSymbol rootTypeSymbol)
  {
    if (Compatible(contractTypeSymbol, rootTypeSymbol)) return true;

    if (NullableArgument(contractTypeSymbol) is { } contractValueTypeSymbol && NullableArgument(rootTypeSymbol) is null)
    {
      return Compatible(contractValueTypeSymbol, rootTypeSymbol);
    }

    return !contractTypeSymbol.IsValueType
      && contractTypeSymbol.NullableAnnotation == NullableAnnotation.Annotated
      && rootTypeSymbol.NullableAnnotation != NullableAnnotation.Annotated
      && Compatible(contractTypeSymbol.WithNullableAnnotation(NullableAnnotation.NotAnnotated), rootTypeSymbol);
  }

  public static string? Disagreement(INamedTypeSymbol rootNamedTypeSymbol, Dictionary<string, IPropertySymbol> rootProperties, IPropertySymbol memberPropertySymbol)
  {
    IPropertySymbol? rootMemberPropertySymbol = FindRootMember(rootNamedTypeSymbol, rootProperties, memberPropertySymbol.Name);
    if (rootMemberPropertySymbol is null) return MissingMember(rootNamedTypeSymbol, memberPropertySymbol.Name);

    return Compatible(memberPropertySymbol.Type, rootMemberPropertySymbol.Type) ? null : TypeMismatch(rootNamedTypeSymbol, rootMemberPropertySymbol, memberPropertySymbol);
  }

  public static string MissingMember(INamedTypeSymbol rootNamedTypeSymbol, string memberName) =>
    $"'{rootNamedTypeSymbol.Name}' has no public member '{memberName}'; names match exactly, so rename the side that drifted";

  public static string TypeMismatch(INamedTypeSymbol rootNamedTypeSymbol, IPropertySymbol rootMemberPropertySymbol, IPropertySymbol memberPropertySymbol)
  {
    string rootType = Display(rootMemberPropertySymbol.Type);
    string contractType = Display(memberPropertySymbol.Type);
    if (rootType == contractType)
    {
      rootType = rootMemberPropertySymbol.Type.ToDisplayString();
      contractType = memberPropertySymbol.Type.ToDisplayString();
    }

    string message = $"'{rootNamedTypeSymbol.Name}.{rootMemberPropertySymbol.Name}' is {rootType} but the contract member is {contractType}";
    return EnumOf(memberPropertySymbol.Type) is { } contractEnumTypeSymbol && EnumOf(rootMemberPropertySymbol.Type) is { } rootEnumTypeSymbol
      ? message + EnumDifference(contractEnumTypeSymbol, rootEnumTypeSymbol)
      : message;
  }

  public static bool IsProjectableClass(ITypeSymbol typeSymbol) =>
    typeSymbol is INamedTypeSymbol { TypeKind: TypeKind.Class, SpecialType: SpecialType.None } namedTypeSymbol
    && !IsSystemType(namedTypeSymbol)
    && !TryGetElement(namedTypeSymbol, out _);

  public static bool TryGetElement(ITypeSymbol typeSymbol, out ITypeSymbol elementTypeSymbol)
  {
    elementTypeSymbol = null!;
    if (typeSymbol.SpecialType == SpecialType.System_String) return false;

    if (typeSymbol is IArrayTypeSymbol arrayTypeSymbol)
    {
      elementTypeSymbol = arrayTypeSymbol.ElementType;
      return true;
    }

    if (typeSymbol is not INamedTypeSymbol namedTypeSymbol) return false;

    INamedTypeSymbol? enumerableNamedTypeSymbol =
      namedTypeSymbol.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T
        ? namedTypeSymbol
        : namedTypeSymbol.AllInterfaces.FirstOrDefault(static candidateNamedTypeSymbol =>
          candidateNamedTypeSymbol.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T);
    if (enumerableNamedTypeSymbol is null) return false;

    elementTypeSymbol = enumerableNamedTypeSymbol.TypeArguments[0];
    return true;
  }

  private static bool Compatible(ITypeSymbol contractTypeSymbol, ITypeSymbol rootTypeSymbol, int depth)
  {
    if (SameType(contractTypeSymbol, rootTypeSymbol)) return true;

    if (contractTypeSymbol.TypeKind == TypeKind.Enum && rootTypeSymbol.TypeKind == TypeKind.Enum)
    {
      return EnumNames(contractTypeSymbol).SetEquals(EnumNames(rootTypeSymbol));
    }

    if (NullableArgument(contractTypeSymbol) is { } contractValueTypeSymbol && NullableArgument(rootTypeSymbol) is { } rootValueTypeSymbol)
    {
      return Compatible(contractValueTypeSymbol, rootValueTypeSymbol, depth);
    }

    if (depth < MaxUnwrapDepth && TryUnwrap(rootTypeSymbol, out ITypeSymbol wrappedTypeSymbol) && Compatible(contractTypeSymbol, wrappedTypeSymbol, depth + 1))
    {
      return true;
    }

    return depth < MaxUnwrapDepth
      && TryGetElement(contractTypeSymbol, out ITypeSymbol contractElementTypeSymbol)
      && TryGetElement(rootTypeSymbol, out ITypeSymbol rootElementTypeSymbol)
      && Compatible(contractElementTypeSymbol, rootElementTypeSymbol, depth + 1);
  }

  private static bool SameType(ITypeSymbol contractTypeSymbol, ITypeSymbol rootTypeSymbol)
  {
    if (!SymbolEqualityComparer.Default.Equals(contractTypeSymbol, rootTypeSymbol)) return false;
    if (contractTypeSymbol.IsValueType) return true;
    if (contractTypeSymbol.NullableAnnotation == NullableAnnotation.None || rootTypeSymbol.NullableAnnotation == NullableAnnotation.None) return true;
    return contractTypeSymbol.NullableAnnotation == rootTypeSymbol.NullableAnnotation;
  }

  private static bool TryUnwrap(ITypeSymbol typeSymbol, out ITypeSymbol wrappedTypeSymbol)
  {
    wrappedTypeSymbol = null!;
    if (typeSymbol is not INamedTypeSymbol namedTypeSymbol || namedTypeSymbol.SpecialType != SpecialType.None) return false;
    if (IsSystemType(namedTypeSymbol)) return false;

    List<IPropertySymbol> properties = [.. DeclaredPublicProperties(namedTypeSymbol)];
    IPropertySymbol? valuePropertySymbol =
      properties.Find(static propertySymbol => propertySymbol.Name == WrapperValueName)
      ?? (properties.Count == 1 ? properties[0] : null);
    if (valuePropertySymbol is null) return false;

    wrappedTypeSymbol = valuePropertySymbol.Type;
    return true;
  }

  private static ITypeSymbol? NullableArgument(ITypeSymbol typeSymbol) =>
    typeSymbol is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullableNamedTypeSymbol
      ? nullableNamedTypeSymbol.TypeArguments[0]
      : null;

  private static ITypeSymbol? EnumOf(ITypeSymbol typeSymbol)
  {
    ITypeSymbol candidateTypeSymbol = NullableArgument(typeSymbol) ?? typeSymbol;
    return candidateTypeSymbol.TypeKind == TypeKind.Enum ? candidateTypeSymbol : null;
  }

  private static HashSet<string> EnumNames(ITypeSymbol enumTypeSymbol) =>
    new(
      enumTypeSymbol.GetMembers().OfType<IFieldSymbol>().Where(static fieldSymbol => fieldSymbol.HasConstantValue).Select(static fieldSymbol => fieldSymbol.Name),
      StringComparer.Ordinal);

  private static string EnumDifference(ITypeSymbol contractEnumTypeSymbol, ITypeSymbol rootEnumTypeSymbol)
  {
    HashSet<string> contractNames = EnumNames(contractEnumTypeSymbol);
    HashSet<string> rootNames = EnumNames(rootEnumTypeSymbol);
    string onlyContract = string.Join(", ", contractNames.Where(name => !rootNames.Contains(name)).OrderBy(static name => name, StringComparer.Ordinal));
    string onlyRoot = string.Join(", ", rootNames.Where(name => !contractNames.Contains(name)).OrderBy(static name => name, StringComparer.Ordinal));
    return $"; the enum member names differ (contract only: {(onlyContract.Length == 0 ? "none" : onlyContract)}; root only: {(onlyRoot.Length == 0 ? "none" : onlyRoot)})";
  }

  private static bool IsSystemType(INamedTypeSymbol namedTypeSymbol)
  {
    string? namespaceName = namedTypeSymbol.ContainingNamespace?.ToDisplayString();
    return namespaceName is not null
      && (namespaceName == "System" || namespaceName.StartsWith("System.", StringComparison.Ordinal));
  }

  private static IEnumerable<IPropertySymbol> DeclaredPublicProperties(INamedTypeSymbol namedTypeSymbol) =>
    namedTypeSymbol.GetMembers()
      .OfType<IPropertySymbol>()
      .Where(static propertySymbol =>
        !propertySymbol.IsStatic
        && !propertySymbol.IsIndexer
        && propertySymbol.DeclaredAccessibility == Accessibility.Public
        && propertySymbol.GetMethod is not null);
}
