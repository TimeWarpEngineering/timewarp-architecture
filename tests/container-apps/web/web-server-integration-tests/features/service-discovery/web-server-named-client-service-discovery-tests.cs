#region Purpose
// Regression: Web.Server's server-side named HttpClients resolve through Aspire service
// discovery when the deployment publishes http only — the shape Compose, Kubernetes and ACA emit.
#endregion

#region Design
// The host boots with HttpOnlyServiceEndpoints (Services:web-server:http:0 only, no https entry),
// exactly what a published target injects as services__web-server__http__0. the
// named client read services__web-server__https__0 by hand, so BaseAddress was null and every
// InteractiveServer call failed with "An invalid request URI was provided" — this class failed then.
// The call goes through the production client registration (https+http://web-server plus
// IdentitySessionCookieForwardingHandler), resolved from the host's own IHttpClientFactory, the
// same path a component takes during interactive-server render.
#endregion

namespace WebServerNamedClientServiceDiscovery_;

internal class Resolves_
{
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Resolves_>();

  public static async Task SetupOnce()
  {
    HostGraph = await HostGraphFactory.CreateWebAsync(serviceEndpoints: WebTestServerApplication.HttpOnlyServiceEndpoints);
  }

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  public static async Task Web_Server_Client_Over_Http_When_Only_Http_Is_Published()
  {
    IHttpClientFactory httpClientFactory = WebTestServerApplication.WebApplicationHost.ServiceProvider.GetRequiredService<IHttpClientFactory>();
    using HttpClient webServerHttpClient = httpClientFactory.CreateClient(ServiceNames.WebServiceName);

    using HttpResponseMessage httpResponseMessage = await webServerHttpClient.GetAsync("api/health");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
  }
}
