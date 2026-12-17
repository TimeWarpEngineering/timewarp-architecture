#region Purpose
// Serves the Agent Skills index and each skill-md document it lists, rendered from code on every request.
#endregion

#region Design
// Task 628: the skills were static files under web-spa wwwroot with literal sha256 digests in
// index.json. Generation rewrites the template name inside the skills, so a generated app served
// bytes the literal digests did not describe. Now the skills are built from code: the protocol
// text from TimeWarp.Identity (AgentKeySkillProtocol), the host facts from this app's contracts,
// scopes, brand, and discovery constants (TimeWarpIdentitySkill, HostDiscoverySkill).
// Serve time, not build time: the product name is BrandOptions configuration, the WebMCP route
// rows come from the IActionCatalog registered at startup, and both can differ per deployment of
// one build. A build-time file would bake one value in and need an MSBuild or generator step
// that reads runtime configuration. Rendering is a few kilobytes of string building and one
// SHA-256 per skill, so it runs per request and nothing is cached.
// Render returns each skill as the exact UTF-8 bytes (no BOM) the skill route writes, and the
// index digest is SHA-256 over those same bytes, so the digest describes what is served by
// construction, in this repo and in every generated app. No digest is committed.
// Same URLs and media types as the static files: index.json as application/json, SKILL.md as
// text/markdown, both utf-8. GET and HEAD, anonymous, never 402. The GET row of the index is in
// OpenApiDiscoveryCoverage's shared list; the other rows are in WebServerOpenApiExcludedRoutes.
// The search corpus and the MCP tools read the same Render output, so search hits and the served
// skill cannot disagree.
// ContractRoute reads the [ApiRoute] on a contract request type through CustomAttributeData (the
// attribute is generated per contracts assembly, so it is matched by name). A request type without
// one fails at render, and the readiness tests render every skill.
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

internal sealed record AgentSkillDocument(string Name, string Description, string Path, byte[] Bytes)
{
  public string Digest => "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Bytes));
}

internal static class AgentSkills
{
  public const string IndexPath = AgentDiscoveryLinks.AgentSkillsIndexPath;
  public const string SchemaUri = "https://schemas.agentskills.io/discovery/0.2.0/schema.json";
  public const string SkillType = "skill-md";
  public const string IndexContentType = "application/json; charset=utf-8";
  public const string SkillContentType = "text/markdown; charset=utf-8";

  private static readonly string[] GetAndHead = [HttpMethods.Get, HttpMethods.Head];

  public static IReadOnlyList<string> SkillPaths { get; } = [TimeWarpIdentitySkill.Path, HostDiscoverySkill.Path];

  public static void Map(IEndpointRouteBuilder endpointRouteBuilder)
  {
    ArgumentNullException.ThrowIfNull(endpointRouteBuilder);

    endpointRouteBuilder.MapMethods
    (
      IndexPath,
      GetAndHead,
      (IOptions<BrandOptions> brandOptions, IActionCatalog actionCatalog) =>
        Results.Bytes(RenderIndex(Render(brandOptions.Value.ProductName, actionCatalog.Entries)), IndexContentType)
    ).AllowAnonymous();

    foreach (string path in SkillPaths)
    {
      endpointRouteBuilder.MapMethods
      (
        path,
        GetAndHead,
        (IOptions<BrandOptions> brandOptions, IActionCatalog actionCatalog) =>
          Results.Bytes(Find(Render(brandOptions.Value.ProductName, actionCatalog.Entries), path).Bytes, SkillContentType)
      ).AllowAnonymous();
    }
  }

  public static IReadOnlyList<AgentSkillDocument> Render(string productName, IEnumerable<ActionCatalogEntry> actionCatalogEntries)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(productName);
    ArgumentNullException.ThrowIfNull(actionCatalogEntries);
    IReadOnlyList<string> routeScopedToolRoutes = WebMcpDiscoveryCatalog.AgentToolRouteTemplates(actionCatalogEntries);
    return
    [
      Document(TimeWarpIdentitySkill.Name, TimeWarpIdentitySkill.Description(productName), TimeWarpIdentitySkill.Path, TimeWarpIdentitySkill.Render(productName)),
      Document(HostDiscoverySkill.Name, HostDiscoverySkill.Description(productName), HostDiscoverySkill.Path, HostDiscoverySkill.Render(productName, routeScopedToolRoutes)),
    ];
  }

  public static byte[] RenderIndex(IReadOnlyList<AgentSkillDocument> agentSkillDocuments)
  {
    ArgumentNullException.ThrowIfNull(agentSkillDocuments);
    JsonArray skillsJsonArray = [];
    foreach (AgentSkillDocument agentSkillDocument in agentSkillDocuments)
    {
      skillsJsonArray.Add
      (
        new JsonObject
        {
          ["name"] = agentSkillDocument.Name,
          ["type"] = SkillType,
          ["description"] = agentSkillDocument.Description,
          ["url"] = agentSkillDocument.Path,
          ["digest"] = agentSkillDocument.Digest,
        }
      );
    }

    JsonObject indexJsonObject = new()
    {
      ["$schema"] = SchemaUri,
      ["skills"] = skillsJsonArray,
    };
    return Encoding.UTF8.GetBytes(indexJsonObject.ToJsonString(AgentDiscoveryJson.IndentedJsonSerializerOptions) + "\n");
  }

  public static string FrontMatter(string name, string description) =>
    "---\nname: " + name + "\ndescription: " + description + "\n---\n\n";

  private static AgentSkillDocument Document(string name, string description, string path, string markdown) =>
    new(name, description, path, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(markdown));

  private static AgentSkillDocument Find(IReadOnlyList<AgentSkillDocument> agentSkillDocuments, string path) =>
    agentSkillDocuments.First(agentSkillDocument => string.Equals(agentSkillDocument.Path, path, StringComparison.Ordinal));
}

internal readonly record struct ContractRoute(string Method, string Path)
{
  private const string ApiRouteAttributeName = "ApiRouteAttribute";

  public static ContractRoute Of(Type requestType)
  {
    ArgumentNullException.ThrowIfNull(requestType);
    foreach (CustomAttributeData customAttributeData in requestType.GetCustomAttributesData())
    {
      if (!string.Equals(customAttributeData.AttributeType.Name, ApiRouteAttributeName, StringComparison.Ordinal)
        || customAttributeData.ConstructorArguments.Count != 2)
      {
        continue;
      }

      string routeTemplate = (string)customAttributeData.ConstructorArguments[0].Value!;
      var httpVerb = (HttpVerb)Convert.ToInt32(customAttributeData.ConstructorArguments[1].Value, CultureInfo.InvariantCulture);
      return new ContractRoute(httpVerb.ToString().ToUpperInvariant(), "/" + WithoutConstraints(routeTemplate));
    }

    throw new InvalidOperationException((requestType.FullName ?? requestType.Name) + " has no [ApiRoute].");
  }

  public string Code => "`" + Path + "`";

  public string MethodAndPath => "`" + Method + " " + Path + "`";

  private static string WithoutConstraints(string routeTemplate)
  {
    StringBuilder stringBuilder = new(routeTemplate.Length);
    bool inParameter = false;
    bool inConstraint = false;
    foreach (char character in routeTemplate)
    {
      if (character == '{')
      {
        inParameter = true;
        inConstraint = false;
      }
      else if (character == '}')
      {
        inParameter = false;
        inConstraint = false;
      }
      else if (character == ':' && inParameter)
      {
        inConstraint = true;
      }

      if (!inConstraint)
      {
        stringBuilder.Append(character);
      }
    }

    return stringBuilder.ToString();
  }
}
