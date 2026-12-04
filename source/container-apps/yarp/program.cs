#region Purpose
// Entry point for the YARP reverse-proxy gateway that fronts the container apps.
#endregion

#region Design
// Static routing (clusters + the Api.Server/Grpc.Server/Web.Server catch-alls) lives in the
// "ReverseProxy" configuration section, not code — operators can reshape it without a rebuild.
// The Web.Server /api carve-outs are the exception (task 107): they are GENERATED from the
// web-contracts ApiRoute templates (WebServerApiRoutePrefixes.All) and added as in-memory routes, so
// this gateway mirrors the Aspire AppHost ingress and cannot drift from the contracts. This closes
// the pre-existing gap where the standalone config did not carve /api/identity/** etc. out of the
// Api.Server catch-all (the 104-003 drift class). YARP merges config and in-memory providers, so the
// memory routes reference the config-defined "Web.Server" cluster directly (verified: a memory route
// resolves a cross-provider cluster). Each generated route SETS X-Forwarded-Host to the browser's
// public host ("X-Forwarded": "Set" — a client-supplied value is overwritten, never appended) and
// leaves Host as the destination, matching the config WebRoute and the AppHost ingress (task
// 070-008). Web.Server's per-request passkey RP-ID selection reads it in HttpRequestHostAccessor,
// where it only selects among the approved AllowedRpIds (see that file's Design region).
// Task 104-020: exact /api also pins to Web.Server so the tip discovery alias (bare API root →
// /api/tip rewrite on web-server) is reachable through ingress; without this, bare /api would hit
// Api.Server's /api/{**catch-all}. Not a generated prefix (TWA0018 forbids bare `api`). The one
// route also matches /api/ (task 439: a separate "/api/" route tied with it and returned 500).
// Task 439: exact /api/health pins to Web.Server too, because the OpenAPI document advertises it on
// the ingress origin. Paths: IngressPaths (see its Design region).
// AddServiceDiscoveryDestinationResolver lets cluster destinations use Aspire logical service
// names instead of hard-coded addresses.
// Task 305: ConfigureMiddleware runs before MapDefaultEndpoints, and
// UseTrustedProxyForwardedHeaders runs before MapReverseProxy. A Use after Map does not run
// for a matched request, so the health endpoints are mapped after that middleware. It copies
// X-Forwarded-Proto and X-Forwarded-Host onto the request only when the peer is listed under
// TrustedProxy (loopback when that section is absent). Set then forwards those values, so a
// client that is not a trusted proxy still cannot inject them. X-Forwarded-For is not consumed.
// Run mode hosts this project as the AppHost ingress, so the Development routes and clusters are
// template-gated per flag (api, grpc, web conditional comments), matching the AppHost publish routes.
// Implements IAspNetProgram so every container app shares the same Configure* phase structure,
// keeping the template's entry points uniform; unused phases stay as empty methods rather than
// being removed.
// The Program class stays public because timewarp-testing names Yarp.Server.Program
// (WebApplicationHost<TProgram>). CA1515 is opted out on this file for that caller.
// The web usings are global::Yarp because this namespace contains Yarp, so a bare
// Yarp would bind here instead of the package root.
#endregion

namespace TimeWarp.Architecture.Yarp.Server;
#if web
#endif

public class Program : IAspNetProgram
{
  public static Task Main(string[] argumentArray)
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(argumentArray);

    webApplicationBuilder.WebHost.UseKestrelHttpsConfiguration();

    webApplicationBuilder.AddServiceDefaults();
    ConfigureConfiguration(webApplicationBuilder.Configuration);
    ConfigureServices(webApplicationBuilder.Services, webApplicationBuilder.Configuration);

    WebApplication webApplication = webApplicationBuilder.Build();

    ConfigureMiddleware(webApplication);
    webApplication.MapDefaultEndpoints();
    ConfigureEndpoints(webApplication);

    return webApplication.RunAsync();
  }
  public static void ConfigureConfiguration(ConfigurationManager configurationManager) { }
  public static void ConfigureEndpoints(WebApplication webApplication) { }

  public static void ConfigureMiddleware(WebApplication webApplication)
  {
    webApplication.UseTrustedProxyForwardedHeaders();
    webApplication.MapReverseProxy();
  }

  public static void ConfigureServices
  (
    IServiceCollection serviceCollection,
    IConfiguration configuration
  )
  {
    IReverseProxyBuilder reverseProxyBuilder = serviceCollection
      .AddReverseProxy()
      .LoadFromConfig(configuration.GetSection("ReverseProxy"));
#if web
    var forwardPublicHostTransform = new List<IReadOnlyDictionary<string, string>>
    {
      new Dictionary<string, string> { ["X-Forwarded"] = "Set" },
    };

    var generatedWebRoutes = global::WebServerApiRoutePrefixes.All
      .Select(apiPrefix => new RouteConfig
      {
        RouteId = $"GeneratedWeb-{apiPrefix.Replace('/', '-')}",
        ClusterId = "Web.Server",
        Match = new RouteMatch { Path = $"/{apiPrefix}/{{**catch-all}}" },
        Transforms = forwardPublicHostTransform,
      })
      .ToList();

    generatedWebRoutes.Add(new RouteConfig
    {
      RouteId = "TipDiscoveryAlias-api",
      ClusterId = "Web.Server",
      Match = new RouteMatch { Path = IngressPaths.TipDiscoveryAliasPath },
      Transforms = forwardPublicHostTransform,
    });
    generatedWebRoutes.Add(new RouteConfig
    {
      RouteId = "WebHealth-api-health",
      ClusterId = "Web.Server",
      Match = new RouteMatch { Path = IngressPaths.WebServerHealthPath },
      Transforms = forwardPublicHostTransform,
    });

    reverseProxyBuilder.LoadFromMemory(generatedWebRoutes, Array.Empty<ClusterConfig>());
#endif
    reverseProxyBuilder.AddServiceDiscoveryDestinationResolver();
  }
}
