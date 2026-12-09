#region Purpose
// Anonymous GET and HEAD /.well-known/search for the Search for Agents Markdown API.
#endregion

#region Design
// Never 402. A missing or empty q, or a q longer than 500 characters, is text/plain 400. No
// resolvable origin is the same 400 the other discovery documents use, because canonical links
// need it. An unavailable corpus is text/plain 503 with Retry-After: 30, and that failure is not
// cached by the corpus. A query that matches nothing is still 200. Success is text/markdown with
// charset utf-8, Accept-Query, and X-Robots-Tag: noindex. GET and HEAD only, so the OpenAPI
// exclusion rows stay the DiscoveryDocument pair. The body is AgentSiteSearch.Render.
#endregion

namespace TimeWarp.Architecture.AgentDiscovery;

internal static class AgentSearchEndpoint
{
  public const int MaxQueryLength = 500;
  public const string RetryAfterSeconds = "30";
  public const string MissingQueryText = "Query parameter q is required.";
  public const string QueryTooLongText = "Query is too long.";
  public const string UnavailableText = "The search index is not available.";

  private static readonly string[] GetAndHead = [HttpMethods.Get, HttpMethods.Head];

  public static void Map(IEndpointRouteBuilder endpointRouteBuilder)
  {
    ArgumentNullException.ThrowIfNull(endpointRouteBuilder);
    endpointRouteBuilder.MapMethods(AgentDiscoveryLinks.SearchPath, GetAndHead, Handle).AllowAnonymous();
  }

  private static async Task<IResult> Handle
  (
    HttpContext httpContext,
    IOptions<SiteMetadata> siteMetadataOptions,
    IAgentSiteSearchService agentSiteSearchService
  )
  {
    string? query = httpContext.Request.Query["q"].FirstOrDefault();
    if (string.IsNullOrWhiteSpace(query))
    {
      return Plain(MissingQueryText, StatusCodes.Status400BadRequest);
    }

    string trimmed = query.Trim();
    if (trimmed.Length > MaxQueryLength)
    {
      return Plain(QueryTooLongText, StatusCodes.Status400BadRequest);
    }

    Uri? originUri = LinkPreview.ResolveOrigin(siteMetadataOptions.Value, httpContext.Request);
    if (originUri is null)
    {
      return Plain("No public origin could be resolved for this request.", StatusCodes.Status400BadRequest);
    }

    AgentSiteSearchAnswer agentSiteSearchAnswer = await agentSiteSearchService.SearchAsync(trimmed, httpContext.RequestAborted);
    IHeaderDictionary headerDictionary = httpContext.Response.Headers;
    headerDictionary.Vary = AgentDiscoveryEndpoints.VaryOriginHeaders;
    headerDictionary.Append("X-Robots-Tag", "noindex");
    if (!agentSiteSearchAnswer.Available)
    {
      headerDictionary.RetryAfter = RetryAfterSeconds;
      return Plain(UnavailableText, StatusCodes.Status503ServiceUnavailable);
    }

    headerDictionary.Append("Accept-Query", AgentSearchAdvertisement.AcceptQuery);
    string markdown = AgentSiteSearch.Render(trimmed, agentSiteSearchAnswer.Hits, originUri);
    return Results.Text(markdown, AgentDiscoveryLinks.MarkdownMediaType, Encoding.UTF8);
  }

  private static IResult Plain(string text, int statusCode) =>
    Results.Text(text, MediaTypeNames.Text.Plain, statusCode: statusCode);
}
