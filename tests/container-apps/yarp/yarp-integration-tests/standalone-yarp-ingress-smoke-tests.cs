#region Purpose
// Request-level smoke THROUGH the standalone YARP gateway: generated
// WebServerApiRoutePrefixes carve-outs must reach Web.Server over the Development
// http cluster, including foreign-Host (the 107 https→http / RemoteCertificateNameMismatch path),
// and that the gateway SETS X-Forwarded-Host from the request after trusted-proxy forwarding
// Loopback is trusted. An untrusted peer's headers are ignored.
// The exact /api/health and /api tip-alias routes reach Web.Server too.
// Aspire AppHost ingress remains aspire-tests; this suite boots yarp + web-server in-proc.
#endregion

#region Design
// In-proc HostGraphFactory.CreateWebYarpAsync (C-create): Web then Yarp (InProcTestPorts;
// web base/base+1 then yarp base+1443).
// No Aspire, no Api host — the generated prefixes are Web.Server-owned. YarpTestServerApplication
// rewrites the config Web.Server cluster onto WebHttpUrl so the hop matches Development
// (http; Host is the destination, the public host travels in X-Forwarded-Host).
// UntrustedRemoteIpStartupFilter runs before UseTrustedProxyForwardedHeaders and, only when the
// test sends X-TimeWarp-Test-Remote-Ip, replaces Connection.RemoteIpAddress so the same headers
// can be shown ignored. The filter is not part of the product pipeline.
// Suite-shaped under tests/ per hybrid topology policy.
// TrustedForwardedHostThroughStandaloneYarp_Should_SelectThatHost: Loopback is a trusted proxy, so X-Forwarded-Host is applied before Set. not-allowed.example is not an approved RP ID.
// UntrustedForeignHostWithForgedAllowedForwardedHost_Should_BeHostNotAllowed: The forged header names an allowed RP ID. An untrusted peer is ignored, so Set writes the foreign Host and selection fails closed.
// RolesThroughStandaloneYarp_Should_ReachWebServerAndRequireAuth: a missing generated prefix would
// 404, because Api.Server hosts no such route. 401 proves the carve-out reached Web.Server.
#endregion

namespace StandaloneYarpIngress_;

[TestTag("Integration")]
internal class Smoke_Given_
{
  private static HostGraph? HostGraph;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Smoke_Given_>();

  public static async Task SetupOnce()
  {
    HostGraph = await HostGraphFactory.CreateWebYarpAsync
    (
      configureYarp: serviceCollection => serviceCollection.AddSingleton<IStartupFilter, UntrustedRemoteIpStartupFilter>()
    );
  }

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  private static HttpClient YarpHttpClient
  {
    get
    {
      HostGraph.ShouldNotBeNull();
      HostGraph.YarpTestServerApplication.ShouldNotBeNull();
      return HostGraph.YarpTestServerApplication.HttpClient;
    }
  }

  public static async Task HelloThroughStandaloneYarp_Should_ReachWebServer()
  {
    HttpResponseMessage httpResponseMessage = await YarpHttpClient.GetAsync("/api/hello?Name=Smoke");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string body = await httpResponseMessage.Content.ReadAsStringAsync();
    body.ShouldContain("Hello, Smoke!");
  }

  public static async Task HelloThroughStandaloneYarpWithForeignHost_Should_ReturnOk()
  {
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "/api/hello?Name=Smoke");
    httpRequestMessage.Headers.Host = "smoke.test";

    HttpResponseMessage httpResponseMessage = await YarpHttpClient.SendAsync(httpRequestMessage);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string body = await httpResponseMessage.Content.ReadAsStringAsync();
    body.ShouldContain("Hello, Smoke!");
  }

  public static async Task TrustedForwardedHostThroughStandaloneYarp_Should_SelectThatHost()
  {
    HttpResponseMessage httpResponseMessage = await PostStartPasskeyAuthentication(host: null, forwardedHost: "not-allowed.example");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    (await httpResponseMessage.Content.ReadAsStringAsync()).ShouldContain("Host not allowed");
  }

  public static async Task UntrustedForwardedHostThroughStandaloneYarp_Should_BeOverwritten()
  {
    HttpResponseMessage httpResponseMessage = await PostStartPasskeyAuthentication(
      host: null,
      forwardedHost: "not-allowed.example",
      remoteIp: "203.0.113.5");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    (await ReadRpId(httpResponseMessage)).ShouldBe("localhost");
  }

  public static async Task TrustedForwardedHostNamingAllowedRpId_Should_SelectThatRpId()
  {
    HttpResponseMessage httpResponseMessage = await PostStartPasskeyAuthentication(host: "smoke.test", forwardedHost: "localhost");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    (await ReadRpId(httpResponseMessage)).ShouldBe("localhost");
  }

  public static async Task UntrustedForeignHostWithForgedAllowedForwardedHost_Should_BeHostNotAllowed()
  {
    HttpResponseMessage httpResponseMessage = await PostStartPasskeyAuthentication(
      host: "smoke.test",
      forwardedHost: "localhost",
      remoteIp: "203.0.113.5");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    (await httpResponseMessage.Content.ReadAsStringAsync()).ShouldContain("Host not allowed");
  }

  public static async Task TrustedForwardedProtoAndHost_Should_RenderHttpsPublicOrigin()
  {
    using HttpClient httpClient = new() { BaseAddress = new Uri(InProcTestPorts.YarpHttpUrl) };
    using HttpRequestMessage httpRequestMessage = HtmlRequest();
    httpRequestMessage.Headers.Add("X-Forwarded-Proto", "https");
    httpRequestMessage.Headers.Add("X-Forwarded-Host", "public.example.test");

    HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string body = await httpResponseMessage.Content.ReadAsStringAsync();
    const string origin = "https://public.example.test/";
    const string image = "https://public.example.test/images/og-image.png";
    body.ShouldContain($"<meta property=\"og:url\" content=\"{origin}\" />");
    body.ShouldContain($"<meta property=\"og:image\" content=\"{image}\" />");
    body.ShouldContain($"<meta name=\"twitter:image\" content=\"{image}\" />");
    body.ShouldContain($"<link rel=\"canonical\" href=\"{origin}\" />");
  }

  public static async Task UntrustedForwardedProtoAndHost_Should_KeepTheSchemeAndHostYarpSaw()
  {
    using HttpClient httpClient = new() { BaseAddress = new Uri(InProcTestPorts.YarpHttpUrl) };
    using HttpRequestMessage httpRequestMessage = HtmlRequest();
    httpRequestMessage.Headers.Add("X-Forwarded-Proto", "https");
    httpRequestMessage.Headers.Add("X-Forwarded-Host", "public.example.test");
    httpRequestMessage.Headers.Add(UntrustedRemoteIpStartupFilter.HeaderName, "203.0.113.5");

    HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string body = await httpResponseMessage.Content.ReadAsStringAsync();
    string origin = $"http://localhost:{InProcTestPorts.YarpHttpPort}/";
    body.ShouldNotContain("public.example.test");
    body.ShouldContain($"<meta property=\"og:url\" content=\"{origin}\" />");
    body.ShouldContain($"<link rel=\"canonical\" href=\"{origin}\" />");
  }

  private static async Task<HttpResponseMessage> PostStartPasskeyAuthentication
  (
    string? host,
    string forwardedHost,
    string? remoteIp = null
  )
  {
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, "/api/identity/passkey/authenticate/options")
    {
      Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json")
    };
    if (host is not null)
    {
      httpRequestMessage.Headers.Host = host;
    }

    httpRequestMessage.Headers.Add("X-Forwarded-Host", forwardedHost);
    if (remoteIp is not null)
    {
      httpRequestMessage.Headers.Add(UntrustedRemoteIpStartupFilter.HeaderName, remoteIp);
    }

    return await YarpHttpClient.SendAsync(httpRequestMessage);
  }

  private static HttpRequestMessage HtmlRequest()
  {
    HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "/");
    httpRequestMessage.Headers.Accept.ParseAdd("text/html");
    return httpRequestMessage;
  }

  private static async Task<string> ReadRpId(HttpResponseMessage httpResponseMessage)
  {
    using System.Text.Json.JsonDocument bodyJsonDocument = System.Text.Json.JsonDocument.Parse(await httpResponseMessage.Content.ReadAsStringAsync());
    string optionsJson = bodyJsonDocument.RootElement.GetProperty("optionsJson").GetString()!;
    using System.Text.Json.JsonDocument optionsJsonDocument = System.Text.Json.JsonDocument.Parse(optionsJson);
    return optionsJsonDocument.RootElement.GetProperty("rpId").GetString()!;
  }

  public static async Task IdentitySessionThroughStandaloneYarp_Should_ReachWebServer()
  {
    HttpResponseMessage httpResponseMessage = await YarpHttpClient.GetAsync("/api/identity/session");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string body = await httpResponseMessage.Content.ReadAsStringAsync();
    body.ShouldContain("uthenticated");
  }

  public static async Task ApiHealthThroughStandaloneYarp_Should_ReachWebServer()
  {
    HttpResponseMessage httpResponseMessage = await YarpHttpClient.GetAsync(TimeWarp.Foundation.Configuration.IngressPaths.WebServerHealthPath);

    httpResponseMessage.Content.Headers.ContentType.ShouldNotBeNull();
    httpResponseMessage.Content.Headers.ContentType!.MediaType.ShouldBe("text/plain");
    string body = (await httpResponseMessage.Content.ReadAsStringAsync()).Trim();
    (body is "Healthy" or "Degraded" or "Unhealthy").ShouldBeTrue(body);
  }

  public static async Task TipAliasThroughStandaloneYarp_Should_MatchWebServerTip()
  {
    HostGraph.ShouldNotBeNull();
    HostGraph.WebTestServerApplication.ShouldNotBeNull();
    using HttpResponseMessage directHttpResponseMessage = await HostGraph.WebTestServerApplication.HttpClient.GetAsync("/api/tip");

    foreach (string path in new[] { "/api", "/api/" })
    {
      using HttpResponseMessage httpResponseMessage = await YarpHttpClient.GetAsync(path);
      httpResponseMessage.StatusCode.ShouldBe(directHttpResponseMessage.StatusCode, customMessage: $"{path} through ingress");
    }
  }

  public static async Task RolesThroughStandaloneYarp_Should_ReachWebServerAndRequireAuth()
  {
    HttpResponseMessage httpResponseMessage = await YarpHttpClient.GetAsync("/api/admin/roles");

    httpResponseMessage.StatusCode.ShouldNotBe(HttpStatusCode.NotFound);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }
}

internal sealed class UntrustedRemoteIpStartupFilter : IStartupFilter
{
  internal const string HeaderName = "X-TimeWarp-Test-Remote-Ip";

  public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
  {
    return applicationBuilder =>
    {
      applicationBuilder.Use
      (
        async (httpContext, requestDelegate) =>
        {
          if (IPAddress.TryParse(httpContext.Request.Headers[HeaderName].ToString(), out IPAddress? remoteIPAddress))
          {
            httpContext.Connection.RemoteIpAddress = remoteIPAddress;
          }

          await requestDelegate(httpContext);
        }
      );
      next(applicationBuilder);
    };
  }
}
