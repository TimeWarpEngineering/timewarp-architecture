#region Purpose
// The generated WebMCP discovery document and the page-load navigate payload.
#endregion

#region Design
// Backend MCP (the server card) and frontend WebMCP are separate transports. This type describes
// only the browser transport. The card is live (task 575-006) and lists the backend tools; this
// document only points at it and repeats capabilities.tools, it does not list those tools.
// Anonymous destinations are AgentSiteMap for the caller-supplied principal, the same list
// navigate's enum uses. Route-scoped tools are PageRegistry.ActionScopes rows whose IActionCatalog
// visibility includes Agent, the same filter CatalogAgentToolSet uses, so a human-only action
// stays on the page and out of this document. The published name is the entry's wire name
// (CatalogToolName.ToWire, task 614), the name the publisher and Ask offer.
// A page action missing from the catalog fails the build of the document. CatalogName remains
// the derivation the registry test checks against those entry names.
// Page-load JSON is AgentNavigate.Create for that principal in Ask before editing, so the early
// tool is the real navigate tool and the person approves. '<' is escaped so the JSON can sit in
// an HTML script element. No page route literal belongs in this file; the guard test rejects one.
// AgentToolRouteTemplates: the same route rows, so the host-discovery agent skill names the routes
// this document lists (task 628).
// PageLoadJsonAsync: navigate payload embedded in the host page. Ask before editing, so the person approves.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

public static class WebMcpDiscoveryCatalog
{
  public const string DocumentPath = "/.well-known/webmcp.json";

  public const string CardPath = "/.well-known/mcp/server-card.json";

  public const string Transport = "webmcp";

  public const string FeatureDetect = "typeof navigator.modelContext";

  public const string ChromeFlag = "#enable-webmcp-testing";

  public const string Polyfill = "MCP-B";

  public const string Trace = "Copy trace";

  public const string BackendNote =
    "Backend MCP is a separate transport. The server card names a live Streamable-HTTP endpoint with "
    + "read-only discovery tools (capabilities.tools is true). Those tools are listed in the card, not here.";

  private static readonly JsonSerializerOptions DocumentJsonSerializerOptions = new(JsonSerializerDefaults.Web)
  {
    WriteIndented = true,
  };

  public static string CatalogName(Type actionType)
  {
    ArgumentNullException.ThrowIfNull(actionType);
    Type setType = actionType.DeclaringType ?? actionType;
    Type ownerType = setType.DeclaringType ?? setType;
    const string stateSuffix = "State";
    const string setSuffix = "ActionSet";
    string ownerName = ownerType.Name.EndsWith(stateSuffix, StringComparison.Ordinal)
      ? ownerType.Name[..^stateSuffix.Length]
      : ownerType.Name;
    string actionName = setType.Name.EndsWith(setSuffix, StringComparison.Ordinal)
      ? setType.Name[..^setSuffix.Length]
      : setType.Name;
    return ownerName + "." + actionName;
  }

  public static async Task<string> DocumentJsonAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    IEnumerable<ActionCatalogEntry> entries,
    string? path
  )
  {
    ArgumentNullException.ThrowIfNull(userClaimsPrincipal);
    ArgumentNullException.ThrowIfNull(authorizationService);
    ArgumentNullException.ThrowIfNull(entries);
    IReadOnlyList<AgentSiteMap.Destination> destinations =
      await AgentSiteMap.DestinationsAsync(userClaimsPrincipal, authorizationService, path);
    IReadOnlyList<WebMcpRouteTools> routes = RouteTools(entries);

    WebMcpDiscoveryDocument webMcpDiscoveryDocument = new
    (
      Transport,
      new WebMcpBackendCard(CardPath, CapabilitiesTools: true, BackendNote),
      ["document.modelContext", "navigator.modelContext"],
      AgentNavigate.ToolName,
      [AgentNavigate.ToolName, AgentSiteMap.ToolName, PageAgentContext.ToolName],
      destinations,
      routes,
      new WebMcpInspector(FeatureDetect, ChromeFlag, Polyfill, Trace)
    );
    return JsonSerializer.Serialize(webMcpDiscoveryDocument, DocumentJsonSerializerOptions);
  }

  public static IReadOnlyList<string> AgentToolRouteTemplates(IEnumerable<ActionCatalogEntry> entries) =>
    [.. RouteTools(entries).Select(static webMcpRouteTools => webMcpRouteTools.RouteTemplate)];

  private static List<WebMcpRouteTools> RouteTools(IEnumerable<ActionCatalogEntry> entries)
  {
    ArgumentNullException.ThrowIfNull(entries);
    Dictionary<Type, ActionCatalogEntry> byType = [];
    foreach (ActionCatalogEntry actionCatalogEntry in entries)
    {
      byType[actionCatalogEntry.ActionType] = actionCatalogEntry;
    }

    List<WebMcpRouteTools> routes = [];
    foreach (PageActionScope pageActionScope in PageRegistry.ActionScopes)
    {
      List<string> tools = [];
      foreach (Type actionType in pageActionScope.ActionTypes)
      {
        if (!byType.TryGetValue(actionType, out ActionCatalogEntry? entryActionCatalogEntry))
        {
          throw new InvalidOperationException
          (
            "PageRegistry action " + (actionType.FullName ?? actionType.Name) + " is not an IActionCatalog entry."
          );
        }

        if (!entryActionCatalogEntry.Visibility.HasFlag(ActionVisibility.Agent))
        {
          continue;
        }

        tools.Add(CatalogToolName.ToWire(entryActionCatalogEntry.Name));
      }

      if (tools.Count == 0)
      {
        continue;
      }

      string[] published = [.. tools];
      foreach (string routeTemplate in pageActionScope.RouteTemplates)
      {
        routes.Add(new WebMcpRouteTools(routeTemplate, published));
      }
    }

    return routes;
  }

  public static async Task<string> PageLoadJsonAsync
  (
    ClaimsPrincipal userClaimsPrincipal,
    IAuthorizationService authorizationService,
    string? path
  )
  {
    ArgumentNullException.ThrowIfNull(userClaimsPrincipal);
    ArgumentNullException.ThrowIfNull(authorizationService);
    IReadOnlyList<AgentSiteMap.Destination> destinations =
      await AgentSiteMap.DestinationsAsync(userClaimsPrincipal, authorizationService, path);
    CatalogAgentTool catalogAgentTool = AgentNavigate.Create(destinations, AgentEditMode.AskBeforeEditing);
    var schemaJsonNode = JsonNode.Parse(catalogAgentTool.InputSchema);
    JsonObject payloadJsonObject = new()
    {
      ["name"] = catalogAgentTool.Name,
      ["description"] = catalogAgentTool.Description,
      ["inputSchema"] = schemaJsonNode,
      ["requiresApproval"] = catalogAgentTool.RequiresApproval,
      ["refusal"] = AgentNavigate.Refusal,
    };
    return payloadJsonObject.ToJsonString().Replace("<", "\\u003c", StringComparison.Ordinal);
  }

  internal sealed record WebMcpRouteTools(
    [property: JsonPropertyName("routeTemplate")] string RouteTemplate,
    [property: JsonPropertyName("tools")] IReadOnlyList<string> Tools);

  internal sealed record WebMcpDiscoveryDocument(
    [property: JsonPropertyName("transport")] string Transport,
    [property: JsonPropertyName("backendMcp")] WebMcpBackendCard WebMcpBackendCard,
    [property: JsonPropertyName("entryPoints")] IReadOnlyList<string> EntryPoints,
    [property: JsonPropertyName("pageLoadTool")] string PageLoadTool,
    [property: JsonPropertyName("everyPageTools")] IReadOnlyList<string> EveryPageTools,
    [property: JsonPropertyName("anonymousDestinations")] IReadOnlyList<AgentSiteMap.Destination> AnonymousDestinations,
    [property: JsonPropertyName("routeScopedTools")] IReadOnlyList<WebMcpRouteTools> RouteScopedTools,
    [property: JsonPropertyName("inspector")] WebMcpInspector WebMcpInspector);

  internal sealed record WebMcpBackendCard(
    [property: JsonPropertyName("card")] string Card,
    [property: JsonPropertyName("capabilitiesTools")] bool CapabilitiesTools,
    [property: JsonPropertyName("note")] string Note);

  internal sealed record WebMcpInspector(
    [property: JsonPropertyName("featureDetect")] string FeatureDetect,
    [property: JsonPropertyName("chromeFlag")] string ChromeFlag,
    [property: JsonPropertyName("polyfill")] string Polyfill,
    [property: JsonPropertyName("trace")] string Trace);
}
