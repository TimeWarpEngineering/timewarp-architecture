#region Purpose
// Walks a query response for the contract-agreement analyzer (TWA0041) and returns each member that
// does not project from the aggregate root, including members of child classes (activity entries)
// and of a projection the response wraps in one member (an admin view, an item list).
#endregion

#region Design
// (FeedbackItem, the second shape after Roles and Profile) added two walks to the 474
// member check; names still match exactly and every leaf still uses ContractAgreementTypes.
//   Child projection: a response member and the root member of the same name whose types are both
//     classes (or both collections of classes) that are not otherwise compatible are walked member
//     by member: FeedbackActivityEntry projects from FeedbackActivity. The child's problems name the
//     child types, so the message points at the entry, not at the list. Each (contract, root) type
//     pair is walked once, which also stops a cycle.
//   Wrapper member: a response that is not a ListResponse<T> wraps its projection when its only
//     non-[Computed] member has no root member of its name and its type is a class declared in the
//     response's own assembly (or a collection of one): GetFeedbackForAdmin.Response.Item
//     (FeedbackAdminView) and ListMyFeedback.Response.Items (EmailCopyAvailable is [Computed]). The
//     wrapped type is walked against the root, one level only, like a ListResponse<T> is checked
//     through T. At most one wrapper per response: a response that projects any other member
//     projects directly, so an unmatched class member there (GetFeedback.Response.Attachments
//     without [Computed]) is reported itself as missing, not member by member. This is not a name
//     mapping: a member that drifted still fails, because the wrapped class's members are then
//     checked against the root.
// Leaf types use ContractAgreementTypes.ReadCompatible: a response may widen a root T to T? (a
// value the handler redacts for one audience), which the write-side checks do not allow.
// [Computed] on the response, a list item or wrapped class, a child class, or a member skips it.
#endregion

namespace TimeWarp.Architecture.Analyzers;

internal static class ContractAgreementProjection
{
  private const string ComputedAttributeName = "ComputedAttribute";
  private const string ListResponseName = "ListResponse";

  public sealed record Problem(INamedTypeSymbol ProjectedNamedTypeSymbol, IPropertySymbol MemberPropertySymbol, INamedTypeSymbol SourceNamedTypeSymbol, string Reason);

  public static List<Problem> Problems(INamedTypeSymbol rootNamedTypeSymbol, INamedTypeSymbol responseNamedTypeSymbol)
  {
    List<Problem> problems = [];
    if (IsComputed(responseNamedTypeSymbol)) return problems;

    HashSet<string> walked = new(StringComparer.Ordinal);
    INamedTypeSymbol? listItemNamedTypeSymbol = ListItemType(responseNamedTypeSymbol);
    if (listItemNamedTypeSymbol is not null)
    {
      if (!IsComputed(listItemNamedTypeSymbol)) Walk(listItemNamedTypeSymbol, rootNamedTypeSymbol, walked, problems);
      return problems;
    }

    if (TryGetWrapper(responseNamedTypeSymbol, rootNamedTypeSymbol, out INamedTypeSymbol wrappedNamedTypeSymbol))
    {
      if (!IsComputed(wrappedNamedTypeSymbol)) Walk(wrappedNamedTypeSymbol, rootNamedTypeSymbol, walked, problems);
      return problems;
    }

    Walk(responseNamedTypeSymbol, rootNamedTypeSymbol, walked, problems);
    return problems;
  }

  private static bool TryGetWrapper(INamedTypeSymbol responseNamedTypeSymbol, INamedTypeSymbol rootNamedTypeSymbol, out INamedTypeSymbol wrappedNamedTypeSymbol)
  {
    wrappedNamedTypeSymbol = null!;
    List<IPropertySymbol> members = [.. ContractAgreementTypes.ContractProperties(responseNamedTypeSymbol).Where(static propertySymbol => !IsComputed(propertySymbol))];
    if (members.Count != 1) return false;

    IPropertySymbol memberPropertySymbol = members[0];
    Dictionary<string, IPropertySymbol> rootProperties = ContractAgreementTypes.PublicProperties(rootNamedTypeSymbol);
    return ContractAgreementTypes.FindRootMember(rootNamedTypeSymbol, rootProperties, memberPropertySymbol.Name) is null
      && TryGetWrapped(memberPropertySymbol.Type, responseNamedTypeSymbol.ContainingAssembly, out wrappedNamedTypeSymbol);
  }

  private static void Walk(
    INamedTypeSymbol projectedNamedTypeSymbol,
    INamedTypeSymbol sourceNamedTypeSymbol,
    HashSet<string> walked,
    List<Problem> problems)
  {
    if (!walked.Add(projectedNamedTypeSymbol.ToDisplayString() + "<-" + sourceNamedTypeSymbol.ToDisplayString())) return;

    Dictionary<string, IPropertySymbol> sourceProperties = ContractAgreementTypes.PublicProperties(sourceNamedTypeSymbol);
    foreach (IPropertySymbol memberPropertySymbol in ContractAgreementTypes.ContractProperties(projectedNamedTypeSymbol))
    {
      if (IsComputed(memberPropertySymbol)) continue;

      IPropertySymbol? sourceMemberPropertySymbol = ContractAgreementTypes.FindRootMember(sourceNamedTypeSymbol, sourceProperties, memberPropertySymbol.Name);
      if (sourceMemberPropertySymbol is null)
      {
        problems.Add(new Problem(projectedNamedTypeSymbol, memberPropertySymbol, sourceNamedTypeSymbol, ContractAgreementTypes.MissingMember(sourceNamedTypeSymbol, memberPropertySymbol.Name)));
        continue;
      }

      if (ContractAgreementTypes.ReadCompatible(memberPropertySymbol.Type, sourceMemberPropertySymbol.Type)) continue;

      if (TryGetChildren(memberPropertySymbol.Type, sourceMemberPropertySymbol.Type, out INamedTypeSymbol contractChildNamedTypeSymbol, out INamedTypeSymbol sourceChildNamedTypeSymbol))
      {
        if (!IsComputed(contractChildNamedTypeSymbol)) Walk(contractChildNamedTypeSymbol, sourceChildNamedTypeSymbol, walked, problems);
        continue;
      }

      problems.Add(new Problem(projectedNamedTypeSymbol, memberPropertySymbol, sourceNamedTypeSymbol, ContractAgreementTypes.TypeMismatch(sourceNamedTypeSymbol, sourceMemberPropertySymbol, memberPropertySymbol)));
    }
  }

  private static bool TryGetChildren(ITypeSymbol contractTypeSymbol, ITypeSymbol sourceTypeSymbol, out INamedTypeSymbol contractChildNamedTypeSymbol, out INamedTypeSymbol sourceChildNamedTypeSymbol)
  {
    if (ContractAgreementTypes.TryGetElement(contractTypeSymbol, out ITypeSymbol contractElementTypeSymbol)
      && ContractAgreementTypes.TryGetElement(sourceTypeSymbol, out ITypeSymbol sourceElementTypeSymbol))
    {
      contractTypeSymbol = contractElementTypeSymbol;
      sourceTypeSymbol = sourceElementTypeSymbol;
    }

    contractChildNamedTypeSymbol = (contractTypeSymbol as INamedTypeSymbol)!;
    sourceChildNamedTypeSymbol = (sourceTypeSymbol as INamedTypeSymbol)!;
    return ContractAgreementTypes.IsProjectableClass(contractTypeSymbol) && ContractAgreementTypes.IsProjectableClass(sourceTypeSymbol);
  }

  private static bool TryGetWrapped(ITypeSymbol typeSymbol, IAssemblySymbol contractAssemblySymbol, out INamedTypeSymbol wrappedNamedTypeSymbol)
  {
    if (ContractAgreementTypes.TryGetElement(typeSymbol, out ITypeSymbol elementTypeSymbol)) typeSymbol = elementTypeSymbol;

    wrappedNamedTypeSymbol = (typeSymbol as INamedTypeSymbol)!;
    return ContractAgreementTypes.IsProjectableClass(typeSymbol)
      && SymbolEqualityComparer.Default.Equals(typeSymbol.ContainingAssembly, contractAssemblySymbol);
  }

  private static INamedTypeSymbol? ListItemType(INamedTypeSymbol responseNamedTypeSymbol)
  {
    for (INamedTypeSymbol? currentNamedTypeSymbol = responseNamedTypeSymbol.BaseType; currentNamedTypeSymbol is not null; currentNamedTypeSymbol = currentNamedTypeSymbol.BaseType)
    {
      if (currentNamedTypeSymbol.Name == ListResponseName && currentNamedTypeSymbol.TypeArguments.Length == 1)
      {
        return currentNamedTypeSymbol.TypeArguments[0] as INamedTypeSymbol;
      }
    }

    return null;
  }

  private static bool IsComputed(ISymbol symbol) =>
    symbol.GetAttributes().Any(static attributeData => attributeData.AttributeClass?.Name == ComputedAttributeName);
}
