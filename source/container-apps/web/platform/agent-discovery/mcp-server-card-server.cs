#region Purpose
// Renders the MCP server card served at /.well-known/mcp/server-card.json and /.well-known/mcp.json.
#endregion

#region Design
// Generated, not a static file, so the card and the server cannot disagree: tools is
// McpTools.ToJsonArray (what tools/list returns), protocolVersion is the version the server prefers,
// and serverInfo is McpServerInfo (what initialize returns). Shape is the SEP-1649 card the
// isitagentready scanner accepted for the stub (schema, version, protocolVersion, serverInfo,
// description, transport, authentication, capabilities, tools, status, documentationUrl), with
// capabilities.tools true and status active. URLs stay root-relative like the stub's.
// The same body answers both paths. GET and HEAD, anonymous, Access-Control-Allow-Origin: * (a
// public credential-free document, like the ARD catalog). The GET rows are in
// OpenApiDiscoveryCoverage's shared list; the HEAD rows are in WebServerOpenApiExcludedRoutes.
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

internal static class McpServerCard
{
  public const string SchemaUri = "https://static.modelcontextprotocol.io/schemas/mcp-server-card/v1.json";
  public const string CardVersion = "1.0";
  public const string MediaType = "application/mcp-server-card+json";
  public const string Status = "active";

  private static readonly string[] GetAndHead = [HttpMethods.Get, HttpMethods.Head];

  public static void Map(IEndpointRouteBuilder endpointRouteBuilder)
  {
    ArgumentNullException.ThrowIfNull(endpointRouteBuilder);
    foreach (string path in (string[])[AgentDiscoveryLinks.McpServerCardPath, AgentDiscoveryLinks.McpServerCardAliasPath])
    {
      endpointRouteBuilder.MapMethods
      (
        path,
        GetAndHead,
        (HttpContext httpContext, IOptions<BrandOptions> brandOptions) =>
        {
          httpContext.Response.Headers.AccessControlAllowOrigin = "*";
          return Results.Text(Render(McpServerInfo.From(brandOptions.Value.ProductName)), AgentDiscoveryLinks.JsonMediaType);
        }
      ).AllowAnonymous();
    }
  }

  public static string Render(McpServerInfo mcpServerInfo)
  {
    ArgumentNullException.ThrowIfNull(mcpServerInfo);

    JsonObject documentJsonObject = new()
    {
      ["$schema"] = SchemaUri,
      ["version"] = CardVersion,
      ["protocolVersion"] = McpEndpoint.PreferredProtocolVersion,
      ["serverInfo"] = mcpServerInfo.ToJsonObject(),
      ["description"] =
        $"Live MCP server for {mcpServerInfo.Title}. Streamable HTTP at {AgentDiscoveryLinks.McpPath} (POST JSON-RPC, "
        + "stateless, anonymous, read-only). Tools: " + string.Join(", ", McpTools.All.Select(static mcpTool => mcpTool.Name))
        + ". Browser WebMCP is a separate transport: " + WebMcpDiscoveryCatalog.DocumentPath
        + ". Signing in and paid calls use the REST API: " + AgentDiscoveryLinks.AuthPath + " and "
        + AgentDiscoveryLinks.OpenApiPath + ".",
      ["transport"] = new JsonObject
      {
        ["type"] = "streamable-http",
        ["endpoint"] = AgentDiscoveryLinks.McpPath,
      },
      ["authentication"] = new JsonObject
      {
        ["required"] = false,
        ["schemes"] = new JsonArray(),
      },
      ["capabilities"] = new JsonObject
      {
        ["tools"] = true,
        ["resources"] = false,
        ["prompts"] = false,
      },
      ["tools"] = McpTools.ToJsonArray(),
      ["status"] = Status,
      ["documentationUrl"] = AgentDiscoveryLinks.LlmsPath,
    };

    return documentJsonObject.ToJsonString(AgentDiscoveryJson.IndentedJsonSerializerOptions);
  }
}

internal sealed record McpServerInfo(string Name, string Title, string Version)
{
  public static McpServerInfo From(string productName)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(productName);
    return new McpServerInfo(Slug(productName), productName, AssemblyVersion());
  }

  public JsonObject ToJsonObject() =>
    new()
    {
      ["name"] = Name,
      ["title"] = Title,
      ["version"] = Version,
    };

  private static string Slug(string productName)
  {
    StringBuilder slugStringBuilder = new(productName.Length);
    foreach (char character in productName)
    {
      if (char.IsAsciiLetterOrDigit(character))
      {
        slugStringBuilder.Append(char.ToLowerInvariant(character));
      }
      else if (slugStringBuilder.Length > 0 && slugStringBuilder[^1] != '-')
      {
        slugStringBuilder.Append('-');
      }
    }

    string slug = slugStringBuilder.ToString().TrimEnd('-');
    return slug.Length > 0 ? slug : "mcp-server";
  }

  private static string AssemblyVersion()
  {
    Assembly assembly = typeof(McpServerInfo).Assembly;
    string? informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
    if (!string.IsNullOrWhiteSpace(informational))
    {
      int plus = informational.IndexOf('+', StringComparison.Ordinal);
      return plus < 0 ? informational : informational[..plus];
    }

    return assembly.GetName().Version?.ToString() ?? "0.0.0";
  }
}
