#region Purpose
// Serves pre-authored markdown twins when Accept prefers text/markdown (agent-ready content negotiation).
#endregion

#region Design
// isitagentready / Cloudflare "Markdown for Agents" pattern without edge conversion: key HTML
// routes have static wwwroot twins (e.g. / → /index.md). This middleware rewrites the request
// path to the twin **before** UseRouting so MapStaticAssets matches the .md file and emits
// Content-Type: text/markdown. Browsers send Accept: text/html (no text/markdown) and fall
// through to Blazor unchanged — SPA hosting is untouched.
// Prefer markdown when text/markdown is present with q>0 and its quality is >= text/html's
// (html absent ⇒ 0). That covers Accept: text/markdown and Accept: text/markdown, text/html;
// browsers never list text/markdown so they always get HTML.
// Twin map is explicit (not "append .md") so parameterized SPA routes never invent missing
// files. Missing twin ⇒ next() with original path. GET/HEAD only.
// Vary: Accept is appended on negotiated responses so shared caches store HTML and markdown
// variants separately. Content lives under web-spa/wwwroot (SWA); middleware only rewrites.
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

    foreach (MediaTypeHeaderValue mediaType in accept)
    {
      if (!mediaType.MediaType.HasValue)
      {
        continue;
      }

      if (mediaType.MediaType.Equals("text/markdown", StringComparison.OrdinalIgnoreCase))
      {
        markdownQuality = mediaType.Quality ?? 1.0;
      }
      else if (mediaType.MediaType.Equals("text/html", StringComparison.OrdinalIgnoreCase))
      {
        htmlQuality = mediaType.Quality ?? 1.0;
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

  public static bool TryRewriteToTwin(HttpContext context)
  {
    HttpRequest request = context.Request;
    if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method))
    {
      return false;
    }

    if (!TwinPaths.TryGetValue(request.Path, out PathString twinPath))
    {
      return false;
    }

    IList<MediaTypeHeaderValue>? accept = request.GetTypedHeaders().Accept;
    if (!PrefersMarkdown(accept))
    {
      return false;
    }

    request.Path = twinPath;
    context.Response.OnStarting(static state =>
    {
      var httpContext = (HttpContext)state;
      AppendVaryAccept(httpContext.Response.Headers);
      return Task.CompletedTask;
    }, context);

    return true;
  }

  private static void AppendVaryAccept(IHeaderDictionary headers)
  {
    if (headers.Vary.Count == 0)
    {
      headers.Vary = "Accept";
      return;
    }

    StringValues existing = headers.Vary;
    foreach (string? value in existing)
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

    headers.Append(HeaderNames.Vary, "Accept");
  }
}

internal sealed class MarkdownContentNegotiationMiddleware
{
  private readonly RequestDelegate Next;

  public MarkdownContentNegotiationMiddleware(RequestDelegate next)
  {
    Next = next;
  }

  public Task InvokeAsync(HttpContext context)
  {
    _ = MarkdownContentNegotiation.TryRewriteToTwin(context);
    return Next(context);
  }
}

internal static class MarkdownContentNegotiationExtensions
{
  public static IApplicationBuilder UseMarkdownContentNegotiation(this IApplicationBuilder app) =>
    app.UseMiddleware<MarkdownContentNegotiationMiddleware>();
}
