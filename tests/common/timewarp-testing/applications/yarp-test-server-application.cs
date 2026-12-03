namespace TimeWarp.Architecture.Testing;
#if(web)

using global::Yarp.ReverseProxy.Configuration;
#endif

#region Purpose
// In-proc host for the standalone YARP gateway used by C-create HostGraphFactory.
#endregion

#region Design
// Development ReverseProxy config addresses Web.Server as http://_http.web-server.
// Aspire injects that named endpoint; this in-proc host has no DCP, so an IProxyConfigFilter
// rewrites the Web.Server cluster destination to WebTestServerApplication.WebHttpUrl
// (InProcTestPorts.WebHttpUrl) after LoadFromConfig. Generated LoadFromMemory routes still
// target the config cluster id "Web.Server" — that cross-provider merge is the path
// smokes. AddConfigurationServiceEndpointProvider remains for any remaining service-name
// destinations (Api.Server / Grpc.Server).
// Api is optional: CreateWebYarpAsync boots Web+Yarp only; CreateWebApiYarpAsync still passes both.
// Listen URLs are InProcTestPorts.YarpHostUrl (https, base+1443) and YarpHttpUrl (http, the
// next port). The http listener is how a trusted-proxy test proves X-Forwarded-Proto changed the
// scheme: the https listener is already https, so it cannot show that the header supplied it.
// YarpTestServerApplication: See ProjectContentRoot's Design region — resolves Yarp's own project directory via build-time metadata instead of Assembly.Location, which collides for consumers that also reference Web.Server / Api.Server.
#endregion

public class YarpTestServerApplication : TestServerApplication<Yarp.Server.Program>
{
#if(web)
  private readonly WebTestServerApplication WebTestServerApplication;
#endif
#if(api)
  private readonly ApiTestServerApplication? ApiTestServerApplication;
#endif
  internal static readonly int YarpPort = InProcTestPorts.YarpPort;
  internal static readonly int YarpHttpPort = InProcTestPorts.YarpHttpPort;

  public YarpTestServerApplication
  (
#if(web)
    WebTestServerApplication webTestServerApplication,
#endif
#if(api)
    ApiTestServerApplication? apiTestServerApplication = null,
#endif
    Action<IServiceCollection>? configureServices = null
  ) :
  base
  (
    new WebApplicationHost<Yarp.Server.Program>
    (
      urls:
      [
        InProcTestPorts.YarpHostUrl,
        InProcTestPorts.YarpHttpUrl,
      ],
      webApplicationOptions:
        new WebApplicationOptions
        {
          ApplicationName = typeof(TimeWarp.Architecture.Yarp.Server.IAssemblyMarker).Assembly.GetName().Name,
          EnvironmentName = Environments.Development,
          ContentRootPath = ProjectContentRoot.Resolve(
            typeof(TimeWarp.Architecture.Yarp.Server.IAssemblyMarker).Assembly),
        },
      services =>
      {
        ConfigureServicesCallback(services);
        configureServices?.Invoke(services);
      }
    )
  )
  {
#if(web)
    WebTestServerApplication = webTestServerApplication;
#endif
#if(api)
    ApiTestServerApplication = apiTestServerApplication;
#endif
  }

  protected static void ConfigureServicesCallback(IServiceCollection serviceCollection)
  {
    serviceCollection.AddConfigurationServiceEndpointProvider();
#if(web)
    serviceCollection.AddSingleton<IProxyConfigFilter, YarpWebClusterHttpAddressFilter>();
#endif
  }

  protected override IWebApiTestService CreateWebApiTestService(WebApplicationHost<Yarp.Server.Program> webApplicationHost) =>
    new WebApiTestService(new TestApiService(HttpClient, ContractSerializationDefaults.Options));
}

#if(web)
internal sealed class YarpWebClusterHttpAddressFilter : IProxyConfigFilter
{
  public ValueTask<ClusterConfig> ConfigureClusterAsync(ClusterConfig cluster, CancellationToken cancellationToken)
  {
    if (cluster.ClusterId != "Web.Server")
      return ValueTask.FromResult(cluster);

    Dictionary<string, DestinationConfig> destinations = new(StringComparer.OrdinalIgnoreCase)
    {
      ["Web.Server"] = new DestinationConfig { Address = WebTestServerApplication.WebHttpUrl }
    };

    return ValueTask.FromResult(cluster with { Destinations = destinations });
  }

  public ValueTask<RouteConfig> ConfigureRouteAsync
  (
    RouteConfig route,
    ClusterConfig? cluster,
    CancellationToken cancellationToken
  ) =>
    ValueTask.FromResult(route);
}
#endif
