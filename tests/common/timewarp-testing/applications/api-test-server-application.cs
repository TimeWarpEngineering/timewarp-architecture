#region Purpose
// In-proc host for Api.Server on the shared test port, with the API project's own content root.
#endregion

#region Design
// ApiTestServerApplication: See ProjectContentRoot's Design region — resolves Api.Server's own project directory via build-time metadata instead of Assembly.Location, which collides for consumers that also reference Web.Server.
#endregion

namespace TimeWarp.Architecture.Testing;

public sealed class ApiTestServerApplication : TestServerApplication<Api.Server.Program>
{
  internal static readonly string ApiHostUrl = InProcTestPorts.ApiHostUrl;
  internal static readonly int ApiPort = InProcTestPorts.ApiPort;

  public ApiTestServerApplication(Action<IServiceCollection>? configureServices = null) :
    base
    (
      new WebApplicationHost<Api.Server.Program>
      (
        urls:
        [
          ApiHostUrl
        ],
        webApplicationOptions:
        new WebApplicationOptions
        {
          ApplicationName = typeof(TimeWarp.Architecture.Api.Server.IAssemblyMarker).Assembly.GetName().Name,
          EnvironmentName = Environments.Development,
          ContentRootPath = ProjectContentRoot.Resolve(
            typeof(TimeWarp.Architecture.Api.Server.IAssemblyMarker).Assembly),
        },
        serviceCollection =>
        {
          ConfigureServicesCallback(serviceCollection);
          configureServices?.Invoke(serviceCollection);
        }
      )
    )
  { }

  private static void ConfigureServicesCallback(IServiceCollection serviceCollection)
  {
    serviceCollection.AddHttpClient(ServiceNames.WebServiceName, httpClient => httpClient.BaseAddress = new Uri(ApiHostUrl));
  }

  protected override IWebApiTestService CreateWebApiTestService(WebApplicationHost<Api.Server.Program> webApplicationHost) =>
    new WebApiTestService(new TestApiService(HttpClient, ContractSerializationDefaults.JsonSerializerOptions));
}
