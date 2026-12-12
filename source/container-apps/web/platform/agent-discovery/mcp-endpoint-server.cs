#region Purpose
// Anonymous Streamable-HTTP MCP server at /mcp: JSON-RPC 2.0 over POST with the three discovery tools.
#endregion

#region Design
// Hand-written, not the ModelContextProtocol SDK: three read-only tools need initialize, ping,
// tools/list, and tools/call, and no package means no new pins or transitive lifts. The follow-on
// that binds [Operation] contracts to MCP can replace this file.
// Streamable HTTP (MCP 2025-03-26 and later), stateless: every POST carries one JSON-RPC message
// and a request gets one application/json response; no Mcp-Session-Id is issued, so DELETE has
// nothing to end. A notification or a client response is 202 with no body. GET is 405 with
// Allow: POST because the server opens no server-to-client SSE stream (the spec allows 405), and
// DELETE is 405 the same way; both are mapped so the Razor fallback cannot answer them with HTML.
// Batches (a JSON array) are rejected: 2025-06-18 removed them.
// Version: initialize echoes a requested version from SupportedProtocolVersions, otherwise answers
// PreferredProtocolVersion (the one the server card names). A later POST whose MCP-Protocol-Version
// header names an unsupported version is 400; a missing header is accepted.
// Errors: unparseable JSON is HTTP 400 with JSON-RPC -32700; a malformed message is 400 with -32600
// and a null id. An unknown method is -32601 and an unknown tool or bad params shape is -32602,
// both HTTP 200 with the request id. A bad tool argument is a tool result with isError (McpToolRunner).
// Never 402: the server charges nothing and holds no payment rail. Anonymous (AllowAnonymous) and
// it reads no identity, so a cookie a browser attaches cannot change an answer. The Accept header is
// not enforced; a client that omits text/event-stream still gets JSON. Bodies over MaxRequestBytes
// are 413. No resolvable public origin is the 400 the other discovery documents use, because tool
// results carry absolute links.
// openApiDocumentName is the host's document name (Program.ApiVersion), the key the
// IOpenApiDocumentProvider for list_api_operations is registered under.
// Every method is a WebServerOpenApiExcludedRoutes row: /mcp is not a REST operation.
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

internal static class McpEndpoint
{
  public const string Path = AgentDiscoveryLinks.McpPath;
  public const string PreferredProtocolVersion = "2025-06-18";
  public const string ProtocolVersionHeaderName = "MCP-Protocol-Version";
  public const string JsonRpcVersion = "2.0";
  public const int MaxRequestBytes = 64 * 1024;
  public const int ParseError = -32700;
  public const int InvalidRequest = -32600;
  public const int MethodNotFound = -32601;
  public const int InvalidParams = -32602;
  public const string MethodNotAllowedText =
    "This MCP server is stateless and opens no SSE stream. POST one JSON-RPC message to " + Path + ".";

  public static IReadOnlyList<string> SupportedProtocolVersions { get; } = ["2025-11-25", PreferredProtocolVersion, "2025-03-26"];

  private static readonly string[] GetAndDelete = [HttpMethods.Get, HttpMethods.Delete];

  private static readonly JsonSerializerOptions CompactJsonSerializerOptions = new()
  {
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
  };

  public static void Map(IEndpointRouteBuilder endpointRouteBuilder, string openApiDocumentName)
  {
    ArgumentNullException.ThrowIfNull(endpointRouteBuilder);
    ArgumentException.ThrowIfNullOrWhiteSpace(openApiDocumentName);

    endpointRouteBuilder.MapPost
    (
      Path,
      (
        HttpContext httpContext,
        IOptions<SiteMetadata> siteMetadataOptions,
        IOptions<BrandOptions> brandOptions,
        IWebHostEnvironment webHostEnvironment,
        IAgentSiteSearchService agentSiteSearchService
      ) => HandleAsync(httpContext, siteMetadataOptions.Value, brandOptions.Value, webHostEnvironment, agentSiteSearchService, openApiDocumentName)
    ).AllowAnonymous();

    endpointRouteBuilder.MapMethods
    (
      Path,
      GetAndDelete,
      (HttpContext httpContext) =>
      {
        httpContext.Response.Headers.Allow = HttpMethods.Post;
        return Results.Text(MethodNotAllowedText, MediaTypeNames.Text.Plain, statusCode: StatusCodes.Status405MethodNotAllowed);
      }
    ).AllowAnonymous();
  }

  private static async Task<IResult> HandleAsync
  (
    HttpContext httpContext,
    SiteMetadata siteMetadata,
    BrandOptions brandOptions,
    IWebHostEnvironment webHostEnvironment,
    IAgentSiteSearchService agentSiteSearchService,
    string openApiDocumentName
  )
  {
    httpContext.Response.Headers.CacheControl = "no-store";

    string? headerVersion = httpContext.Request.Headers[ProtocolVersionHeaderName].FirstOrDefault();
    if (!string.IsNullOrEmpty(headerVersion) && !SupportedProtocolVersions.Contains(headerVersion, StringComparer.Ordinal))
    {
      return ErrorResult(null, InvalidRequest, $"Unsupported {ProtocolVersionHeaderName}: {headerVersion}.", StatusCodes.Status400BadRequest);
    }

    Uri? originUri = LinkPreview.ResolveOrigin(siteMetadata, httpContext.Request);
    if (originUri is null)
    {
      return Results.Text("No public origin could be resolved for this request.", MediaTypeNames.Text.Plain, statusCode: StatusCodes.Status400BadRequest);
    }

    byte[]? body = await ReadBodyAsync(httpContext.Request, httpContext.RequestAborted);
    if (body is null)
    {
      return ErrorResult(null, InvalidRequest, "Request body is too large.", StatusCodes.Status413PayloadTooLarge);
    }

    JsonNode? messageJsonNode;
    try
    {
      messageJsonNode = JsonNode.Parse(body);
    }
    catch (JsonException)
    {
      return ErrorResult(null, ParseError, "Parse error: the body is not JSON.", StatusCodes.Status400BadRequest);
    }

    if (messageJsonNode is JsonArray)
    {
      return ErrorResult(null, InvalidRequest, "Batch requests are not supported. Send one JSON-RPC message per POST.", StatusCodes.Status400BadRequest);
    }

    if (messageJsonNode is not JsonObject messageJsonObject || !IsJsonRpc(messageJsonObject))
    {
      return ErrorResult(null, InvalidRequest, "Invalid request: expected a JSON-RPC 2.0 object.", StatusCodes.Status400BadRequest);
    }

    string? method = StringValue(messageJsonObject["method"]);
    bool hasId = messageJsonObject.TryGetPropertyValue("id", out JsonNode? idJsonNode);
    if (method is null)
    {
      return messageJsonObject.ContainsKey("result") || messageJsonObject.ContainsKey("error")
        ? Results.StatusCode(StatusCodes.Status202Accepted)
        : ErrorResult(null, InvalidRequest, "Invalid request: method is required.", StatusCodes.Status400BadRequest);
    }

    if (!hasId)
    {
      return Results.StatusCode(StatusCodes.Status202Accepted);
    }

    if (idJsonNode is not JsonValue idJsonValue || (!idJsonValue.TryGetValue(out string? _) && !idJsonValue.TryGetValue(out double _)))
    {
      return ErrorResult(null, InvalidRequest, "Invalid request: id must be a string or a number.", StatusCodes.Status400BadRequest);
    }

    JsonNode? paramsJsonNode = messageJsonObject["params"];
    var mcpServerInfo = McpServerInfo.From(brandOptions.ProductName);
    switch (method)
    {
      case "initialize":
        return ResultResult(idJsonValue, Initialize(paramsJsonNode, mcpServerInfo));
      case "ping":
        return ResultResult(idJsonValue, []);
      case "tools/list":
        return ResultResult(idJsonValue, new JsonObject { ["tools"] = McpTools.ToJsonArray() });
      case "tools/call":
        McpToolRunner mcpToolRunner = new
        (
          originUri,
          openApiDocumentName,
          webHostEnvironment,
          httpContext.RequestServices,
          agentSiteSearchService
        );
        return await CallToolAsync(idJsonValue, paramsJsonNode, mcpToolRunner, httpContext.RequestAborted);
      default:
        return ErrorResult(idJsonValue, MethodNotFound, $"Method not found: {method}.", StatusCodes.Status200OK);
    }
  }

  private static JsonObject Initialize(JsonNode? paramsJsonNode, McpServerInfo mcpServerInfo)
  {
    string? requested = StringValue(paramsJsonNode?["protocolVersion"]);
    string negotiated = requested is not null && SupportedProtocolVersions.Contains(requested, StringComparer.Ordinal)
      ? requested
      : PreferredProtocolVersion;

    return new JsonObject
    {
      ["protocolVersion"] = negotiated,
      ["capabilities"] = new JsonObject
      {
        ["tools"] = new JsonObject { ["listChanged"] = false },
      },
      ["serverInfo"] = mcpServerInfo.ToJsonObject(),
      ["instructions"] =
        $"Read-only discovery tools for {mcpServerInfo.Title}. Call {McpTools.SiteOverviewName} first, "
        + $"{McpTools.ListApiOperationsName} to find REST operations, {McpTools.SearchSiteName} to find pages and docs, "
        + $"and {McpTools.AgentAuthenticationName} for the agent-key ceremony. "
        + $"Sign-in and paid calls use the REST API ({AgentDiscoveryLinks.AuthPath}); this server never answers HTTP 402.",
    };
  }

  private static async Task<IResult> CallToolAsync
  (
    JsonValue idJsonValue,
    JsonNode? paramsJsonNode,
    McpToolRunner mcpToolRunner,
    CancellationToken cancellationToken
  )
  {
    if (paramsJsonNode is not JsonObject paramsJsonObject || StringValue(paramsJsonObject["name"]) is not string name)
    {
      return ErrorResult(idJsonValue, InvalidParams, "Invalid params: tools/call needs a string name.", StatusCodes.Status200OK);
    }

    McpTool? mcpTool = McpTools.Find(name);
    if (mcpTool is null)
    {
      return ErrorResult(idJsonValue, InvalidParams, $"Unknown tool: {name}.", StatusCodes.Status200OK);
    }

    JsonNode? argumentsJsonNode = paramsJsonObject["arguments"];
    JsonObject argumentsJsonObject;
    if (argumentsJsonNode is null)
    {
      argumentsJsonObject = [];
    }
    else if (argumentsJsonNode is JsonObject suppliedJsonObject)
    {
      argumentsJsonObject = suppliedJsonObject;
    }
    else
    {
      return ErrorResult(idJsonValue, InvalidParams, "Invalid params: arguments must be an object.", StatusCodes.Status200OK);
    }

    McpToolResult mcpToolResult = await mcpToolRunner.RunAsync(mcpTool, argumentsJsonObject, cancellationToken);
    JsonObject resultJsonObject = new()
    {
      ["content"] = new JsonArray
      (
        new JsonObject
        {
          ["type"] = "text",
          ["text"] = mcpToolResult.Text,
        }
      ),
      ["isError"] = mcpToolResult.IsError,
    };
    if (mcpToolResult.StructuredContentJsonObject is not null)
    {
      resultJsonObject["structuredContent"] = mcpToolResult.StructuredContentJsonObject;
    }

    return ResultResult(idJsonValue, resultJsonObject);
  }

  private static async Task<byte[]?> ReadBodyAsync(HttpRequest httpRequest, CancellationToken cancellationToken)
  {
    if (httpRequest.ContentLength > MaxRequestBytes)
    {
      return null;
    }

    await using MemoryStream memoryStream = new();
    byte[] buffer = new byte[8192];
    int read;
    while ((read = await httpRequest.Body.ReadAsync(buffer, cancellationToken)) > 0)
    {
      if (memoryStream.Length + read > MaxRequestBytes)
      {
        return null;
      }

      await memoryStream.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
    }

    return memoryStream.ToArray();
  }

  private static bool IsJsonRpc(JsonObject messageJsonObject) =>
    string.Equals(StringValue(messageJsonObject["jsonrpc"]), JsonRpcVersion, StringComparison.Ordinal);

  private static string? StringValue(JsonNode? jsonNode) =>
    jsonNode is JsonValue jsonValue && jsonValue.TryGetValue(out string? text) ? text : null;

  private static IResult ResultResult(JsonValue idJsonValue, JsonObject resultJsonObject) =>
    Json
    (
      new JsonObject
      {
        ["jsonrpc"] = JsonRpcVersion,
        ["id"] = idJsonValue.DeepClone(),
        ["result"] = resultJsonObject,
      },
      StatusCodes.Status200OK
    );

  private static IResult ErrorResult(JsonValue? idJsonValue, int code, string message, int statusCode) =>
    Json
    (
      new JsonObject
      {
        ["jsonrpc"] = JsonRpcVersion,
        ["id"] = idJsonValue?.DeepClone(),
        ["error"] = new JsonObject
        {
          ["code"] = code,
          ["message"] = message,
        },
      },
      statusCode
    );

  private static IResult Json(JsonObject messageJsonObject, int statusCode) =>
    Results.Text
    (
      messageJsonObject.ToJsonString(CompactJsonSerializerOptions),
      AgentDiscoveryLinks.JsonMediaType,
      Encoding.UTF8,
      statusCode
    );
}
