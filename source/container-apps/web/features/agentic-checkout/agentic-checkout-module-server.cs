#region Purpose
// Registers the agentic checkout services and maps the UCP and ACP adapters and their discovery documents.
#endregion

#region Design
// The neutral api/checkout operations are generated FastEndpoints; this module adds what the
// generator cannot: the protocol adapters (snake_case bodies, protocol routes outside api/) and the
// two well-known documents. The store is a singleton (sessions outlive a request); CheckoutService
// and the buyer context are scoped because SettlementFundingService and IPaymentHttpContext are.
// CheckoutBuyerContext authenticates the agent-token scheme on demand: checkout routes are
// anonymous, so the default scheme (the identity session) never reads a bearer for them.
// ReadBodyAsync reads at most MaxBodyBytes + 1 bytes, so a chunked body with no Content-Length
// cannot grow the buffer; a larger body is rejected as malformed.
#endregion

namespace TimeWarp.Architecture.Features.AgenticCheckout;

internal static class AgenticCheckoutModule
{
  internal static void ConfigureServices(IServiceCollection serviceCollection)
  {
    serviceCollection.AddSingleton<ICheckoutSessionStore, InMemoryCheckoutSessionStore>();
    serviceCollection.AddScoped<ICheckoutBuyerContext, CheckoutBuyerContext>();
    serviceCollection.AddScoped<CheckoutService>();
  }

  internal static void Map(IEndpointRouteBuilder endpointRouteBuilder)
  {
    ArgumentNullException.ThrowIfNull(endpointRouteBuilder);
    UcpCheckoutAdapter.Map(endpointRouteBuilder);
    AcpCheckoutAdapter.Map(endpointRouteBuilder);
  }
}

internal sealed class CheckoutBuyerContext : ICheckoutBuyerContext
{
  private readonly IHttpContextAccessor HttpContextAccessor;

  public CheckoutBuyerContext(IHttpContextAccessor httpContextAccessor)
  {
    HttpContextAccessor = httpContextAccessor;
  }

  public async Task<PrincipalId?> GetAgentPrincipalIdAsync(CancellationToken cancellationToken)
  {
    HttpContext? httpContext = HttpContextAccessor.HttpContext;
    if (httpContext is null)
    {
      return null;
    }

    AuthenticateResult authenticateResult = await httpContext.AuthenticateAsync(AgentTokenDefaults.Scheme).ConfigureAwait(false);
    string? principalIdClaim = authenticateResult.Succeeded
      ? authenticateResult.Principal?.FindFirst(IdentitySessionDefaults.PrincipalIdClaimType)?.Value
      : null;
    return Guid.TryParse(principalIdClaim, out Guid guid) && guid != Guid.Empty ? PrincipalId.From(guid) : null;
  }
}

internal static class AgenticCheckoutHttp
{
  public const int MaxBodyBytes = 64 * 1024;

  public static Uri? ResolveOrigin(HttpContext httpContext) =>
    LinkPreview.ResolveOrigin(httpContext.RequestServices.GetRequiredService<IOptions<SiteMetadata>>().Value, httpContext.Request);

  public static string Absolute(Uri originUri, string rootRelativePath) => ApiCatalog.Absolute(originUri, rootRelativePath);

  public static async Task<(JsonObject? Body, bool Malformed)> ReadBodyAsync(HttpRequest httpRequest, CancellationToken cancellationToken)
  {
    if (httpRequest.ContentLength is 0)
    {
      return (null, false);
    }

    if (httpRequest.ContentLength > MaxBodyBytes)
    {
      return (null, true);
    }

    byte[] buffer = new byte[MaxBodyBytes + 1];
    int length = 0;
    int read;
    while (length < buffer.Length
      && (read = await httpRequest.Body.ReadAsync(buffer.AsMemory(length), cancellationToken).ConfigureAwait(false)) > 0)
    {
      length += read;
    }

    if (length == 0)
    {
      return (null, false);
    }

    if (length > MaxBodyBytes)
    {
      return (null, true);
    }

    try
    {
      var jsonNode = JsonNode.Parse(buffer.AsSpan(0, length));
      return jsonNode is JsonObject jsonObject ? (jsonObject, false) : (null, true);
    }
    catch (System.Text.Json.JsonException)
    {
      return (null, true);
    }
  }

  public static List<CheckoutItem> ReadItems(JsonArray? itemsJsonArray)
  {
    List<CheckoutItem> checkoutItems = [];
    if (itemsJsonArray is null)
    {
      return checkoutItems;
    }

    foreach (JsonNode? itemJsonNode in itemsJsonArray)
    {
      if (itemJsonNode is not JsonObject itemJsonObject)
      {
        checkoutItems.Add(new CheckoutItem { OfferId = string.Empty, Quantity = 0 });
        continue;
      }

      JsonNode? idJsonNode = itemJsonObject["item"] is JsonObject nestedItemJsonObject ? nestedItemJsonObject["id"] : itemJsonObject["id"];
      checkoutItems.Add
      (
        new CheckoutItem
        {
          OfferId = ReadString(idJsonNode) ?? string.Empty,
          Quantity = ReadInt(itemJsonObject["quantity"]) ?? 1,
        }
      );
    }

    return checkoutItems;
  }

  public static string? ReadString(JsonNode? jsonNode) =>
    jsonNode is JsonValue jsonValue && jsonValue.TryGetValue(out string? value) ? value : null;

  public static int? ReadInt(JsonNode? jsonNode) =>
    jsonNode is JsonValue jsonValue && jsonValue.TryGetValue(out int value) ? value : null;

  public static string? ErrorCode(SharedProblemDetails sharedProblemDetails) =>
    sharedProblemDetails.Extensions.TryGetValue("error", out object? error) ? error?.ToString() : null;

  public static IResult Json(JsonObject jsonObject, int statusCode = StatusCodes.Status200OK) =>
    Results.Text(jsonObject.ToJsonString(AgentDiscoveryJson.IndentedJsonSerializerOptions), AgentDiscoveryLinks.JsonMediaType, statusCode: statusCode);

  public static IResult NoOrigin() =>
    Results.Text("No public origin could be resolved for this request.", MediaTypeNames.Text.Plain, statusCode: StatusCodes.Status400BadRequest);

  public static IResult ServeDiscovery(HttpContext httpContext, Func<Uri, JsonObject> render)
  {
    Uri? originUri = ResolveOrigin(httpContext);
    if (originUri is null)
    {
      return NoOrigin();
    }

    IHeaderDictionary headerDictionary = httpContext.Response.Headers;
    headerDictionary.Vary = AgentDiscoveryEndpoints.VaryOriginHeaders;
    headerDictionary.AccessControlAllowOrigin = "*";
    return Json(render(originUri));
  }

  public static JsonArray Strings(params string[] values)
  {
    JsonArray jsonArray = [];
    foreach (string value in values)
    {
      jsonArray.Add(value);
    }

    return jsonArray;
  }
}
