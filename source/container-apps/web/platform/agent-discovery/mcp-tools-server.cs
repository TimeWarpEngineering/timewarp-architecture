#region Purpose
// The three read-only discovery tools the /mcp server exposes and the code that runs each one.
#endregion

#region Design
// McpTools.All is the single list. tools/list and the server card both render it through
// ToJsonArray, so the card cannot name a tool the server does not run (task 575-006).
// Every tool is read-only, idempotent, closed-world, and anonymous: annotations say so.
// site_overview reads /llms.txt through AgentDiscoveryWebRoot (the same reader the search corpus
// uses) and links the discovery surfaces with absolute URLs on the resolved public origin.
// list_api_operations asks the keyed IOpenApiDocumentProvider for the host's OpenAPI document
// (the same transformers /openapi/v1.json runs), so the list is never hand-maintained. Security is
// the scheme ids of the operation's requirements; an empty list is anonymous. The x402 marker is a
// documented 402 response, which OpenApiPaymentResponses writes only on paid routes. filter is a
// case-insensitive substring of method, path, operationId, or summary.
// search_site delegates to IAgentSiteSearchService and renders with AgentSiteSearch.Render, the
// /.well-known/search body. It uses the same 500-character query cap.
// A bad argument or an unavailable source is a tool result with isError true (the caller can read
// and correct it), not a JSON-RPC protocol error. Each result carries Markdown text content and the
// same data as structuredContent.
// agent_authentication is hand-written (not generated from contracts). It returns absolute URLs
// for the register and token ceremonies, the timewarp-identity skill, auth.md, and OpenAPI,
// plus the DPoP proof-header rule and that authenticated calls are REST, not MCP.
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

internal sealed record McpToolArgument(string Name, string Description, bool Required, int MaxLength);

internal sealed record McpTool(string Name, string Title, string Description, McpToolArgument? McpToolArgument);

internal sealed record McpToolResult(string Text, JsonObject? StructuredContentJsonObject, bool IsError);

internal static class McpTools
{
  public const string SiteOverviewName = "site_overview";
  public const string ListApiOperationsName = "list_api_operations";
  public const string SearchSiteName = "search_site";
  public const string AgentAuthenticationName = "agent_authentication";
  public const string AgentSkillPath = TimeWarpIdentitySkill.Path;
  public const string QueryArgumentName = "query";
  public const string FilterArgumentName = "filter";
  public const int MaxFilterLength = 200;

  public static IReadOnlyList<McpTool> All { get; } =
  [
    new
    (
      SiteOverviewName,
      "Site overview",
      "Return this host's /llms.txt index and absolute links to its discovery documents: API Catalog, "
      + "OpenAPI, auth.md, the Agent Skills index, the ARD catalog, and the WebMCP document. Start here.",
      null
    ),
    new
    (
      ListApiOperationsName,
      "List API operations",
      "List the REST operations in the live OpenAPI v1 document: method, path, operationId, summary, "
      + "required security schemes (empty means anonymous), and whether the operation documents an x402 "
      + "payment (HTTP 402). Optional filter matches method, path, operationId, or summary.",
      new McpToolArgument
      (
        FilterArgumentName,
        "Case-insensitive substring to match against method, path, operationId, or summary.",
        Required: false,
        MaxFilterLength
      )
    ),
    new
    (
      SearchSiteName,
      "Search site",
      "Search this host's public pages, discovery documents, agent skills, and public API operations. "
      + "Returns ranked Markdown excerpts with paths, the same results as /.well-known/search.",
      new McpToolArgument
      (
        QueryArgumentName,
        "Search terms. Every term must occur in a result.",
        Required: true,
        AgentSearchEndpoint.MaxQueryLength
      )
    ),
    new
    (
      AgentAuthenticationName,
      "Agent authentication",
      "Return the agent-key ceremony as absolute URLs: register and token endpoints, the "
      + "timewarp-identity skill, auth.md, OpenAPI, the DPoP proof-header rule, and that "
      + "authenticated calls go to the REST API with Authorization: Bearer plus DPoP, not through MCP.",
      null
    ),
  ];

  public static McpTool? Find(string name) =>
    All.FirstOrDefault(mcpTool => string.Equals(mcpTool.Name, name, StringComparison.Ordinal));

  public static JsonArray ToJsonArray()
  {
    JsonArray toolsJsonArray = [];
    foreach (McpTool mcpTool in All)
    {
      toolsJsonArray.Add(ToJsonObject(mcpTool));
    }

    return toolsJsonArray;
  }

  private static JsonObject ToJsonObject(McpTool mcpTool)
  {
    JsonObject propertiesJsonObject = [];
    JsonArray requiredJsonArray = [];
    if (mcpTool.McpToolArgument is McpToolArgument mcpToolArgument)
    {
      propertiesJsonObject[mcpToolArgument.Name] = new JsonObject
      {
        ["type"] = "string",
        ["description"] = mcpToolArgument.Description,
        ["minLength"] = 1,
        ["maxLength"] = mcpToolArgument.MaxLength,
      };
      if (mcpToolArgument.Required)
      {
        requiredJsonArray.Add(mcpToolArgument.Name);
      }
    }

    JsonObject inputSchemaJsonObject = new()
    {
      ["type"] = "object",
      ["properties"] = propertiesJsonObject,
    };
    if (requiredJsonArray.Count > 0)
    {
      inputSchemaJsonObject["required"] = requiredJsonArray;
    }

    inputSchemaJsonObject["additionalProperties"] = false;

    return new JsonObject
    {
      ["name"] = mcpTool.Name,
      ["title"] = mcpTool.Title,
      ["description"] = mcpTool.Description,
      ["inputSchema"] = inputSchemaJsonObject,
      ["annotations"] = new JsonObject
      {
        ["title"] = mcpTool.Title,
        ["readOnlyHint"] = true,
        ["destructiveHint"] = false,
        ["idempotentHint"] = true,
        ["openWorldHint"] = false,
      },
    };
  }
}

internal sealed class McpToolRunner
{
  private readonly Uri OriginUri;
  private readonly string OpenApiDocumentName;
  private readonly IWebHostEnvironment WebHostEnvironment;
  private readonly IServiceProvider ServiceProvider;
  private readonly IAgentSiteSearchService AgentSiteSearchService;

  public McpToolRunner
  (
    Uri originUri,
    string openApiDocumentName,
    IWebHostEnvironment webHostEnvironment,
    IServiceProvider serviceProvider,
    IAgentSiteSearchService agentSiteSearchService
  )
  {
    ArgumentNullException.ThrowIfNull(originUri);
    ArgumentException.ThrowIfNullOrWhiteSpace(openApiDocumentName);
    ArgumentNullException.ThrowIfNull(webHostEnvironment);
    ArgumentNullException.ThrowIfNull(serviceProvider);
    ArgumentNullException.ThrowIfNull(agentSiteSearchService);
    OriginUri = originUri;
    OpenApiDocumentName = openApiDocumentName;
    WebHostEnvironment = webHostEnvironment;
    ServiceProvider = serviceProvider;
    AgentSiteSearchService = agentSiteSearchService;
  }

  public Task<McpToolResult> RunAsync(McpTool mcpTool, JsonObject argumentsJsonObject, CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(mcpTool);
    ArgumentNullException.ThrowIfNull(argumentsJsonObject);

    foreach (KeyValuePair<string, JsonNode?> argumentKeyValuePair in argumentsJsonObject)
    {
      if (mcpTool.McpToolArgument is null || !string.Equals(argumentKeyValuePair.Key, mcpTool.McpToolArgument.Name, StringComparison.Ordinal))
      {
        return Task.FromResult(Error($"Unknown argument '{argumentKeyValuePair.Key}' for {mcpTool.Name}."));
      }
    }

    string? argument = null;
    if (mcpTool.McpToolArgument is McpToolArgument mcpToolArgument)
    {
      JsonNode? argumentJsonNode = argumentsJsonObject[mcpToolArgument.Name];
      if (argumentJsonNode is not null)
      {
        if (argumentJsonNode is not JsonValue argumentJsonValue || !argumentJsonValue.TryGetValue(out string? text))
        {
          return Task.FromResult(Error($"Argument '{mcpToolArgument.Name}' must be a string."));
        }

        argument = text.Trim();
      }

      if (string.IsNullOrEmpty(argument))
      {
        if (mcpToolArgument.Required)
        {
          return Task.FromResult(Error($"Argument '{mcpToolArgument.Name}' is required."));
        }

        argument = null;
      }
      else if (argument.Length > mcpToolArgument.MaxLength)
      {
        return Task.FromResult(Error($"Argument '{mcpToolArgument.Name}' is longer than {mcpToolArgument.MaxLength.ToString(CultureInfo.InvariantCulture)} characters."));
      }
    }

    return mcpTool.Name switch
    {
      McpTools.SiteOverviewName => Task.FromResult(SiteOverview()),
      McpTools.ListApiOperationsName => ListApiOperationsAsync(argument, cancellationToken),
      McpTools.SearchSiteName => SearchSiteAsync(argument!, cancellationToken),
      McpTools.AgentAuthenticationName => Task.FromResult(AgentAuthentication()),
      _ => Task.FromResult(Error($"Unknown tool '{mcpTool.Name}'.")),
    };
  }

  private McpToolResult SiteOverview()
  {
    string? llms = AgentDiscoveryWebRoot.ReadText(WebHostEnvironment, AgentDiscoveryLinks.LlmsPath);
    if (llms is null)
    {
      return Error("llms.txt is not available on this host.");
    }

    (string Name, string Path, string MediaType, string Note)[] surfaces =
    [
      ("API Catalog", AgentDiscoveryLinks.ApiCatalogPath, ApiCatalog.MediaType, "RFC 9727 linkset of the REST API and this MCP server."),
      ("OpenAPI v1", AgentDiscoveryLinks.OpenApiPath, AgentDiscoveryLinks.OpenApiMediaType, "REST operations; list_api_operations reads it."),
      ("auth.md", AgentDiscoveryLinks.AuthPath, AgentDiscoveryLinks.MarkdownMediaType, "How an agent registers a key and gets a bearer token."),
      ("Agent Skills index", AgentDiscoveryLinks.AgentSkillsIndexPath, AgentDiscoveryLinks.JsonMediaType, "SKILL.md files with sha256 digests."),
      ("ARD catalog", AgentDiscoveryLinks.AiCatalogPath, AgentDiscoveryLinks.JsonMediaType, "Agentic Resource Discovery entries for every live surface."),
      ("WebMCP document", WebMcpDiscoveryCatalog.DocumentPath, AgentDiscoveryLinks.JsonMediaType, "Browser tools (document.modelContext), a separate transport."),
      ("MCP server card", AgentDiscoveryLinks.McpServerCardPath, AgentDiscoveryLinks.JsonMediaType, "This server's card."),
    ];

    StringBuilder markdownStringBuilder = new();
    markdownStringBuilder.Append("# Site overview\n\n## Discovery surfaces\n\n");
    JsonArray linksJsonArray = [];
    foreach ((string name, string path, string mediaType, string note) in surfaces)
    {
      string url = ApiCatalog.Absolute(OriginUri, path);
      markdownStringBuilder.Append("- [").Append(name).Append("](").Append(url).Append(") `")
        .Append(mediaType).Append("`: ").Append(note).Append('\n');
      linksJsonArray.Add
      (
        new JsonObject
        {
          ["name"] = name,
          ["url"] = url,
          ["type"] = mediaType,
        }
      );
    }

    markdownStringBuilder.Append("\n## llms.txt\n\n").Append(llms);
    JsonObject structuredJsonObject = new()
    {
      ["origin"] = OriginUri.AbsoluteUri,
      ["links"] = linksJsonArray,
      ["llmsTxt"] = llms,
    };
    return new McpToolResult(markdownStringBuilder.ToString(), structuredJsonObject, IsError: false);
  }

  private async Task<McpToolResult> ListApiOperationsAsync(string? filter, CancellationToken cancellationToken)
  {
    IOpenApiDocumentProvider openApiDocumentProvider =
      ServiceProvider.GetRequiredKeyedService<IOpenApiDocumentProvider>(OpenApiDocumentName);
    OpenApiDocument openApiDocument = await openApiDocumentProvider.GetOpenApiDocumentAsync(cancellationToken);

    List<McpApiOperation> operations = [];
    foreach (KeyValuePair<string, IOpenApiPathItem> pathKeyValuePair in openApiDocument.Paths ?? [])
    {
      foreach (KeyValuePair<HttpMethod, OpenApiOperation> operationKeyValuePair in pathKeyValuePair.Value.Operations ?? [])
      {
        OpenApiOperation openApiOperation = operationKeyValuePair.Value;
        List<string> security = [];
        foreach (OpenApiSecurityRequirement openApiSecurityRequirement in openApiOperation.Security ?? [])
        {
          foreach (OpenApiSecuritySchemeReference openApiSecuritySchemeReference in openApiSecurityRequirement.Keys)
          {
            string? schemeId = openApiSecuritySchemeReference.Reference.Id;
            if (!string.IsNullOrEmpty(schemeId) && !security.Contains(schemeId, StringComparer.Ordinal))
            {
              security.Add(schemeId);
            }
          }
        }

        McpApiOperation mcpApiOperation = new
        (
          operationKeyValuePair.Key.Method.ToUpperInvariant(),
          pathKeyValuePair.Key,
          openApiOperation.OperationId ?? string.Empty,
          openApiOperation.Summary ?? string.Empty,
          security,
          openApiOperation.Responses?.ContainsKey("402") == true
        );
        if (filter is null || mcpApiOperation.Matches(filter))
        {
          operations.Add(mcpApiOperation);
        }
      }
    }

    operations.Sort
    (
      static (leftMcpApiOperation, rightMcpApiOperation) =>
      {
        int byPath = string.CompareOrdinal(leftMcpApiOperation.Path, rightMcpApiOperation.Path);
        return byPath != 0 ? byPath : string.CompareOrdinal(leftMcpApiOperation.Method, rightMcpApiOperation.Method);
      }
    );

    string documentUrl = ApiCatalog.Absolute(OriginUri, AgentDiscoveryLinks.OpenApiPath);
    StringBuilder markdownStringBuilder = new();
    markdownStringBuilder.Append("# API operations\n\nSource: ").Append(documentUrl).Append('\n');
    if (filter is not null)
    {
      markdownStringBuilder.Append("Filter: ").Append(filter).Append('\n');
    }

    markdownStringBuilder.Append("Count: ").Append(operations.Count.ToString(CultureInfo.InvariantCulture)).Append("\n\n");
    JsonArray operationsJsonArray = [];
    foreach (McpApiOperation mcpApiOperation in operations)
    {
      markdownStringBuilder.Append("- `").Append(mcpApiOperation.Method).Append(' ').Append(mcpApiOperation.Path).Append('`');
      if (mcpApiOperation.OperationId.Length > 0)
      {
        markdownStringBuilder.Append(" operationId `").Append(mcpApiOperation.OperationId).Append('`');
      }

      if (mcpApiOperation.Summary.Length > 0)
      {
        markdownStringBuilder.Append(": ").Append(mcpApiOperation.Summary);
      }

      markdownStringBuilder.Append(" (auth: ")
        .Append(mcpApiOperation.Security.Count == 0 ? "anonymous" : string.Join(" or ", mcpApiOperation.Security))
        .Append(mcpApiOperation.X402 ? "; x402 payment: HTTP 402" : string.Empty)
        .Append(")\n");

      JsonArray securityJsonArray = [];
      foreach (string scheme in mcpApiOperation.Security)
      {
        securityJsonArray.Add(scheme);
      }

      operationsJsonArray.Add
      (
        new JsonObject
        {
          ["method"] = mcpApiOperation.Method,
          ["path"] = mcpApiOperation.Path,
          ["operationId"] = mcpApiOperation.OperationId,
          ["summary"] = mcpApiOperation.Summary,
          ["security"] = securityJsonArray,
          ["anonymous"] = mcpApiOperation.Security.Count == 0,
          ["x402"] = mcpApiOperation.X402,
        }
      );
    }

    JsonObject structuredJsonObject = new()
    {
      ["document"] = documentUrl,
      ["count"] = operations.Count,
      ["operations"] = operationsJsonArray,
    };
    if (filter is not null)
    {
      structuredJsonObject["filter"] = filter;
    }

    return new McpToolResult(markdownStringBuilder.ToString(), structuredJsonObject, IsError: false);
  }

  private async Task<McpToolResult> SearchSiteAsync(string query, CancellationToken cancellationToken)
  {
    AgentSiteSearchAnswer agentSiteSearchAnswer = await AgentSiteSearchService.SearchAsync(query, cancellationToken);
    if (!agentSiteSearchAnswer.Available)
    {
      return Error(AgentSearchEndpoint.UnavailableText);
    }

    JsonArray hitsJsonArray = [];
    foreach (AgentSiteSearchHit agentSiteSearchHit in agentSiteSearchAnswer.Hits.Take(AgentSiteSearch.MaxHits))
    {
      hitsJsonArray.Add
      (
        new JsonObject
        {
          ["title"] = agentSiteSearchHit.Title,
          ["path"] = agentSiteSearchHit.Path,
          ["url"] = ApiCatalog.Absolute(OriginUri, agentSiteSearchHit.Path),
          ["excerpt"] = agentSiteSearchHit.Excerpt,
          ["score"] = agentSiteSearchHit.Score,
        }
      );
    }

    JsonObject structuredJsonObject = new()
    {
      ["query"] = query,
      ["hits"] = hitsJsonArray,
    };
    string markdown = AgentSiteSearch.Render(query, agentSiteSearchAnswer.Hits, OriginUri);
    return new McpToolResult(markdown, structuredJsonObject, IsError: false);
  }

  private McpToolResult AgentAuthentication()
  {
    string registerOptionsUrl = ApiCatalog.Absolute(OriginUri, "/" + AgentIdentityClient.RegisterOptionsRoute);
    string registerUrl = ApiCatalog.Absolute(OriginUri, "/" + AgentIdentityClient.RegisterRoute);
    string tokenOptionsUrl = ApiCatalog.Absolute(OriginUri, "/" + AgentIdentityClient.TokenOptionsRoute);
    string tokenUrl = ApiCatalog.Absolute(OriginUri, "/" + AgentIdentityClient.TokenRoute);
    string skillUrl = ApiCatalog.Absolute(OriginUri, McpTools.AgentSkillPath);
    string authUrl = ApiCatalog.Absolute(OriginUri, AgentDiscoveryLinks.AuthPath);
    string openApiUrl = ApiCatalog.Absolute(OriginUri, AgentDiscoveryLinks.OpenApiPath);
    const string proofRule =
      "Every issued agent token is bound to the proving key (RFC 9449 DPoP). "
      + "Authenticated REST calls must send Authorization: Bearer <token> and a DPoP header: "
      + "a compact ES256 JWT with typ dpop+jwt, the public JWK in the header, and claims "
      + "htm, htu, iat, jti, and ath (SHA-256 of the access token). The server rejects a missing, "
      + "stale, replayed, or mismatched proof with 401 and WWW-Authenticate: "
      + DPoPProof.WwwAuthenticateInvalidProof
      + ".";
    const string restNotMcp =
      "Authenticated calls go to the REST API with Authorization: Bearer <token> plus the DPoP proof, not through MCP. "
      + "This MCP server is anonymous discovery only.";

    StringBuilder markdownStringBuilder = new();
    markdownStringBuilder.Append("# Agent authentication\n\n");
    markdownStringBuilder.Append("- Register options: [").Append(registerOptionsUrl).Append("](").Append(registerOptionsUrl).Append(")\n");
    markdownStringBuilder.Append("- Register: [").Append(registerUrl).Append("](").Append(registerUrl).Append(")\n");
    markdownStringBuilder.Append("- Token options: [").Append(tokenOptionsUrl).Append("](").Append(tokenOptionsUrl).Append(")\n");
    markdownStringBuilder.Append("- Token: [").Append(tokenUrl).Append("](").Append(tokenUrl).Append(")\n");
    markdownStringBuilder.Append("- Skill: [").Append(skillUrl).Append("](").Append(skillUrl).Append(")\n");
    markdownStringBuilder.Append("- auth.md: [").Append(authUrl).Append("](").Append(authUrl).Append(")\n");
    markdownStringBuilder.Append("- OpenAPI: [").Append(openApiUrl).Append("](").Append(openApiUrl).Append(")\n\n");
    markdownStringBuilder.Append("## Proof header\n\n").Append(proofRule).Append("\n\n");
    markdownStringBuilder.Append("## REST, not MCP\n\n").Append(restNotMcp).Append('\n');

    JsonObject structuredJsonObject = new()
    {
      ["registerOptions"] = registerOptionsUrl,
      ["register"] = registerUrl,
      ["tokenOptions"] = tokenOptionsUrl,
      ["token"] = tokenUrl,
      ["skill"] = skillUrl,
      ["auth"] = authUrl,
      ["openapi"] = openApiUrl,
      ["proofHeader"] = proofRule,
      ["authenticatedCalls"] = restNotMcp,
    };
    return new McpToolResult(markdownStringBuilder.ToString(), structuredJsonObject, IsError: false);
  }

  private static McpToolResult Error(string message) => new(message, null, IsError: true);

  private sealed record McpApiOperation
  (
    string Method,
    string Path,
    string OperationId,
    string Summary,
    IReadOnlyList<string> Security,
    bool X402
  )
  {
    public bool Matches(string filter) =>
      Method.Contains(filter, StringComparison.OrdinalIgnoreCase)
      || Path.Contains(filter, StringComparison.OrdinalIgnoreCase)
      || OperationId.Contains(filter, StringComparison.OrdinalIgnoreCase)
      || Summary.Contains(filter, StringComparison.OrdinalIgnoreCase);
  }
}
