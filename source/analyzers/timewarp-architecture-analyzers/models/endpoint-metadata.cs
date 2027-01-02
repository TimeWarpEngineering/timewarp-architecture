#region Purpose
// Equatable emit model for the FastEndpoint generator: everything needed to emit (or diagnose)
// an [ApiEndpoint] contract without retaining Roslyn symbols across Collect.
#endregion

#region Design
// One flat DTO decouples template emission from Roslyn symbol traversal, so the generated-code
// template can change without touching symbol-walking logic.
// OpenAPI summary and description come only from [Operation] on the nested request: Summary is
// its Description and Description is its Details. No XML doc comment is read, so the contract
// has one source for each text. TWA0035 requires the Description on every routed contract.
// Details keeps its line breaks; the emitter escapes them inside the string literal. An
// [EndpointAllowAnonymous] reason is appended to the description ("Intentionally anonymous. …")
// so a public GET is not mistaken for a dropped 401.
// Tags default to the leaf namespace under Features (…Features.Admin.Roles → "Roles"), keeping
// OpenAPI grouping aligned with the vertical-slice Id without per-endpoint annotation.
// [OpenApiTags] is additive; Distinct de-dupes.
// HttpVerb is resolved via enum member name (metadata stores the underlying int — Value.ToString
// would emit "1" for Post). Fail-closed: unknown or unresolvable verbs leave VerbUnresolved
// true and never default to Get — the generator reports TWE007 and skips emission.
// RequestTypeName is the nested "Query" or "Command" so BaseFastEndpoint<TRequest,TResponse>
// binds the correct request type.
// Authorization: [EndpointAuthorize] drives Policies/Roles/
// AuthSchemes. [EndpointAllowAnonymous] (and ONLY that attribute) sets AllowAnonymous=true.
// Absence of BOTH markers leaves AllowAnonymous=false with no Policy/Roles/Schemes, so
// BuildAuthConfiguration emits nothing — FastEndpoints then requires authentication by default.
// When both markers are present, [EndpointAuthorize] wins (TWA0014 separately flags that as a
// contract-author error — the generator picks a deterministic winner).
// No custom endpoint type: emission always uses BaseFastEndpoint.
// Record shape supports Collect plus in-batch route-conflict detection without static
// cross-compilation state. Equals/GetHashCode SequenceEqual Tags: ImmutableArray<T>'s
// IEquatable is reference equality of the backing array, which would rebuild every
// *Endpoint.g.cs on unrelated host edits even when tag content is unchanged.
// [Operation] (TimeWarp.Contracts.OperationAttribute) on the nested request supplies
// OperationName, OperationDescription, OperationGroup, and OperationTitle, and its Details is the
// Description field. An absent
// attribute leaves those null, and leaves OperationDestructive and OperationOpenWorld
// null too. A whitespace name leaves all of them null, matching the contracts generator:
// the attribute constructor rejects that name, so the other fields are not an operation
// on their own. A whitespace description, details, group, or title leaves that one field null.
// DestructiveAttribute and OpenWorldAttribute are read by metadata name. Absent is null,
// not false. The FastEndpoint template does not read these values, so HTTP endpoint
// emission is unchanged and none of them prefixes the route.
// Route is the server form (ApiRouteTemplate.ServerTemplate): a typed-id segment
// `{CredentialId:CredentialId}` becomes `{CredentialId:guid}`, the constraint ASP.NET resolves.
// FromSymbol: callers filter ClientOnly contracts through HostedRouteDiscovery before calling.
// This method does not apply that filter. A whitespace route, a missing [ApiRoute], or incomplete
// constructor arguments report TWE007 and never emit Get.
// CollectTags: Default OpenAPI tag = leaf namespace when Features is an ancestor
// (…Features.WeatherForecast → WeatherForecast; …Features.Admin.Roles → Roles).
#endregion

namespace TimeWarp.Architecture.Analyzers.Models;

internal sealed record EndpointEmitModel(
  string Namespace,
  string ClassName,
  string Route,
  string HttpVerb,
  string RequestTypeName,
  string Summary,
  string Description,
  ImmutableArray<string> Tags,
  string? AuthorizationPolicy,
  string? AuthenticationSchemes,
  string? Roles,
  bool AllowAnonymous,
  bool IsEmptyRequest,
  bool MissingQueryOrCommand,
  bool VerbUnresolved,
  string UnresolvedVerbDisplay,
  string? OperationName,
  string? OperationDescription,
  string? OperationGroup = null,
  string? OperationTitle = null,
  bool? OperationDestructive = null,
  bool? OperationOpenWorld = null,
  string? AnonymousReason = null,
  bool RequiresTenant = false)
{
  private const string OperationAttributeFullName = "TimeWarp.Contracts.OperationAttribute";
  private const string DestructiveAttributeFullName = "TimeWarp.Contracts.DestructiveAttribute";
  private const string OpenWorldAttributeFullName = "TimeWarp.Contracts.OpenWorldAttribute";

  public bool Equals(EndpointEmitModel? other)
  {
    if (other is null)
    {
      return false;
    }

    if (ReferenceEquals(this, other))
    {
      return true;
    }

    return Namespace == other.Namespace
      && ClassName == other.ClassName
      && Route == other.Route
      && HttpVerb == other.HttpVerb
      && RequestTypeName == other.RequestTypeName
      && Summary == other.Summary
      && Description == other.Description
      && Tags.SequenceEqual(other.Tags, StringComparer.Ordinal)
      && AuthorizationPolicy == other.AuthorizationPolicy
      && AuthenticationSchemes == other.AuthenticationSchemes
      && Roles == other.Roles
      && AllowAnonymous == other.AllowAnonymous
      && IsEmptyRequest == other.IsEmptyRequest
      && MissingQueryOrCommand == other.MissingQueryOrCommand
      && VerbUnresolved == other.VerbUnresolved
      && UnresolvedVerbDisplay == other.UnresolvedVerbDisplay
      && OperationName == other.OperationName
      && OperationDescription == other.OperationDescription
      && OperationGroup == other.OperationGroup
      && OperationTitle == other.OperationTitle
      && OperationDestructive == other.OperationDestructive
      && OperationOpenWorld == other.OperationOpenWorld
      && AnonymousReason == other.AnonymousReason
      && RequiresTenant == other.RequiresTenant;
  }

  public override int GetHashCode()
  {
    HashCode hashCode = new();
    hashCode.Add(Namespace);
    hashCode.Add(ClassName);
    hashCode.Add(Route);
    hashCode.Add(HttpVerb);
    hashCode.Add(RequestTypeName);
    hashCode.Add(Summary);
    hashCode.Add(Description);
    foreach (string tag in Tags)
    {
      hashCode.Add(tag, StringComparer.Ordinal);
    }

    hashCode.Add(AuthorizationPolicy);
    hashCode.Add(AuthenticationSchemes);
    hashCode.Add(Roles);
    hashCode.Add(AllowAnonymous);
    hashCode.Add(IsEmptyRequest);
    hashCode.Add(MissingQueryOrCommand);
    hashCode.Add(VerbUnresolved);
    hashCode.Add(UnresolvedVerbDisplay);
    hashCode.Add(OperationName);
    hashCode.Add(OperationDescription);
    hashCode.Add(OperationGroup);
    hashCode.Add(OperationTitle);
    hashCode.Add(OperationDestructive);
    hashCode.Add(OperationOpenWorld);
    hashCode.Add(AnonymousReason);
    hashCode.Add(RequiresTenant);
    return hashCode.ToHashCode();
  }

  public static EndpointEmitModel FromSymbol(INamedTypeSymbol namedTypeSymbol)
  {
    string className = namedTypeSymbol.Name;
    string ns = namedTypeSymbol.ContainingNamespace.ToDisplayString();

    INamedTypeSymbol? requestClassNamedTypeSymbol = namedTypeSymbol.GetTypeMembers()
      .FirstOrDefault(static namedTypeSymbol => namedTypeSymbol.Name is "Query" or "Command");

    if (requestClassNamedTypeSymbol is null)
    {
      return new EndpointEmitModel(
        Namespace: ns,
        ClassName: className,
        Route: string.Empty,
        HttpVerb: string.Empty,
        RequestTypeName: string.Empty,
        Summary: string.Empty,
        Description: string.Empty,
        Tags: ImmutableArray<string>.Empty,
        AuthorizationPolicy: null,
        AuthenticationSchemes: null,
        Roles: null,
        AllowAnonymous: false,
        IsEmptyRequest: false,
        MissingQueryOrCommand: true,
        VerbUnresolved: false,
        UnresolvedVerbDisplay: string.Empty,
        OperationName: null,
        OperationDescription: null,
        OperationGroup: null,
        OperationTitle: null,
        OperationDestructive: null,
        OperationOpenWorld: null,
        AnonymousReason: null);
    }

    string requestTypeName = requestClassNamedTypeSymbol.Name;
    string route = string.Empty;
    string httpVerb = string.Empty;
    bool verbUnresolved = false;
    string unresolvedVerbDisplay = string.Empty;

    AttributeData? apiRouteAttributeData = requestClassNamedTypeSymbol.GetAttributes()
      .FirstOrDefault(static attributeData => HostedRouteDiscovery.IsApiRouteAttribute(attributeData));

    if (apiRouteAttributeData?.ConstructorArguments.Length >= 2)
    {
      route = ApiRouteTemplate.ServerTemplate(apiRouteAttributeData.ConstructorArguments[0].Value?.ToString() ?? string.Empty);
      if (string.IsNullOrWhiteSpace(route))
      {
        verbUnresolved = true;
        unresolvedVerbDisplay = "<empty route>";
        route = string.Empty;
      }
      else
      {
        string? resolvedName = HostedRouteDiscovery.ResolveHttpVerbName(apiRouteAttributeData.ConstructorArguments[1]);
        string? methodName = resolvedName is null
          ? null
          : HostedRouteDiscovery.ConvertHttpVerbToMethodName(resolvedName);

        if (methodName is null)
        {
          verbUnresolved = true;
          unresolvedVerbDisplay = resolvedName
            ?? apiRouteAttributeData.ConstructorArguments[1].Value?.ToString()
            ?? "<missing>";
        }
        else
        {
          httpVerb = methodName;
        }
      }
    }
    else
    {
      verbUnresolved = true;
      unresolvedVerbDisplay = "<missing ApiRoute>";
    }

    bool isEmptyRequest = !requestClassNamedTypeSymbol
      .GetMembers()
      .OfType<IPropertySymbol>()
      .Any(static propertySymbol =>
        propertySymbol.DeclaredAccessibility == Accessibility.Public &&
        !propertySymbol.IsStatic);

    string? authorizationPolicy = null;
    string? authenticationSchemes = null;
    string? roles = null;
    bool allowAnonymous = false;
    string? anonymousReason = null;

    AttributeData? endpointAuthorizeAttributeData = namedTypeSymbol.GetAttributes()
      .FirstOrDefault(static attributeData => attributeData.AttributeClass?.Name == "EndpointAuthorizeAttribute");
    AttributeData? endpointAllowAnonymousAttributeData = namedTypeSymbol.GetAttributes()
      .FirstOrDefault(static attributeData => attributeData.AttributeClass?.Name == "EndpointAllowAnonymousAttribute");

    if (endpointAuthorizeAttributeData is not null)
    {
      allowAnonymous = false;
      authorizationPolicy = GetNamedStringArgument(endpointAuthorizeAttributeData, "Policy");
      authenticationSchemes = GetNamedStringArgument(endpointAuthorizeAttributeData, "AuthenticationSchemes");
      roles = GetNamedStringArgument(endpointAuthorizeAttributeData, "Roles");
    }
    else if (endpointAllowAnonymousAttributeData is not null)
    {
      allowAnonymous = true;
      anonymousReason = ReadAnonymousReason(endpointAllowAnonymousAttributeData);
    }

    ImmutableArray<string> tags = CollectTags(namedTypeSymbol);
    (
      string? operationName,
      string? operationDescription,
      string? operationDetails,
      string? operationGroup,
      string? operationTitle,
      bool? operationDestructive,
      bool? operationOpenWorld
    ) = ReadOperation(requestClassNamedTypeSymbol);
    string summary = operationDescription?.Trim() ?? string.Empty;
    string description = operationDetails ?? string.Empty;

    return new EndpointEmitModel(
      Namespace: ns,
      ClassName: className,
      Route: route,
      HttpVerb: httpVerb,
      RequestTypeName: requestTypeName,
      Summary: summary,
      Description: description,
      Tags: tags,
      AuthorizationPolicy: authorizationPolicy,
      AuthenticationSchemes: authenticationSchemes,
      Roles: roles,
      AllowAnonymous: allowAnonymous,
      IsEmptyRequest: isEmptyRequest,
      MissingQueryOrCommand: false,
      VerbUnresolved: verbUnresolved,
      UnresolvedVerbDisplay: unresolvedVerbDisplay,
      OperationName: operationName,
      OperationDescription: operationDescription,
      OperationGroup: operationGroup,
      OperationTitle: operationTitle,
      OperationDestructive: operationDestructive,
      OperationOpenWorld: operationOpenWorld,
      AnonymousReason: anonymousReason,
      RequiresTenant: namedTypeSymbol.GetAttributes().Any(static attributeData =>
        attributeData.AttributeClass?.Name == "EndpointTenantAttribute"));
  }

  private static string? ReadAnonymousReason(AttributeData attributeData)
  {
    if (attributeData.ConstructorArguments.Length == 0)
    {
      return null;
    }

    string? reason = attributeData.ConstructorArguments[0].Value as string;
    return string.IsNullOrWhiteSpace(reason) ? null : reason;
  }

  private static (string? Name, string? Description, string? Details, string? Group, string? Title, bool? Destructive, bool? OpenWorld) ReadOperation(
    INamedTypeSymbol requestClassNamedTypeSymbol)
  {
    AttributeData? operationAttributeData = requestClassNamedTypeSymbol.GetAttributes()
      .FirstOrDefault(static attributeData =>
        HostedRouteDiscovery.HasMetadataName(attributeData.AttributeClass, OperationAttributeFullName));
    if (operationAttributeData is null)
    {
      return (null, null, null, null, null, null, null);
    }

    string? name = operationAttributeData.ConstructorArguments.Length > 0
      ? operationAttributeData.ConstructorArguments[0].Value as string
      : null;
    if (string.IsNullOrWhiteSpace(name))
    {
      return (null, null, null, null, null, null, null);
    }

    return (
      name,
      GetNamedStringArgument(operationAttributeData, "Description"),
      GetNamedStringArgument(operationAttributeData, "Details"),
      GetNamedStringArgument(operationAttributeData, "Group"),
      GetNamedStringArgument(operationAttributeData, "Title"),
      ReadBoolHint(requestClassNamedTypeSymbol, DestructiveAttributeFullName),
      ReadBoolHint(requestClassNamedTypeSymbol, OpenWorldAttributeFullName));
  }

  private static bool? ReadBoolHint(INamedTypeSymbol requestClassNamedTypeSymbol, string attributeFullName)
  {
    foreach (AttributeData attributeData in requestClassNamedTypeSymbol.GetAttributes())
    {
      if (!HostedRouteDiscovery.HasMetadataName(attributeData.AttributeClass, attributeFullName))
      {
        continue;
      }

      return attributeData.ConstructorArguments.Length == 0
        || attributeData.ConstructorArguments[0].Value is not false;
    }

    return null;
  }

  private static ImmutableArray<string> CollectTags(INamedTypeSymbol namedTypeSymbol)
  {
    var tags = new List<string>();

    INamespaceSymbol? walkNamespaceSymbol = namedTypeSymbol.ContainingNamespace;
    bool underFeatures = false;
    while (walkNamespaceSymbol is not null)
    {
      if (walkNamespaceSymbol.Name == "Features")
      {
        underFeatures = true;
        break;
      }

      walkNamespaceSymbol = walkNamespaceSymbol.ContainingNamespace;
    }

    if (underFeatures
        && namedTypeSymbol.ContainingNamespace is { IsGlobalNamespace: false } leafNamespaceSymbol
        && !string.IsNullOrEmpty(leafNamespaceSymbol.Name))
    {
      tags.Add(leafNamespaceSymbol.Name);
    }

    AttributeData? openApiTagsAttributeData = namedTypeSymbol.GetAttributes()
      .FirstOrDefault(static attributeData => attributeData.AttributeClass?.Name == "OpenApiTags");

    if (openApiTagsAttributeData is not null)
    {
      foreach (TypedConstant argTypedConstant in openApiTagsAttributeData.ConstructorArguments)
      {
        if (argTypedConstant.Values.Length > 0)
        {
          tags.AddRange(argTypedConstant.Values.Select(static typedConstant => typedConstant.Value?.ToString() ?? string.Empty));
        }
      }
    }

    return tags.Where(static t => !string.IsNullOrEmpty(t)).Distinct().ToImmutableArray();
  }

  private static string? GetNamedStringArgument(AttributeData attributeData, string name)
  {
    foreach (KeyValuePair<string, TypedConstant> argKeyValuePair in attributeData.NamedArguments)
    {
      if (argKeyValuePair.Key == name)
      {
        string? value = argKeyValuePair.Value.Value?.ToString();
        return string.IsNullOrWhiteSpace(value) ? null : value;
      }
    }

    return null;
  }
}
