#region Purpose
// Every route the real web-server host serves is an OpenAPI operation or an x-timewarp-excluded-routes entry.
#endregion

#region Design
// WebServer_Given_ boots the real web-server host and walks its endpoint data
// source: a served route that is not an operation must be in x-timewarp-excluded-routes, unless
// it is in a family the document description names as unlisted (OpenApiDiscoveryCoverage
// UnlistedFamilies: Razor pages, static assets, Blazor framework routes, the document and Scalar,
// Development-only routes). The match is per method: an endpoint that declares methods needs each
// one listed (the dictation path is GET and CONNECT); one with no method metadata (SignalR
// connections) needs its path listed. The test host does not run Program.Main, so the walk also
// maps MapDefaultEndpoints, the call Program.Main makes, on a Production host and checks those
// routes (/alive) against the real document. Its own file because it boots its own host graph.
#endregion

namespace OpenApiDiscoveryCoverage_;

[TestTag("OpenApi")]
internal class WebServer_Given_
{
  private static readonly string[] UnlistedPrefixes =
  [
    "/_blazor",
    "/_framework",
    "/openapi/",
    "/scalar",
  ];

  private static readonly string[] DevelopmentOnlyPaths =
  [
    HealthEndpointPaths.Health,
    TimeWarp.State.DevTools.Export.TimeWarpStateDevToolsClientConfigEndpoint.Path,
  ];

  private static readonly string[] OperationKeys =
  [
    "get",
    "put",
    "post",
    "delete",
    "options",
    "head",
    "patch",
    "trace",
    "query",
  ];

  private static HostGraph? HostGraph;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<WebServer_Given_>();

  public static async Task SetupOnce()
  {
#if(api)
    HostGraph = await HostGraphFactory.CreateWebWithApiAsync();
#else
    HostGraph = await HostGraphFactory.CreateWebAsync();
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  public static async Task Every_Served_Route_Should_Be_An_Operation_Or_Listed()
  {
    WebTestServerApplication webTestServerApplication = HostGraph!.WebTestServerApplication!;
    Coverage coverage = await CoverageAsync(webTestServerApplication);
    EndpointDataSource endpointDataSource = webTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<EndpointDataSource>();

    List<string> unlisted = Unlisted(endpointDataSource.Endpoints, coverage, out int checkedRoutes);

    checkedRoutes.ShouldBeGreaterThan(0);
    unlisted.ShouldBeEmpty
    (
      "Served but neither an operation nor in x-timewarp-excluded-routes: " + string.Join("; ", unlisted)
    );
  }

  public static async Task Default_Endpoints_Should_Be_Listed()
  {
    Coverage coverage = await CoverageAsync(HostGraph!.WebTestServerApplication!);
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder
    (
      new WebApplicationOptions
      {
        EnvironmentName = Environments.Production,
      }
    );
    webApplicationBuilder.Services.AddHealthChecks();
    await using WebApplication webApplication = webApplicationBuilder.Build();
    webApplication.MapDefaultEndpoints();
    Microsoft.AspNetCore.Http.Endpoint[] endpoints = [.. ((IEndpointRouteBuilder)webApplication).DataSources.SelectMany(static source => source.Endpoints)];

    List<string> unlisted = Unlisted(endpoints, coverage, out int checkedRoutes);

    checkedRoutes.ShouldBeGreaterThan(0);
    coverage.Methods.ShouldContain("GET " + HealthEndpointPaths.Alive);
    unlisted.ShouldBeEmpty
    (
      "MapDefaultEndpoints serves but the document does not list: " + string.Join("; ", unlisted)
    );
  }

  public static async Task Dictation_Should_List_Every_Mapped_Method()
  {
    Coverage coverage = await CoverageAsync(HostGraph!.WebTestServerApplication!);
    const string path = TimeWarp.Architecture.Features.AgentChats.TranscribeAgentAudio.StreamPath;

    coverage.Methods.ShouldContain("GET " + path);
    coverage.Methods.ShouldContain("CONNECT " + path);
  }

  private static List<string> Unlisted(IEnumerable<Microsoft.AspNetCore.Http.Endpoint> endpoints, Coverage coverage, out int checkedRoutes)
  {
    List<string> unlisted = [];
    checkedRoutes = 0;
    foreach (RouteEndpoint routeEndpoint in endpoints.OfType<RouteEndpoint>())
    {
      string path = Normalize(routeEndpoint.RoutePattern.RawText ?? string.Empty);
      if (IsUnlistedFamily(routeEndpoint, path))
      {
        continue;
      }

      checkedRoutes++;
      IReadOnlyList<string> methods = routeEndpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? [];
      if (methods.Count == 0)
      {
        if (!coverage.Paths.Contains(path))
        {
          unlisted.Add(path + " (" + routeEndpoint.DisplayName + ")");
        }

        continue;
      }

      foreach (string method in methods)
      {
        if (!coverage.Methods.Contains(method + " " + path))
        {
          unlisted.Add(method + " " + path + " (" + routeEndpoint.DisplayName + ")");
        }
      }
    }

    return unlisted;
  }

  private static async Task<Coverage> CoverageAsync(WebTestServerApplication webTestServerApplication)
  {
    using HttpResponseMessage httpResponseMessage = await webTestServerApplication.HttpClient.GetAsync("/openapi/v1.json");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    using JsonDocument jsonDocument = JsonDocument.Parse(await httpResponseMessage.Content.ReadAsStringAsync());
    JsonElement root = jsonDocument.RootElement;

    Coverage coverage = new
    (
      new HashSet<string>(StringComparer.OrdinalIgnoreCase),
      new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    );
    foreach (JsonProperty pathJsonProperty in root.GetProperty("paths").EnumerateObject())
    {
      coverage.Paths.Add(pathJsonProperty.Name);
      foreach (JsonProperty operationJsonProperty in pathJsonProperty.Value.EnumerateObject())
      {
        if (OperationKeys.Contains(operationJsonProperty.Name, StringComparer.Ordinal))
        {
          coverage.Methods.Add(operationJsonProperty.Name + " " + pathJsonProperty.Name);
        }
      }
    }

    foreach (JsonElement entry in root.GetProperty("x-timewarp-excluded-routes").EnumerateArray())
    {
      string path = entry.GetProperty("path").GetString()!;
      coverage.Paths.Add(path);
      coverage.Methods.Add(entry.GetProperty("method").GetString() + " " + path);
    }

    return coverage;
  }

  private static bool IsUnlistedFamily(RouteEndpoint routeEndpoint, string path)
  {
    return routeEndpoint.Metadata.GetMetadata<Microsoft.AspNetCore.Components.Endpoints.ComponentTypeMetadata>() is not null
      || routeEndpoint.Metadata.GetMetadata<Microsoft.AspNetCore.StaticAssets.StaticAssetDescriptor>() is not null
      || routeEndpoint.RoutePattern.Parameters.Any(IsFileParameter)
      || UnlistedPrefixes.Any(prefix => path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
      || DevelopmentOnlyPaths.Contains(path, StringComparer.OrdinalIgnoreCase);
  }

  private static bool IsFileParameter(Microsoft.AspNetCore.Routing.Patterns.RoutePatternParameterPart routePatternParameterPart)
  {
    return routePatternParameterPart.ParameterPolicies.Any(static policy => string.Equals(policy.Content, "file", StringComparison.Ordinal));
  }

  private static string Normalize(string rawText)
  {
    string[] segments = rawText.TrimStart('/').Split('/');
    for (int index = 0; index < segments.Length; index++)
    {
      string segment = segments[index];
      if (segment.StartsWith('{', StringComparison.Ordinal) && segment.EndsWith('}', StringComparison.Ordinal))
      {
        string name = segment[1..^1].TrimStart('*');
        int end = name.IndexOfAny([':', '?', '=']);
        segments[index] = "{" + (end < 0 ? name : name[..end]) + "}";
      }
    }

    return "/" + string.Join('/', segments);
  }

  private sealed record Coverage(HashSet<string> Paths, HashSet<string> Methods);
}
