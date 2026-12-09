#region Purpose
// Inserts the agent: YAML block into /index.md, including the markdown twin of /.
#endregion

#region Design
// Runs after UseMarkdownContentNegotiation, which rewrites / to /index.md when Accept prefers
// text/markdown, and before UseRouting, so MapStaticAssets does not serve the raw twin. Direct
// GET/HEAD /index.md takes the same path. The bytes come from AgentDiscoveryWebRoot (provider,
// then the physical wwwroot fallback). No resolvable origin, or a missing file, calls next and
// leaves the static file unchanged. Vary names the origin headers here; the negotiation middleware's
// OnStarting still appends Accept when it rewrote /. Link headers registered earlier still run.
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

internal sealed class AgentSearchAdvertisementMiddleware
{
  private readonly RequestDelegate NextRequestDelegate;

  public AgentSearchAdvertisementMiddleware(RequestDelegate nextRequestDelegate)
  {
    NextRequestDelegate = nextRequestDelegate;
  }

  public async Task InvokeAsync
  (
    HttpContext httpContext,
    IWebHostEnvironment webHostEnvironment,
    IOptions<SiteMetadata> siteMetadataOptions
  )
  {
    if (!IsIndexMarkdown(httpContext.Request))
    {
      await NextRequestDelegate(httpContext);
      return;
    }

    string? markdown;
    try
    {
      markdown = AgentDiscoveryWebRoot.ReadText(webHostEnvironment, "index.md");
    }
    catch (IOException)
    {
      await NextRequestDelegate(httpContext);
      return;
    }
    catch (UnauthorizedAccessException)
    {
      await NextRequestDelegate(httpContext);
      return;
    }

    if (markdown is null)
    {
      await NextRequestDelegate(httpContext);
      return;
    }

    Uri? originUri = LinkPreview.ResolveOrigin(siteMetadataOptions.Value, httpContext.Request);
    if (originUri is null)
    {
      await NextRequestDelegate(httpContext);
      return;
    }

    string body = AgentSearchAdvertisement.InsertFrontMatter(markdown, originUri);
    HttpResponse httpResponse = httpContext.Response;
    httpResponse.StatusCode = StatusCodes.Status200OK;
    httpResponse.ContentType = AgentDiscoveryLinks.MarkdownMediaType + "; charset=utf-8";
    httpResponse.Headers.Vary = AgentDiscoveryEndpoints.VaryOriginHeaders;
    if (!HttpMethods.IsHead(httpContext.Request.Method))
    {
      await httpResponse.WriteAsync(body, httpContext.RequestAborted);
    }
  }

  private static bool IsIndexMarkdown(HttpRequest httpRequest)
  {
    if (!HttpMethods.IsGet(httpRequest.Method) && !HttpMethods.IsHead(httpRequest.Method))
    {
      return false;
    }

    return httpRequest.Path == new PathString("/index.md");
  }
}

internal static class AgentSearchAdvertisementExtensions
{
  public static IApplicationBuilder UseAgentSearchAdvertisement(this IApplicationBuilder applicationBuilder) =>
    applicationBuilder.UseMiddleware<AgentSearchAdvertisementMiddleware>();
}
