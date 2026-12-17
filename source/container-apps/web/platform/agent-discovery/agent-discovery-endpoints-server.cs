#region Purpose
// Maps the generated discovery documents: the API Catalog, the ARD catalog, robots.txt, poppy.json, the MCP card, and the Agent Skills.
#endregion

#region Design
// Anonymous GET and HEAD (AllowAnonymous, so a fallback policy cannot hide them). HEAD is mapped
// because RFC 9727 section 2 requires the API Catalog to answer HEAD with a Link header naming
// itself (rel="api-catalog"), and robots.txt answered HEAD as a static file before it was
// generated; Kestrel drops the body on HEAD, so one handler serves both. None is a payment
// route, so none can answer 402. Each resolves the public origin the same way the canonical and
// Open Graph tags do (LinkPreview.ResolveOrigin: SiteMetadata.BaseUrl when set, else the first
// X-Forwarded-Proto and X-Forwarded-Host, else the request scheme and host, plus PathBase), so
// absolute URLs never name a fixed deployment host. No resolvable origin (no Host, a malformed
// forwarded host) is 400: these documents are only useful with absolute URLs.
// The ARD catalog sends Access-Control-Allow-Origin: * (the scanner requires it so a browser
// agent on another origin can read it); the API Catalog sends it too for the same reader. Both
// are public, credential-free documents.
// Vary names the headers the origin comes from, so a shared cache does not serve one host's
// absolute URLs to another.
// The API Catalog response (GET and HEAD) carries Link: </.well-known/api-catalog>; rel="api-catalog".
// Each path and method is in WebServerOpenApiExcludedRoutes: they are discovery documents, not REST operations.
// poppy.json is Personal Agent Protocol v0.1 website-only (empty web, no auth). Its domain is the
// host of the public origin (the configured SiteMetadata base URL, else the request host) with one
// leading www. removed, and its name comes from BrandOptions. It does not send
// Access-Control-Allow-Origin.
// Search is mapped beside these (AgentSearchEndpoint) and is not a payment route. The MCP server
// card is mapped here too (McpServerCard); the /mcp server itself is McpEndpoint, mapped by Program
// with the OpenAPI document name. The Agent Skills index and its skills are mapped here too
// (AgentSkills, task 628).
// AgentDiscoveryJson: relaxed escaping so media types read application/openapi+json, not +.
// These are standalone JSON documents, never inlined into HTML, so HTML-safe escaping buys nothing.
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

internal static class AgentDiscoveryEndpoints
{
  public const string VaryOriginHeaders = "Host, X-Forwarded-Host, X-Forwarded-Proto";
  public const string ApiCatalogLinkValue = $"<{ApiCatalog.Path}>; rel=\"api-catalog\"";

  private static readonly string[] GetAndHead = [HttpMethods.Get, HttpMethods.Head];

  public static void Map(IEndpointRouteBuilder endpointRouteBuilder)
  {
    ArgumentNullException.ThrowIfNull(endpointRouteBuilder);

    endpointRouteBuilder.MapMethods
    (
      ApiCatalog.Path,
      GetAndHead,
      (HttpContext httpContext, IOptions<SiteMetadata> siteMetadata) =>
        Serve(httpContext, siteMetadata.Value, ApiCatalog.ContentType, allowAnyOrigin: true, ApiCatalog.Render, ApiCatalogLinkValue)
    ).AllowAnonymous();

    endpointRouteBuilder.MapMethods
    (
      AiCatalog.Path,
      GetAndHead,
      (HttpContext httpContext, IOptions<SiteMetadata> siteMetadata, IOptions<BrandOptions> brandOptions) =>
        Serve
        (
          httpContext,
          siteMetadata.Value,
          AgentDiscoveryLinks.JsonMediaType,
          allowAnyOrigin: true,
          originUri => AiCatalog.Render(originUri, brandOptions.Value.ProductName)
        )
    ).AllowAnonymous();

    endpointRouteBuilder.MapMethods
    (
      RobotsDocument.Path,
      GetAndHead,
      (HttpContext httpContext, IOptions<SiteMetadata> siteMetadata) =>
        Serve(httpContext, siteMetadata.Value, RobotsDocument.ContentType, allowAnyOrigin: false, RobotsDocument.Render)
    ).AllowAnonymous();

    endpointRouteBuilder.MapMethods
    (
      AgentDiscoveryLinks.PoppyPath,
      GetAndHead,
      (HttpContext httpContext, IOptions<SiteMetadata> siteMetadata, IOptions<BrandOptions> brandOptions) =>
        ServePoppy(httpContext, siteMetadata.Value, brandOptions.Value)
    ).AllowAnonymous();

    AgentSearchEndpoint.Map(endpointRouteBuilder);
    McpServerCard.Map(endpointRouteBuilder);
    AgentSkills.Map(endpointRouteBuilder);
  }

  private static IResult ServePoppy(HttpContext httpContext, SiteMetadata siteMetadata, BrandOptions brandOptions)
  {
    Uri? originUri = LinkPreview.ResolveOrigin(siteMetadata, httpContext.Request);
    if (originUri is null)
    {
      return Results.Text("No public origin could be resolved for this request.", MediaTypeNames.Text.Plain, statusCode: StatusCodes.Status400BadRequest);
    }

    httpContext.Response.Headers.Vary = VaryOriginHeaders;
    return Results.Text
    (
      PoppyManifest.Render(brandOptions.ProductName, originUri.IdnHost),
      AgentDiscoveryLinks.JsonMediaType
    );
  }

  private static IResult Serve
  (
    HttpContext httpContext,
    SiteMetadata siteMetadata,
    string contentType,
    bool allowAnyOrigin,
    Func<Uri, string> render,
    string? linkValue = null
  )
  {
    Uri? originUri = LinkPreview.ResolveOrigin(siteMetadata, httpContext.Request);
    if (originUri is null)
    {
      return Results.Text("No public origin could be resolved for this request.", MediaTypeNames.Text.Plain, statusCode: StatusCodes.Status400BadRequest);
    }

    IHeaderDictionary headerDictionary = httpContext.Response.Headers;
    headerDictionary.Vary = VaryOriginHeaders;
    if (allowAnyOrigin)
    {
      headerDictionary.AccessControlAllowOrigin = "*";
    }

    if (linkValue is not null)
    {
      headerDictionary.Append(AgentDiscoveryLinks.LinkHeaderName, linkValue);
    }

    return Results.Text(render(originUri), contentType);
  }
}

internal static class AgentDiscoveryJson
{
  public static System.Text.Json.JsonSerializerOptions IndentedJsonSerializerOptions { get; } = new()
  {
    WriteIndented = true,
    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
  };
}
