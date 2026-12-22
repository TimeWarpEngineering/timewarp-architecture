#region Purpose
// Configuration semantics of the ingress TrustedProxy section: absent, empty, network-only
// and malformed values, read from JSON the way appsettings.json is.
#endregion

#region Design
// JSON stores an empty array as a key with a null value, so these tests load JSON rather than an
// in-memory dictionary. Each test builds a minimal host on TestServer with only
// UseTrustedProxyForwardedHeaders and inspects the returned HttpContext. The remote address is set
// on every request: ForwardedHeadersMiddleware skips the trust check when it is null.
#endregion

namespace TrustedProxyConfiguration_;

[TestTag("Integration")]
internal class TrustedProxy_Given_
{
  private static readonly IPAddress ClusterProxyIPAddress = IPAddress.Parse("10.1.2.3");

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<TrustedProxy_Given_>();

  public static async Task AbsentSection_Should_TrustLoopback()
  {
    HttpContext httpContext = await SendForwardedAsync("{}", IPAddress.Loopback);

    httpContext.Request.Scheme.ShouldBe("https");
    httpContext.Request.Host.Value.ShouldBe("public.example.test");
  }

  public static async Task EmptyLists_Should_IgnoreForwardedHeaders()
  {
    HttpContext httpContext = await SendForwardedAsync
    (
      """{ "TrustedProxy": { "KnownProxies": [], "KnownNetworks": [] } }""",
      IPAddress.Loopback
    );

    httpContext.Request.Scheme.ShouldBe("http");
    httpContext.Request.Host.Value.ShouldBe("ingress.internal");
  }

  public static async Task NetworkOnly_Should_ReplaceTheLoopbackDefault()
  {
    const string json = """{ "TrustedProxy": { "KnownNetworks": [ "10.0.0.0/8" ] } }""";

    HttpContext loopbackHttpContext = await SendForwardedAsync(json, IPAddress.Loopback);
    HttpContext clusterProxyHttpContext = await SendForwardedAsync(json, ClusterProxyIPAddress);

    loopbackHttpContext.Request.Scheme.ShouldBe("http");
    clusterProxyHttpContext.Request.Scheme.ShouldBe("https");
    clusterProxyHttpContext.Request.Host.Value.ShouldBe("public.example.test");
  }

  public static async Task ScalarValue_Should_FailStartup()
  {
    InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>
    (
      () => SendForwardedAsync("""{ "TrustedProxy": { "KnownProxies": "127.0.0.1" } }""", IPAddress.Loopback)
    );

    invalidOperationException.Message.ShouldContain("TrustedProxy:KnownProxies");
  }

  public static async Task MalformedNetwork_Should_FailStartup()
  {
    InvalidOperationException invalidOperationException = await Should.ThrowAsync<InvalidOperationException>
    (
      () => SendForwardedAsync("""{ "TrustedProxy": { "KnownNetworks": [ "not-a-cidr" ] } }""", IPAddress.Loopback)
    );

    invalidOperationException.Message.ShouldContain("not-a-cidr");
  }

  private static async Task<HttpContext> SendForwardedAsync(string json, IPAddress remoteIPAddress)
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
    webApplicationBuilder.Configuration.AddJsonStream(new MemoryStream(Encoding.UTF8.GetBytes(json)));
    webApplicationBuilder.WebHost.UseTestServer();

    await using WebApplication webApplication = webApplicationBuilder.Build();
    webApplication.UseTrustedProxyForwardedHeaders();
    webApplication.Run(_ => Task.CompletedTask);
    await webApplication.StartAsync();

    return await webApplication.GetTestServer().SendAsync
    (
      httpContext =>
      {
        httpContext.Connection.RemoteIpAddress = remoteIPAddress;
        httpContext.Request.Scheme = "http";
        httpContext.Request.Host = new HostString("ingress.internal");
        httpContext.Request.Headers["X-Forwarded-Proto"] = "https";
        httpContext.Request.Headers["X-Forwarded-Host"] = "public.example.test";
      }
    );
  }
}
