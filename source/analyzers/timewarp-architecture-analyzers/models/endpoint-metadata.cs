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
// FromSymbol: callers filter ClientOnly contracts through HostedRouteDiscovery before calling.
// This method does not apply that filter. A whitespace route, a missing [ApiRoute], or incomplete
// constructor arguments report TWE007 and never emit Get.
// CollectTags: Default OpenAPI tag = leaf namespace when Features is an ancestor
// (…Features.WeatherForecast → WeatherForecast; …Features.Admin.Roles → Roles).
#endregion

namespace TimeWarp.Architecture.Analyzers.Models;

using System.Collections.Generic;
using TimeWarp.Architecture.Analyzers;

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
  string? AnonymousReason = null)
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
      && AnonymousReason == other.AnonymousReason;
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
    return hashCode.ToHashCode();
  }

  public static EndpointEmitModel FromSymbol(INamedTypeSymbol symbol)
  {
    string className = symbol.Name;
    string ns = symbol.ContainingNamespace.ToDisplayString();

    INamedTypeSymbol? requestClass = symbol.GetTypeMembers()
      .FirstOrDefault(static m => m.Name is "Query" or "Command");

    if (requestClass is null)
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

    string requestTypeName = requestClass.Name;
    string route = string.Empty;
    string httpVerb = string.Empty;
    bool verbUnresolved = false;
    string unresolvedVerbDisplay = string.Empty;

    AttributeData? apiRouteAttribute = requestClass.GetAttributes()
      .FirstOrDefault(static attr => HostedRouteDiscovery.IsApiRouteAttribute(attr));

    if (apiRouteAttribute?.ConstructorArguments.Length >= 2)
    {
      route = apiRouteAttribute.ConstructorArguments[0].Value?.ToString() ?? string.Empty;
      if (string.IsNullOrWhiteSpace(route))
      {
        verbUnresolved = true;
        unresolvedVerbDisplay = "<empty route>";
        route = string.Empty;
      }
      else
      {
        string? resolvedName = HostedRouteDiscovery.ResolveHttpVerbName(apiRouteAttribute.ConstructorArguments[1]);
        string? methodName = resolvedName is null
          ? null
          : HostedRouteDiscovery.ConvertHttpVerbToMethodName(resolvedName);

        if (methodName is null)
        {
          verbUnresolved = true;
          unresolvedVerbDisplay = resolvedName
            ?? apiRouteAttribute.ConstructorArguments[1].Value?.ToString()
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

    bool isEmptyRequest = !requestClass
      .GetMembers()
      .OfType<IPropertySymbol>()
      .Any(static property =>
        property.DeclaredAccessibility == Accessibility.Public &&
        !property.IsStatic);

    string? authorizationPolicy = null;
    string? authenticationSchemes = null;
    string? roles = null;
    bool allowAnonymous = false;
    string? anonymousReason = null;

    AttributeData? endpointAuthorize = symbol.GetAttributes()
      .FirstOrDefault(static attr => attr.AttributeClass?.Name == "EndpointAuthorizeAttribute");
    AttributeData? endpointAllowAnonymous = symbol.GetAttributes()
      .FirstOrDefault(static attr => attr.AttributeClass?.Name == "EndpointAllowAnonymousAttribute");

    if (endpointAuthorize is not null)
    {
      allowAnonymous = false;
      authorizationPolicy = GetNamedStringArgument(endpointAuthorize, "Policy");
      authenticationSchemes = GetNamedStringArgument(endpointAuthorize, "AuthenticationSchemes");
      roles = GetNamedStringArgument(endpointAuthorize, "Roles");
    }
    else if (endpointAllowAnonymous is not null)
    {
      allowAnonymous = true;
      anonymousReason = ReadAnonymousReason(endpointAllowAnonymous);
    }

    ImmutableArray<string> tags = CollectTags(symbol);
    (
      string? operationName,
      string? operationDescription,
      string? operationDetails,
      string? operationGroup,
      string? operationTitle,
      bool? operationDestructive,
      bool? operationOpenWorld
    ) = ReadOperation(requestClass);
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
      AnonymousReason: anonymousReason);
  }

  private static string? ReadAnonymousReason(AttributeData attribute)
  {
    if (attribute.ConstructorArguments.Length == 0)
    {
      return null;
    }

    string? reason = attribute.ConstructorArguments[0].Value as string;
    return string.IsNullOrWhiteSpace(reason) ? null : reason;
  }

  private static (string? Name, string? Description, string? Details, string? Group, string? Title, bool? Destructive, bool? OpenWorld) ReadOperation(
    INamedTypeSymbol requestClass)
  {
    AttributeData? operation = requestClass.GetAttributes()
      .FirstOrDefault(static attr =>
        HostedRouteDiscovery.HasMetadataName(attr.AttributeClass, OperationAttributeFullName));
    if (operation is null)
    {
      return (null, null, null, null, null, null, null);
    }

    string? name = operation.ConstructorArguments.Length > 0
      ? operation.ConstructorArguments[0].Value as string
      : null;
    if (string.IsNullOrWhiteSpace(name))
    {
      return (null, null, null, null, null, null, null);
    }

    return (
      name,
      GetNamedStringArgument(operation, "Description"),
      GetNamedStringArgument(operation, "Details"),
      GetNamedStringArgument(operation, "Group"),
      GetNamedStringArgument(operation, "Title"),
      ReadBoolHint(requestClass, DestructiveAttributeFullName),
      ReadBoolHint(requestClass, OpenWorldAttributeFullName));
  }

  private static bool? ReadBoolHint(INamedTypeSymbol requestClass, string attributeFullName)
  {
    foreach (AttributeData attribute in requestClass.GetAttributes())
    {
      if (!HostedRouteDiscovery.HasMetadataName(attribute.AttributeClass, attributeFullName))
      {
        continue;
      }

      return attribute.ConstructorArguments.Length == 0
        || attribute.ConstructorArguments[0].Value is not false;
    }

    return null;
  }

  private static ImmutableArray<string> CollectTags(INamedTypeSymbol symbol)
  {
    var tags = new List<string>();

    INamespaceSymbol? walk = symbol.ContainingNamespace;
    bool underFeatures = false;
    while (walk is not null)
    {
      if (walk.Name == "Features")
      {
        underFeatures = true;
        break;
      }

      walk = walk.ContainingNamespace;
    }

    if (underFeatures
        && symbol.ContainingNamespace is { IsGlobalNamespace: false } leaf
        && !string.IsNullOrEmpty(leaf.Name))
    {
      tags.Add(leaf.Name);
    }

    AttributeData? openApiTagsAttribute = symbol.GetAttributes()
      .FirstOrDefault(static attr => attr.AttributeClass?.Name == "OpenApiTags");

    if (openApiTagsAttribute is not null)
    {
      foreach (TypedConstant arg in openApiTagsAttribute.ConstructorArguments)
      {
        if (arg.Values.Length > 0)
        {
          tags.AddRange(arg.Values.Select(static v => v.Value?.ToString() ?? string.Empty));
        }
      }
    }

    return tags.Where(static t => !string.IsNullOrEmpty(t)).Distinct().ToImmutableArray();
  }

  private static string? GetNamedStringArgument(AttributeData attribute, string name)
  {
    foreach (KeyValuePair<string, TypedConstant> arg in attribute.NamedArguments)
    {
      if (arg.Key == name)
      {
        string? value = arg.Value.Value?.ToString();
        return string.IsNullOrWhiteSpace(value) ? null : value;
      }
    }

    return null;
  }
}
