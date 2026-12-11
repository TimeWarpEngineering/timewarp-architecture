#region Purpose
// Renders the Agentic Resource Discovery (ARD) catalog served at /.well-known/ai-catalog.json.
#endregion

#region Design
// Shape from the isitagentready ARD skill and the ARD spec entry rules: specVersion, host
// (displayName from BrandOptions.ProductName, identifier did:web:<host>), and entries. Each entry
// has identifier urn:air:<fqdn>:<namespace>:<name>, displayName, a media type, exactly one of
// url or data (always url here), and 2 to 5 representativeQueries.
// Honesty rule: only surfaces that answer today are entries — the OpenAPI REST document, the
// Agent Skills index, the A2A Agent Card, the WebMCP discovery document, and the live MCP server
// (task 575-006), and the two agentic commerce documents (task 575-008): the UCP business profile
// and the ACP discovery document, each backed by a live checkout adapter. The MCP entry's url is the server card (application/mcp-server-card+json), which
// names the /mcp Streamable-HTTP endpoint and its tools.
// did:web encodes a port as %3A (did:web method spec), so a dev host on localhost:63611 gets
// did:web:localhost%3A63611. The urn:air publisher is the host name without the port.
// Media types: application/openapi+json matches the Link header and API Catalog; the agent
// skills and A2A types are the ARD-recognized ones; WebMCP has no registered type, so it is
// application/json. The MCP entry uses McpServerCard.MediaType.
// Render: origin is an absolute http(s) URL ending in "/" (LinkPreview.ResolveOrigin's shape).
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

internal static class AiCatalog
{
  public const string Path = AgentDiscoveryLinks.AiCatalogPath;
  public const string SpecVersion = "1.0";
  public const string AgentSkillsMediaType = "application/agent-skills+json";
  public const string AgentCardMediaType = "application/a2a-agent-card+json";

  private sealed record Entry
  (
    string Namespace,
    string Name,
    string DisplayNameSuffix,
    string MediaType,
    string Path,
    string[] RepresentativeQueries
  );

  private static readonly Entry[] Entries =
  [
    new
    (
      "api",
      "openapi",
      "REST API (OpenAPI)",
      AgentDiscoveryLinks.OpenApiMediaType,
      AgentDiscoveryLinks.OpenApiPath,
      [
        "register an agent public key and get a scoped bearer token",
        "check whether the service is healthy",
        "send a voluntary x402 tip",
      ]
    ),
    new
    (
      "skills",
      "agent-skills-index",
      "Agent Skills index",
      AgentSkillsMediaType,
      AgentDiscoveryLinks.AgentSkillsIndexPath,
      [
        "how does an agent authenticate on this host",
        "which discovery documents does this host publish",
      ]
    ),
    new
    (
      "a2a",
      "agent-card",
      "A2A Agent Card",
      AgentCardMediaType,
      AgentDiscoveryLinks.AgentCardPath,
      [
        "what skills does this agent offer",
        "how do I sign in as an agent",
      ]
    ),
    new
    (
      "webmcp",
      "browser-tools",
      "WebMCP browser tools",
      AgentDiscoveryLinks.JsonMediaType,
      WebMcpDiscoveryCatalog.DocumentPath,
      [
        "which pages can a browser agent navigate to",
        "which tools does the page register for a browser agent",
      ]
    ),
    new
    (
      "mcp",
      "discovery-server",
      "MCP server",
      McpServerCard.MediaType,
      AgentDiscoveryLinks.McpServerCardPath,
      [
        "give me an overview of this site and its discovery documents",
        "which REST operations does this API offer",
        "search this site for passkey sign-in",
      ]
    ),
    new
    (
      "commerce",
      "ucp-checkout",
      "UCP checkout (Universal Commerce Protocol)",
      AgentDiscoveryLinks.JsonMediaType,
      AgentDiscoveryLinks.UcpProfilePath,
      [
        "buy a prepaid metered-API credit pack",
        "open a UCP checkout session and pay it with x402",
        "send a voluntary tip through checkout",
      ]
    ),
    new
    (
      "commerce",
      "acp-checkout",
      "ACP checkout (Agentic Commerce Protocol)",
      AgentDiscoveryLinks.JsonMediaType,
      AgentDiscoveryLinks.AcpDiscoveryPath,
      [
        "create an ACP checkout session for a digital offer",
        "complete an agentic checkout with an x402 payment",
      ]
    ),
  ];

  public static string Render(Uri originUri, string displayName)
  {
    ArgumentNullException.ThrowIfNull(originUri);
    ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

    string host = originUri.IdnHost;
    JsonArray entriesJsonArray = [];
    foreach (Entry entry in Entries)
    {
      JsonArray queriesJsonArray = [];
      foreach (string query in entry.RepresentativeQueries)
      {
        queriesJsonArray.Add(query);
      }

      entriesJsonArray.Add
      (
        new JsonObject
        {
          ["identifier"] = $"urn:air:{host}:{entry.Namespace}:{entry.Name}",
          ["displayName"] = $"{displayName} {entry.DisplayNameSuffix}",
          ["type"] = entry.MediaType,
          ["url"] = ApiCatalog.Absolute(originUri, entry.Path),
          ["representativeQueries"] = queriesJsonArray,
        }
      );
    }

    JsonObject documentJsonObject = new()
    {
      ["specVersion"] = SpecVersion,
      ["host"] = new JsonObject
      {
        ["displayName"] = displayName,
        ["identifier"] = DidWeb(originUri),
      },
      ["entries"] = entriesJsonArray,
    };

    return documentJsonObject.ToJsonString(AgentDiscoveryJson.IndentedJsonSerializerOptions);
  }

  public static string DidWeb(Uri originUri)
  {
    ArgumentNullException.ThrowIfNull(originUri);
    string host = originUri.IdnHost;
    return originUri.IsDefaultPort
      ? $"did:web:{host}"
      : $"did:web:{host}%3A{originUri.Port.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
  }
}
