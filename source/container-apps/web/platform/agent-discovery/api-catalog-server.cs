#region Purpose
// Renders the RFC 9727 API Catalog served at /.well-known/api-catalog as an application/linkset+json document.
#endregion

#region Design
// Two linkset entries. The first is anchored at <origin>/api (the API root, the x402 tip alias)
// and links the OpenAPI document (service-desc), Scalar and llms.txt (service-doc), and the health
// check (status). The second is anchored at <origin>/mcp (the live Streamable-HTTP MCP server, task
// 575-006) and links its server card (service-desc, application/mcp-server-card+json) and llms.txt
// (service-doc). Task 575-008 adds two commerce entries: one anchored at <origin>/ucp/v1 (the UCP
// REST checkout adapter) whose service-desc is the /.well-known/ucp profile, and one anchored at
// <origin>/acp/v1 (the ACP checkout adapter) whose service-desc is /.well-known/acp.json; both
// link llms.txt as service-doc. Every href is absolute and built from the origin the endpoint resolved for this
// request, so the same build serves any host and names no deployment hostname.
// The media type carries the RFC 9727 profile parameter. A reader that compares only the media
// type still sees application/linkset+json.
// Render: origin is an absolute http(s) URL ending in "/" (LinkPreview.ResolveOrigin's shape).
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

internal static class ApiCatalog
{
  public const string Path = AgentDiscoveryLinks.ApiCatalogPath;
  public const string MediaType = "application/linkset+json";
  public const string ProfileUri = "https://www.rfc-editor.org/info/rfc9727";
  public const string ContentType = MediaType + "; profile=\"" + ProfileUri + "\"";

  public static string Render(Uri originUri)
  {
    ArgumentNullException.ThrowIfNull(originUri);

    JsonObject entryJsonObject = new()
    {
      ["anchor"] = Absolute(originUri, AgentDiscoveryLinks.ApiAnchorPath),
      ["service-desc"] = new JsonArray
      (
        Target(originUri, AgentDiscoveryLinks.OpenApiPath, AgentDiscoveryLinks.OpenApiMediaType)
      ),
      ["service-doc"] = new JsonArray
      (
        Target(originUri, AgentDiscoveryLinks.ScalarPath, MediaTypeNames.Text.Html),
        Target(originUri, AgentDiscoveryLinks.LlmsPath, AgentDiscoveryLinks.MarkdownMediaType)
      ),
      ["status"] = new JsonArray
      (
        Target(originUri, AgentDiscoveryLinks.HealthPath, MediaTypeNames.Text.Plain)
      ),
    };

    JsonObject mcpEntryJsonObject = new()
    {
      ["anchor"] = Absolute(originUri, AgentDiscoveryLinks.McpPath),
      ["service-desc"] = new JsonArray
      (
        Target(originUri, AgentDiscoveryLinks.McpServerCardPath, McpServerCard.MediaType)
      ),
      ["service-doc"] = new JsonArray
      (
        Target(originUri, AgentDiscoveryLinks.LlmsPath, AgentDiscoveryLinks.MarkdownMediaType)
      ),
    };

    JsonObject documentJsonObject = new()
    {
      ["linkset"] = new JsonArray
      (
        entryJsonObject,
        mcpEntryJsonObject,
        CommerceEntry(originUri, AgentDiscoveryLinks.UcpRestBasePath, AgentDiscoveryLinks.UcpProfilePath),
        CommerceEntry(originUri, AgentDiscoveryLinks.AcpApiBasePath, AgentDiscoveryLinks.AcpDiscoveryPath)
      ),
    };

    return documentJsonObject.ToJsonString(AgentDiscoveryJson.IndentedJsonSerializerOptions);
  }

  public static string Absolute(Uri originUri, string rootRelativePath)
  {
    ArgumentNullException.ThrowIfNull(originUri);
    ArgumentNullException.ThrowIfNull(rootRelativePath);
    return new Uri(originUri, rootRelativePath.TrimStart('/')).AbsoluteUri;
  }

  private static JsonObject CommerceEntry(Uri originUri, string anchorPath, string discoveryPath) =>
    new()
    {
      ["anchor"] = Absolute(originUri, anchorPath),
      ["service-desc"] = new JsonArray(Target(originUri, discoveryPath, AgentDiscoveryLinks.JsonMediaType)),
      ["service-doc"] = new JsonArray(Target(originUri, AgentDiscoveryLinks.LlmsPath, AgentDiscoveryLinks.MarkdownMediaType)),
    };

  private static JsonObject Target(Uri originUri, string path, string mediaType) =>
    new()
    {
      ["href"] = Absolute(originUri, path),
      ["type"] = mediaType,
    };
}
