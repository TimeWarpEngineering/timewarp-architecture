#region Purpose
// The OpenAPI document advertises the forwarded public origin, and Scalar does not pin a loopback server.
#endregion

#region Design
// A tiny host, not the full web graph: CommonServerModule is the only OpenAPI wiring, which is what
// serves /openapi/v1.json. Microsoft.AspNetCore.OpenApi fills servers from the request host; the
// public-origin transformer must replace that when X-Forwarded-Proto and X-Forwarded-Host are set,
// and must leave the listening address alone when they are absent. Neither URL ends in "/":
// a client joins it with a path that starts with "/". Scalar's page must not embed its
// own servers list — the UI base URL comes from the document.
#endregion

namespace OpenApiDocument_;

[TestTag("OpenApi")]
internal class Servers_Given_
{
  private const string PublicOrigin = "https://arch.timewarp.work";

  private static WebApplication? WebApplication;
  private static HttpClient? HttpClient;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Servers_Given_>();

  public static async Task SetupOnce()
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder
    (
      new WebApplicationOptions
      {
        EnvironmentName = Environments.Production,
      }
    );
    webApplicationBuilder.WebHost.UseUrls("http://127.0.0.1:0");
    CommonServerModule.AddOpenApi(webApplicationBuilder.Services, "v1", "Test API");
    WebApplication = webApplicationBuilder.Build();
    CommonServerModule.UseScalarApiReference(WebApplication, "v1", "Test API");
    await WebApplication.StartAsync();

    IServer server = WebApplication.Services.GetRequiredService<IServer>();
    IServerAddressesFeature? serverAddressesFeature = server.Features.Get<IServerAddressesFeature>();
    string? address = serverAddressesFeature?.Addresses.SingleOrDefault(static candidate => candidate.StartsWith("http://", StringComparison.Ordinal));
    if (string.IsNullOrEmpty(address))
    {
      throw new InvalidOperationException("Kestrel did not report an http listen address.");
    }

    HttpClient = new HttpClient { BaseAddress = new Uri(address) };
  }

  public static async Task CleanUpOnce()
  {
    HttpClient?.Dispose();
    HttpClient = null;
    if (WebApplication is not null)
    {
      await WebApplication.DisposeAsync();
      WebApplication = null;
    }
  }

  public static async Task ForwardedPublicOrigin_Should_ReplaceTheListenServer()
  {
    using HttpRequestMessage httpRequestMessage = DocumentRequest();
    httpRequestMessage.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");
    httpRequestMessage.Headers.TryAddWithoutValidation("X-Forwarded-Host", "arch.timewarp.work, internal.local");

    string serverUrl = await ReadServerUrlAsync(httpRequestMessage);

    serverUrl.ShouldBe(PublicOrigin);
    serverUrl.ShouldNotEndWith("/");
  }

  public static async Task NoForwardedHeaders_Should_KeepTheListenAddress()
  {
    string serverUrl = await ReadServerUrlAsync(DocumentRequest());

    serverUrl.ShouldStartWith("http://127.0.0.1:");
    serverUrl.ShouldNotContain("arch.timewarp.work");
    serverUrl.ShouldNotEndWith("/");
  }

  public static async Task MalformedForwardedHost_Should_KeepTheListenAddress()
  {
    using HttpRequestMessage httpRequestMessage = DocumentRequest();
    httpRequestMessage.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");
    httpRequestMessage.Headers.TryAddWithoutValidation("X-Forwarded-Host", "user@evil.test");

    string serverUrl = await ReadServerUrlAsync(httpRequestMessage);

    serverUrl.ShouldStartWith("http://127.0.0.1:");
    serverUrl.ShouldNotContain("evil.test");
  }

  public static async Task ScalarPage_Should_NotEmbedALoopbackServer()
  {
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "/scalar/v1");
    httpRequestMessage.Headers.TryAddWithoutValidation("X-Forwarded-Proto", "https");
    httpRequestMessage.Headers.TryAddWithoutValidation("X-Forwarded-Host", "arch.timewarp.work");

    using HttpResponseMessage httpResponseMessage = await HttpClient!.SendAsync(httpRequestMessage);
    string html = await httpResponseMessage.Content.ReadAsStringAsync();

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    html.ShouldContain("openapi/v1.json");
    html.ShouldNotContain("localhost:63621");
    html.ShouldNotContain("127.0.0.1");
    html.ShouldNotContain("\"servers\"");
  }

  private static HttpRequestMessage DocumentRequest() => new(HttpMethod.Get, "/openapi/v1.json");

  private static async Task<string> ReadServerUrlAsync(HttpRequestMessage httpRequestMessage)
  {
    using HttpResponseMessage httpResponseMessage = await HttpClient!.SendAsync(httpRequestMessage);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    return jsonDocument.RootElement.GetProperty("servers")[0].GetProperty("url").GetString()!;
  }
}
