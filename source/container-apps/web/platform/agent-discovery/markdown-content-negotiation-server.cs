#region Purpose
// Serves pre-authored markdown twins when Accept prefers text/markdown (agent-ready content negotiation).
#endregion

#region Design
// isitagentready / Cloudflare "Markdown for Agents" pattern without edge conversion: key HTML
// routes have static wwwroot twins (e.g. / → /index.md). This middleware rewrites the request
// path to the twin **before** UseRouting. UseAgentSearchAdvertisement (task 575-003) runs next and
// serves every GET/HEAD /index.md with the agent: front matter inserted, as text/markdown;
// MapStaticAssets serves the .md file only as the fallback (no resolvable origin, or the
// advertisement cannot read the file). Browsers send Accept: text/html (no text/markdown) and fall
// through to Blazor unchanged — SPA hosting is untouched.
// Prefer markdown when text/markdown is present with q>0 and its quality is >= text/html's
// (html absent ⇒ 0). That covers Accept: text/markdown and Accept: text/markdown, text/html;
// browsers never list text/markdown so they always get HTML.
// Twin map is explicit (not "append .md") so parameterized SPA routes never invent missing
// files. Missing twin ⇒ next() with original path. GET/HEAD only.
// Vary: Accept is appended on negotiated responses so shared caches store HTML and markdown
// variants separately. Content lives under web-spa/wwwroot (SWA); this middleware only rewrites the
// path, and UseAgentSearchAdvertisement or MapStaticAssets writes the body.
// UseMarkdownContentNegotiation: Registers markdown twin negotiation. Call **before** UseRouting so
// the twin path is what endpoint matching sees.
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

using HeaderNames = Microsoft.Net.Http.Headers.HeaderNames;
using MediaTypeHeaderValue = Microsoft.Net.Http.Headers.MediaTypeHeaderValue;

internal static class MarkdownContentNegotiation
{
  public static IReadOnlyDictionary<PathString, PathString> TwinPaths { get; } =
    new Dictionary<PathString, PathString>
    {
      [new PathString("/")] = new PathString("/index.md"),
    };

  public static bool PrefersMarkdown(IList<MediaTypeHeaderValue>? accept)
  {
    if (accept is null || accept.Count == 0)
    {
      return false;
    }

    double? markdownQuality = null;
    double? htmlQuality = null;

    foreach (MediaTypeHeaderValue mediaTypeHeaderValue in accept)
    {
      if (!mediaTypeHeaderValue.MediaType.HasValue)
      {
        continue;
      }

      if (mediaTypeHeaderValue.MediaType.Equals("text/markdown", StringComparison.OrdinalIgnoreCase))
      {
        markdownQuality = mediaTypeHeaderValue.Quality ?? 1.0;
      }
      else if (mediaTypeHeaderValue.MediaType.Equals("text/html", StringComparison.OrdinalIgnoreCase))
      {
        htmlQuality = mediaTypeHeaderValue.Quality ?? 1.0;
      }
    }

    if (markdownQuality is null || markdownQuality.Value <= 0)
    {
      return false;
    }

    double html = htmlQuality ?? 0;
    return markdownQuality.Value >= html;
  }

  public static bool PrefersMarkdown(string? acceptHeader)
  {
    if (string.IsNullOrWhiteSpace(acceptHeader))
    {
      return false;
    }

    if (!MediaTypeHeaderValue.TryParseList(new[] { acceptHeader }, out IList<MediaTypeHeaderValue>? parsed))
    {
      return false;
    }

    return PrefersMarkdown(parsed);
  }

  public static bool TryRewriteToTwin(HttpContext contextHttpContext)
  {
    HttpRequest httpRequest = contextHttpContext.Request;
    if (!HttpMethods.IsGet(httpRequest.Method) && !HttpMethods.IsHead(httpRequest.Method))
    {
      return false;
    }

    if (!TwinPaths.TryGetValue(httpRequest.Path, out PathString twinPathString))
    {
      return false;
    }

    IList<MediaTypeHeaderValue>? accept = httpRequest.GetTypedHeaders().Accept;
    if (!PrefersMarkdown(accept))
    {
      return false;
    }

    httpRequest.Path = twinPathString;
    contextHttpContext.Response.OnStarting(static state =>
    {
      var httpContext = (HttpContext)state;
      AppendVaryAccept(httpContext.Response.Headers);
      return Task.CompletedTask;
    }, contextHttpContext);

    return true;
  }

  private static void AppendVaryAccept(IHeaderDictionary headerDictionary)
  {
    if (headerDictionary.Vary.Count == 0)
    {
      headerDictionary.Vary = "Accept";
      return;
    }

    StringValues existingStringValues = headerDictionary.Vary;
    foreach (string? value in existingStringValues)
    {
      if (value is null)
      {
        continue;
      }

      foreach (string token in value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
      {
        if (token.Equals("Accept", StringComparison.OrdinalIgnoreCase))
        {
          return;
        }
      }
    }

    headerDictionary.Append(HeaderNames.Vary, "Accept");
  }
}

internal sealed class MarkdownContentNegotiationMiddleware
{
  private readonly RequestDelegate NextRequestDelegate;

  public MarkdownContentNegotiationMiddleware(RequestDelegate nextRequestDelegate)
  {
    NextRequestDelegate = nextRequestDelegate;
  }

  public Task InvokeAsync(HttpContext httpContext)
  {
    _ = MarkdownContentNegotiation.TryRewriteToTwin(httpContext);
    return NextRequestDelegate(httpContext);
  }
}

internal static class MarkdownContentNegotiationExtensions
{
  public static IApplicationBuilder UseMarkdownContentNegotiation(this IApplicationBuilder applicationBuilder) =>
    applicationBuilder.UseMiddleware<MarkdownContentNegotiationMiddleware>();
}
