#region Purpose
// RFC 8288 Link response headers on the home page that point agents at the machine-readable discovery documents.
#endregion

#region Design
// isitagentready linkHeaders check: the home response names the API Catalog (api-catalog),
// the OpenAPI document (service-desc), the llms.txt index (service-doc), and the Agent Skills
// index (describedby). The ARD catalog (ai-catalog) is added too, the same target as the HTML
// <link rel="ai-catalog"> in App.razor. Targets are root-relative: RFC 8288 resolves them against
// the response URL, so a proxied host needs no origin here.
// The middleware runs before UseMarkdownContentNegotiation, which rewrites / to /index.md, so it
// sees the original path and both the HTML and the Accept: text/markdown responses get the
// headers. GET and HEAD only. The values are appended in Response.OnStarting so a later
// middleware that replaces headers before the body cannot drop them.
// The path constants are the single source for the Link values, the API Catalog linkset, the
// ARD entries, and robots.txt, so the documents cannot point at different paths.
// UseAgentDiscoveryLinks: Registers the Link header middleware. Call before
// UseMarkdownContentNegotiation.
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

internal static class AgentDiscoveryLinks
{
  public const string HomePath = "/";
  public const string ApiCatalogPath = "/.well-known/api-catalog";
  public const string AiCatalogPath = "/.well-known/ai-catalog.json";
  public const string RobotsPath = "/robots.txt";
  public const string SitemapPath = "/sitemap.xml";
  public const string OpenApiPath = "/openapi/v1.json";
  public const string ScalarPath = "/scalar/v1";
  public const string LlmsPath = "/llms.txt";
  public const string AuthPath = "/auth.md";
  public const string McpPath = "/mcp";
  public const string McpServerCardPath = WebMcpDiscoveryCatalog.CardPath;
  public const string McpServerCardAliasPath = "/.well-known/mcp.json";
  public const string AgentSkillsIndexPath = "/.well-known/agent-skills/index.json";
  public const string AgentCardPath = "/.well-known/agent-card.json";
  public const string AgentCardAliasPath = "/.well-known/agent.json";
  public const string SearchPath = "/.well-known/search";
  public const string PoppyPath = "/.well-known/poppy.json";
  public const string UcpProfilePath = "/.well-known/ucp";
  public const string UcpRestBasePath = "/ucp/v1";
  public const string AcpDiscoveryPath = "/.well-known/acp.json";
  public const string AcpApiBasePath = "/acp/v1";
  public const string ApiAnchorPath = TimeWarp.Foundation.Configuration.IngressPaths.TipDiscoveryAliasPath;
  public const string HealthPath = TimeWarp.Foundation.Configuration.IngressPaths.WebServerHealthPath;

  public const string LinkHeaderName = "Link";
  public const string OpenApiMediaType = "application/openapi+json";
  public const string MarkdownMediaType = "text/markdown";
  public const string JsonMediaType = "application/json";

  public static IReadOnlyList<string> HomeLinkValues { get; } =
  [
    $"<{ApiCatalogPath}>; rel=\"api-catalog\"",
    $"<{OpenApiPath}>; rel=\"service-desc\"; type=\"{OpenApiMediaType}\"",
    $"<{LlmsPath}>; rel=\"service-doc\"; type=\"{MarkdownMediaType}\"",
    $"<{AgentSkillsIndexPath}>; rel=\"describedby\"; type=\"{JsonMediaType}\"",
    $"<{AiCatalogPath}>; rel=\"ai-catalog\"; type=\"{JsonMediaType}\"",
  ];

  public static bool TryAddHomeLinks(HttpContext httpContext)
  {
    ArgumentNullException.ThrowIfNull(httpContext);
    HttpRequest httpRequest = httpContext.Request;
    if (!HttpMethods.IsGet(httpRequest.Method) && !HttpMethods.IsHead(httpRequest.Method))
    {
      return false;
    }

    if (httpRequest.Path != new PathString(HomePath))
    {
      return false;
    }

    httpContext.Response.OnStarting(static state =>
    {
      var startingHttpContext = (HttpContext)state;
      foreach (string value in HomeLinkValues)
      {
        startingHttpContext.Response.Headers.Append(LinkHeaderName, value);
      }

      return Task.CompletedTask;
    }, httpContext);

    return true;
  }
}

internal sealed class AgentDiscoveryLinksMiddleware
{
  private readonly RequestDelegate NextRequestDelegate;

  public AgentDiscoveryLinksMiddleware(RequestDelegate nextRequestDelegate)
  {
    NextRequestDelegate = nextRequestDelegate;
  }

  public Task InvokeAsync(HttpContext httpContext)
  {
    _ = AgentDiscoveryLinks.TryAddHomeLinks(httpContext);
    return NextRequestDelegate(httpContext);
  }
}

internal static class AgentDiscoveryLinksExtensions
{
  public static IApplicationBuilder UseAgentDiscoveryLinks(this IApplicationBuilder applicationBuilder) =>
    applicationBuilder.UseMiddleware<AgentDiscoveryLinksMiddleware>();
}
