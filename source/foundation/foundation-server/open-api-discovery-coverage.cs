#region Purpose
// Tells OpenAPI readers which public web routes exist outside the generated FastEndpoints operations.
#endregion

#region Design
// ExcludeNonFastEndpoints stays on, so minimal APIs stay out of the document. Web-server opts in. Api-server does not: it does not serve these routes.
// GET /api/health is MapHealthChecks. The body is the status name as text/plain. The Postgres
// check, when registered, opens a connection, so this is not the liveness probe.
// GET and POST /api are TipDiscoveryAlias rewrites of /api/tip. The alias is its own path so a
// missing entry is not read as a missing route. Its responses (content and headers), parameters,
// and request body are shallow copies of the /api/tip operation of the same verb, taken after the
// operation transformers ran (a host's payment 402/503 included), so the alias cannot document
// less than the route it rewrites to.
// Operation ids follow the contracts' <resource>.<action> style: health.get, and
// each alias is its /api/tip operation's id plus -alias (tip.get-alias, tip.submit-alias), so a
// renamed tip operation renames its alias.
// /.well-known discovery documents are excluded. info.description is what Scalar renders, and
// x-timewarp-excluded-routes is the same list for a reader that does not parse markdown.
// Both point at /llms.txt.
// Liveness is listed, not an operation: it reports the process, not this API. Its
// entry and the health description both read IngressPaths.WebServerAlivePath, so they cannot name
// different probes. The host adds its own non-operation routes (OpenApiExcludedRoute) from the
// constants its Map calls use. info.description names the families that are not listed (Razor
// pages, static files, Blazor framework routes, this document, Scalar, and Development-only
// routes), so "a missing path is an exclusion" stays true. The web-server discovery-coverage test
// skips exactly those families, enumerates the served routes and methods, and fails on an
// unlisted one. MapDefaultEndpoints also serves HealthEndpointPaths.Alive in every environment,
// and the ingress catch-all forwards a public /alive to web-server, so that path is listed too.
#endregion

namespace TimeWarp.Foundation;

internal static class OpenApiDiscoveryCoverage
{
  internal const string ExtensionName = "x-timewarp-excluded-routes";

  internal const string HealthPath = TimeWarp.Foundation.Configuration.IngressPaths.WebServerHealthPath;

  internal const string HealthOperationId = "health.get";

  internal const string AlivePath = TimeWarp.Foundation.Configuration.IngressPaths.WebServerAlivePath;

  internal const string LivenessSentence = "Liveness is GET " + AlivePath + ".";

  internal const string TipAliasPath = TimeWarp.Foundation.Configuration.IngressPaths.TipDiscoveryAliasPath;

  internal const string TipPath = "/api/tip";

  internal const string OutsideHeading = "## Routes outside this document";

  internal const string AliasSentence =
    "GET and POST /api and /api/ rewrite to /api/tip before routing.";

  internal const string UnlistedFamilies =
    "Razor pages, static files (such as `/llms.txt`), Blazor framework routes (`/_framework`, `/_blazor`), "
    + "this document (`/openapi/v1.json`), Scalar (`/scalar/v1`), and Development-only routes";

  private const string LlmsPath = "/llms.txt";

  private static readonly OpenApiExcludedRoute[] SharedRoutes =
  [
    new("GET", "/.well-known/mcp/server-card.json", "MCP server card for the live Streamable-HTTP server at POST /mcp. capabilities.tools is true.", LlmsPath),
    new("GET", "/.well-known/mcp.json", "Alias of /.well-known/mcp/server-card.json.", LlmsPath),
    new("GET", "/.well-known/agent-skills/index.json", "Agent Skills index. Each digest is the SHA-256 of the skill bytes served at its url.", LlmsPath),
    new("GET", "/.well-known/agent-card.json", "Unsigned A2A agent card. No JSON-RPC task endpoint.", LlmsPath),
    new("GET", "/.well-known/agent.json", "Alias of /.well-known/agent-card.json.", LlmsPath),
    new("GET", "/.well-known/webmcp.json", "Generated WebMCP document for the browser, not this REST API.", LlmsPath),
    new
    (
      "GET",
      AlivePath,
      "Liveness probe. The ingress forwards it to web-server "
      + TimeWarp.Foundation.Configuration.HealthEndpointPaths.Alive
      + ", which runs only the self check and opens no dependency. The body is text/plain: Healthy (200) "
      + "or Unhealthy (503). Readiness is GET " + HealthPath + ".",
      LlmsPath
    ),
    new
    (
      "GET",
      TimeWarp.Foundation.Configuration.HealthEndpointPaths.Alive,
      "The same self check as GET " + AlivePath + ", served by MapDefaultEndpoints in every environment. "
      + "The ingress forwards an unmatched public path to web-server, so this path answers too. "
      + "The body is text/plain: Healthy (200) or Unhealthy (503).",
      LlmsPath
    ),
  ];

  internal static void Register(OpenApiOptions openApiOptions, IReadOnlyList<OpenApiExcludedRoute>? hostRoutes)
  {
    ArgumentNullException.ThrowIfNull(openApiOptions);
    OpenApiExcludedRoute[] routes = [.. SharedRoutes, .. hostRoutes ?? []];
    openApiOptions.AddDocumentTransformer
    (
      (openApiDocument, openApiDocumentTransformerContext, cancellationToken) => AddCoverageAsync(openApiDocument, routes, openApiDocumentTransformerContext, cancellationToken)
    );
  }

  private static Task AddCoverageAsync
  (
    OpenApiDocument openApiDocument,
    OpenApiExcludedRoute[] routes,
    OpenApiDocumentTransformerContext openApiDocumentTransformerContext,
    CancellationToken cancellationToken
  )
  {
    _ = openApiDocumentTransformerContext;
    _ = cancellationToken;
    if (openApiDocument.Extensions?.ContainsKey(ExtensionName) == true)
    {
      return Task.CompletedTask;
    }

    openApiDocument.Paths ??= new OpenApiPaths();
    AddHealth(openApiDocument);
    AddTipAlias(openApiDocument);
    NoteCanonicalTip(openApiDocument);
    NoteExclusions(openApiDocument, routes);
    openApiDocument.AddExtension(ExtensionName, new JsonNodeExtension(ExcludedArray(routes)));
    return Task.CompletedTask;
  }

  private static void AddHealth(OpenApiDocument openApiDocument)
  {
    if (openApiDocument.Paths.ContainsKey(HealthPath))
    {
      return;
    }

    OpenApiPathItem openApiPathItem = new();
    openApiPathItem.AddOperation
    (
      HttpMethod.Get,
      AnonymousOperation
      (
        openApiDocument,
        HealthOperationId,
        "Web server health",
        "Anonymous ASP.NET health check. The body is text/plain and is one status name: "
        + "Healthy, Degraded, or Unhealthy. 200 is Healthy or Degraded. 503 is Unhealthy. "
        + "When the PostgresDbContext check is registered, this route opens a database connection. "
        + "Do not use it as an uptime probe. " + LivenessSentence,
        "Health",
        ("200", PlainText("Healthy or Degraded. The body is that status name.")),
        ("503", PlainText("Unhealthy. The body is Unhealthy."))
      )
    );
    openApiDocument.Paths.Add(HealthPath, openApiPathItem);
  }

  private static void AddTipAlias(OpenApiDocument openApiDocument)
  {
    if (openApiDocument.Paths.ContainsKey(TipAliasPath))
    {
      return;
    }

    const string description =
      AliasSentence + " "
      + "The responses, parameters, and request body are copied from the /api/tip operation, "
      + "including 402 PAYMENT-REQUIRED and 503 when payment is disabled or misconfigured. Anonymous.";

    openApiDocument.Paths.TryGetValue(TipPath, out IOpenApiPathItem? tipOpenApiPathItem);
    OpenApiPathItem openApiPathItem = new();
    openApiPathItem.AddOperation
    (
      HttpMethod.Get,
      AliasOperation(openApiDocument, tipOpenApiPathItem, HttpMethod.Get, description)
    );
    openApiPathItem.AddOperation
    (
      HttpMethod.Post,
      AliasOperation(openApiDocument, tipOpenApiPathItem, HttpMethod.Post, description)
    );
    openApiDocument.Paths.Add(TipAliasPath, openApiPathItem);
  }

  private static OpenApiOperation AliasOperation
  (
    OpenApiDocument openApiDocument,
    IOpenApiPathItem? tipOpenApiPathItem,
    HttpMethod httpMethod,
    string description
  )
  {
    string verb = httpMethod.Method.ToUpperInvariant();
    OpenApiOperation? tipOpenApiOperation = null;
    _ = tipOpenApiPathItem?.Operations?.TryGetValue(httpMethod, out tipOpenApiOperation);
    OpenApiOperation openApiOperation = AnonymousOperation
    (
      openApiDocument,
      AliasOperationId(tipOpenApiOperation, httpMethod),
      "Discovery alias of " + verb + " " + TipPath,
      description,
      "Tip"
    );

    if (tipOpenApiOperation?.Responses is null || tipOpenApiOperation.Responses.Count == 0)
    {
      openApiOperation.Responses!.Add("200", new OpenApiResponse { Description = "Same responses as " + verb + " " + TipPath + "." });
      return openApiOperation;
    }

    foreach (KeyValuePair<string, IOpenApiResponse> entryKeyValuePair in tipOpenApiOperation.Responses)
    {
      openApiOperation.Responses!.Add(entryKeyValuePair.Key, entryKeyValuePair.Value.CreateShallowCopy());
    }

    if (tipOpenApiOperation.Parameters is not null)
    {
      openApiOperation.Parameters = [.. tipOpenApiOperation.Parameters.Select(static openApiParameter => openApiParameter.CreateShallowCopy())];
    }

    openApiOperation.RequestBody = tipOpenApiOperation.RequestBody?.CreateShallowCopy();
    return openApiOperation;
  }

  private static string AliasOperationId(OpenApiOperation? tipOpenApiOperation, HttpMethod httpMethod) =>
    OpenApiOperationNames.IsOperationId(tipOpenApiOperation?.OperationId)
      ? tipOpenApiOperation!.OperationId + "-alias"
      : "tip." + httpMethod.Method.ToLowerInvariant() + "-alias";

  private static void NoteCanonicalTip(OpenApiDocument openApiDocument)
  {
    if (!openApiDocument.Paths.TryGetValue(TipPath, out IOpenApiPathItem? openApiPathItem) || openApiPathItem.Operations is null)
    {
      return;
    }

    foreach (OpenApiOperation openApiOperation in openApiPathItem.Operations.Values)
    {
      if (openApiOperation.Description?.Contains(AliasSentence, StringComparison.Ordinal) == true)
      {
        continue;
      }

      openApiOperation.Description = string.IsNullOrWhiteSpace(openApiOperation.Description)
        ? AliasSentence
        : openApiOperation.Description.TrimEnd() + " " + AliasSentence;
    }
  }

  private static void NoteExclusions(OpenApiDocument openApiDocument, OpenApiExcludedRoute[] routes)
  {
    if (openApiDocument.Info.Description?.Contains(OutsideHeading, StringComparison.Ordinal) == true)
    {
      return;
    }

    string note = Description(routes);
    openApiDocument.Info.Description = string.IsNullOrWhiteSpace(openApiDocument.Info.Description)
      ? note
      : openApiDocument.Info.Description.TrimEnd() + "\n\n" + note;
  }

  private static string Description(OpenApiExcludedRoute[] routes)
  {
    string lines =
      OutsideHeading + "\n\n"
      + "This document includes the web-server FastEndpoints operations, `GET " + HealthPath + "`, "
      + "and `GET` and `POST /api` (a rewrite alias of `/api/tip`, including `/api/`).\n\n"
      + "The routes below are served but are not operations. A missing path is one of these "
      + "exclusions, not a missing route. Not listed: " + UnlistedFamilies + ". "
      + "Scalar ([/scalar/v1](/scalar/v1)) shows this note. "
      + "Index: [" + LlmsPath + "](" + LlmsPath + "). The same list is `" + ExtensionName + "`.\n";

    foreach (OpenApiExcludedRoute openApiExcludedRoute in routes)
    {
      lines += "\n- `" + openApiExcludedRoute.Method + " " + openApiExcludedRoute.Path + "` — " + openApiExcludedRoute.Reason;
      if (openApiExcludedRoute.See is not null)
      {
        lines += " See [" + openApiExcludedRoute.See + "](" + openApiExcludedRoute.See + ").";
      }
    }

    return lines;
  }

  private static JsonArray ExcludedArray(OpenApiExcludedRoute[] routes)
  {
    JsonArray jsonArray = [];
    foreach (OpenApiExcludedRoute openApiExcludedRoute in routes)
    {
      JsonObject entryJsonObject = new()
      {
        ["path"] = openApiExcludedRoute.Path,
        ["method"] = openApiExcludedRoute.Method,
        ["reason"] = openApiExcludedRoute.Reason,
      };
      if (openApiExcludedRoute.See is not null)
      {
        entryJsonObject["see"] = openApiExcludedRoute.See;
      }

      jsonArray.Add(entryJsonObject);
    }

    return jsonArray;
  }

  private static OpenApiOperation AnonymousOperation
  (
    OpenApiDocument openApiDocument,
    string operationId,
    string summary,
    string description,
    string tag,
    params (string Status, OpenApiResponse Response)[] responses
  )
  {
    OpenApiResponses openApiResponses = new();
    foreach ((string status, OpenApiResponse openApiResponse) in responses)
    {
      openApiResponses.Add(status, openApiResponse);
    }

    return new OpenApiOperation
    {
      OperationId = operationId,
      Summary = summary,
      Description = description,
      Security = [],
      Tags = new HashSet<OpenApiTagReference>
      {
        new(tag, openApiDocument, null),
      },
      Responses = openApiResponses,
    };
  }

  private static OpenApiResponse PlainText(string description)
  {
    return new OpenApiResponse
    {
      Description = description,
      Content = new Dictionary<string, IOpenApiMediaType>
      {
        ["text/plain"] = new OpenApiMediaType
        {
          Schema = new OpenApiSchema
          {
            Type = JsonSchemaType.String,
          },
        },
      },
    };
  }
}
