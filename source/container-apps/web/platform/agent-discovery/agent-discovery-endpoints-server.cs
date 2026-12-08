#region Purpose
// Maps the generated discovery documents: the API Catalog, the ARD catalog, and robots.txt.
#endregion

#region Design
// Anonymous GETs (AllowAnonymous, so a fallback policy cannot hide them). None is a payment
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
// Each path is in WebServerOpenApiExcludedRoutes: they are discovery documents, not REST operations.
// AgentDiscoveryJson: relaxed escaping so media types read application/openapi+json, not +.
// These are standalone JSON documents, never inlined into HTML, so HTML-safe escaping buys nothing.
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

internal static class AgentDiscoveryEndpoints
{
  public const string VaryOriginHeaders = "Host, X-Forwarded-Host, X-Forwarded-Proto";

  public static void Map(IEndpointRouteBuilder endpointRouteBuilder)
  {
    ArgumentNullException.ThrowIfNull(endpointRouteBuilder);

    endpointRouteBuilder.MapGet
    (
      ApiCatalog.Path,
      (HttpContext httpContext, IOptions<SiteMetadata> siteMetadata) =>
        Serve(httpContext, siteMetadata.Value, ApiCatalog.ContentType, allowAnyOrigin: true, ApiCatalog.Render)
    ).AllowAnonymous();

    endpointRouteBuilder.MapGet
    (
      AiCatalog.Path,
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

    endpointRouteBuilder.MapGet
    (
      RobotsDocument.Path,
      (HttpContext httpContext, IOptions<SiteMetadata> siteMetadata) =>
        Serve(httpContext, siteMetadata.Value, RobotsDocument.ContentType, allowAnyOrigin: false, RobotsDocument.Render)
    ).AllowAnonymous();
  }

  private static IResult Serve
  (
    HttpContext httpContext,
    SiteMetadata siteMetadata,
    string contentType,
    bool allowAnyOrigin,
    Func<Uri, string> render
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
