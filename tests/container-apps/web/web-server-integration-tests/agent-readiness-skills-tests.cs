#region Purpose
// Drift checks for the generated Agent Skills: every route, scope, and surface a served skill names exists on the host.
#endregion

#region Design
// Task 628. The other part of the agent-readiness WebServer_Given_ partial class, so it shares that
// host graph. Each skill the index lists is read over HTTP (text/markdown), so the check runs on
// the served bytes, not on the renderer.
// Paths: every root-relative path in an inline code span or a Markdown link target, after fenced
// blocks are removed (their curl lines use <host> and the C# sample has comments). A path exists
// when (1) a route endpoint's template matches it (TemplateMatcher, constraints ignored, so a
// {AgentHumanLinkId} placeholder matches its parameter), (2) it is the base of an endpoint route
// (/ucp/v1 under /ucp/v1/checkout-sessions), or (3) a GET of it is not 404 (static files under
// MapStaticAssets, the /api tip alias rewrite). Endpoints whose first segment is a catch-all
// are skipped, or every path would match. IngressPaths.WebServerAlivePath is an ingress path that
// forwards to HealthEndpointPaths.Alive, which MapDefaultEndpoints serves and this test host does
// not map (open-api-served-route-coverage-tests checks it).
// Scopes: every code span shaped like word:word must be AgentScopes.IsKnown, the check the token
// handler runs. Every AgentScopes.All entry must appear in timewarp-identity.
// The index and the skill routes must list the same skills the renderer has (AgentSkills.SkillPaths),
// so a skill cannot be served unlisted.
#endregion

namespace AgentReadiness_;

internal partial class WebServer_Given_
{
  private const string SkillsIndexPath = "/.well-known/agent-skills/index.json";

  [GeneratedRegex("```.*?```", RegexOptions.Singleline)]
  private static partial Regex FencedBlock();

  [GeneratedRegex("`([^`\n]+)`")]
  private static partial Regex CodeSpan();

  [GeneratedRegex(@"(?:^|\s)(/[A-Za-z0-9._~\-{}/]*)")]
  private static partial Regex PathToken();

  [GeneratedRegex(@"\]\((/[^)\s]*)\)")]
  private static partial Regex LinkTarget();

  [GeneratedRegex("`([a-z]+:[a-z]+)`")]
  private static partial Regex ScopeSpan();

  public static async Task Agent_Skills_Index_Should_List_Every_Served_Skill()
  {
    IReadOnlyList<string> urls = await SkillUrlsAsync();

    urls.ShouldBe(TimeWarp.Architecture.AgentDiscovery.AgentSkills.SkillPaths, ignoreOrder: true);
  }

  public static async Task Agent_Skills_Should_Name_Only_Routes_And_Scopes_The_Host_Has()
  {
    EndpointDataSource endpointDataSource =
      WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<EndpointDataSource>();
    List<RouteEndpoint> routeEndpoints = [.. endpointDataSource.Endpoints.OfType<RouteEndpoint>().Where(static routeEndpoint => !IsCatchAll(routeEndpoint))];
    List<string> missing = [];
    int checkedPaths = 0;
    HashSet<string> namedScopes = [with(StringComparer.Ordinal)];
    foreach (string url in await SkillUrlsAsync())
    {
      string markdown = await ReadOkAsync(url, "text/markdown");
      string prose = FencedBlock().Replace(markdown, string.Empty);
      foreach (string path in NamedPaths(prose))
      {
        checkedPaths++;
        if (!await PathExistsAsync(routeEndpoints, path))
        {
          missing.Add(url + " names " + path);
        }
      }

      foreach (string scope in NamedScopes(prose))
      {
        namedScopes.Add(scope);
        if (!AgentScopes.IsKnown(scope))
        {
          missing.Add(url + " names unknown scope " + scope);
        }
      }
    }

    checkedPaths.ShouldBeGreaterThan(20);
    missing.ShouldBeEmpty("Served skills name what the host does not have: " + string.Join("; ", missing));
    AgentScopes.All.Where(scope => !namedScopes.Contains(scope)).ShouldBeEmpty("Scopes missing from the timewarp-identity skill");
  }

  private static async Task<IReadOnlyList<string>> SkillUrlsAsync()
  {
    string index = await ReadOkAsync(SkillsIndexPath, "application/json");
    using JsonDocument jsonDocument = JsonDocument.Parse(index);
    return [.. jsonDocument.RootElement.GetProperty("skills").EnumerateArray().Select(static skill => skill.GetProperty("url").GetString()!)];
  }

  private static IEnumerable<string> NamedPaths(string prose)
  {
    HashSet<string> paths = [with(StringComparer.Ordinal)];
    foreach (Match codeMatch in CodeSpan().Matches(prose))
    {
      foreach (Match pathMatch in PathToken().Matches(codeMatch.Groups[1].Value))
      {
        paths.Add(pathMatch.Groups[1].Value);
      }
    }

    foreach (Match linkMatch in LinkTarget().Matches(prose))
    {
      paths.Add(linkMatch.Groups[1].Value);
    }

    return paths;
  }

  private static IEnumerable<string> NamedScopes(string prose) =>
    ScopeSpan().Matches(prose).Select(static match => match.Groups[1].Value).Distinct(StringComparer.Ordinal);

  private static async Task<bool> PathExistsAsync(List<RouteEndpoint> routeEndpoints, string path)
  {
    if (string.Equals(path, IngressPaths.WebServerAlivePath, StringComparison.Ordinal))
    {
      return true;
    }

    string trimmed = path.Length > 1 ? path.TrimEnd('/') : path;
    foreach (RouteEndpoint routeEndpoint in routeEndpoints)
    {
      string rawText = "/" + (routeEndpoint.RoutePattern.RawText ?? string.Empty).TrimStart('/');
      Microsoft.AspNetCore.Routing.Template.TemplateMatcher templateMatcher = new(Microsoft.AspNetCore.Routing.Template.TemplateParser.Parse(rawText.TrimStart('/')), new RouteValueDictionary());
      if (templateMatcher.TryMatch(new PathString(trimmed), new RouteValueDictionary()))
      {
        return true;
      }

      if (trimmed.Length > 1 && rawText.StartsWith(trimmed + "/", StringComparison.OrdinalIgnoreCase))
      {
        return true;
      }
    }

    if (path.Contains('{', StringComparison.Ordinal))
    {
      return false;
    }

    using HttpResponseMessage httpResponseMessage = await SendAsync(path);
    return httpResponseMessage.StatusCode != HttpStatusCode.NotFound;
  }

  private static bool IsCatchAll(RouteEndpoint routeEndpoint)
  {
    IReadOnlyList<Microsoft.AspNetCore.Routing.Patterns.RoutePatternPathSegment> segments = routeEndpoint.RoutePattern.PathSegments;
    return segments.Count > 0
      && segments[0].Parts.Count == 1
      && segments[0].Parts[0] is Microsoft.AspNetCore.Routing.Patterns.RoutePatternParameterPart routePatternParameterPart
      && routePatternParameterPart.IsCatchAll;
  }
}
