#region Purpose
// In-proc host for Web.Server, including the service-discovery endpoints production gets from
// AddServiceDefaults.
#endregion

#region Design
// ConfigureServicesCallback: Production gets service discovery from AddServiceDefaults (Main), which this host does not run; register the same two calls so the named clients resolve from the Services:* endpoints.
#endregion

namespace TimeWarp.Architecture.Testing;

public class WebTestServerApplication : TestServerApplication<Web.Server.Program>
{
  internal static readonly string WebHostUrl = InProcTestPorts.WebHostUrl;
  internal static readonly string WebHttpUrl = InProcTestPorts.WebHttpUrl;
  internal static readonly int WebPort = InProcTestPorts.WebPort;
  internal static readonly int WebHttpPort = InProcTestPorts.WebHttpPort;
  private static readonly string ApiHostUrl = InProcTestPorts.ApiHostUrl;

  public static IReadOnlyDictionary<string, string?> HttpsServiceEndpoints =>
    new Dictionary<string, string?>
    {
      [$"Services:{ServiceNames.WebServiceName}:https:0"] = WebHostUrl,
      [$"Services:{ServiceNames.ApiServiceName}:https:0"] = ApiHostUrl
    };

  public static IReadOnlyDictionary<string, string?> HttpOnlyServiceEndpoints =>
    new Dictionary<string, string?>
    {
      [$"Services:{ServiceNames.WebServiceName}:http:0"] = WebHttpUrl
    };

  public WebTestServerApplication
  (
    Action<IServiceCollection>? configureServices = null,
    IReadOnlyDictionary<string, string?>? serviceEndpoints = null
  ) :
    base
    (
      new WebApplicationHost<Web.Server.Program>
      (
        urls:
        [
          WebHostUrl,
          WebHttpUrl
        ],
        webApplicationOptions:
        new WebApplicationOptions
        {
          ApplicationName = typeof(TimeWarp.Architecture.Web.Server.IAssemblyMarker).Assembly.GetName().Name,
          EnvironmentName = Environments.Development,
          ContentRootPath = ProjectContentRoot.Resolve(
            typeof(TimeWarp.Architecture.Web.Server.IAssemblyMarker).Assembly),
        },
        serviceCollection =>
        {
          ConfigureServicesCallback(serviceCollection);
          configureServices?.Invoke(serviceCollection);
        },
        serviceEndpoints ?? HttpsServiceEndpoints
      )
    )
  { }

  protected static void ConfigureServicesCallback(IServiceCollection serviceCollection)
  {
    serviceCollection.AddServiceDiscovery();
    serviceCollection.ConfigureHttpClientDefaults(httpClientBuilder => httpClientBuilder.AddServiceDiscovery());

    serviceCollection.AddSingleton<IAccessTokenProvider, MockAccessTokenProvider>();

    serviceCollection.PostConfigure<AbuseRateLimitOptions>(abuseRateLimitOptions => abuseRateLimitOptions.Enabled = false);
  }

  protected override IWebApiTestService CreateWebApiTestService(WebApplicationHost<Web.Server.Program> webApplicationHost) =>
    new WebApiTestService(new TestApiService(HttpClient, ContractSerializationDefaults.JsonSerializerOptions));
}
