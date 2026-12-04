#region Purpose
// Host-free coverage that IdentitySessionCookieForwardingHandler copies Cookie, mock
// principal, and the circuit's public origin (forwarded proto/host, else Request.Scheme/Host; port
// kept) from HttpContext onto the outgoing self-call's X-Forwarded-Host / X-Forwarded-Proto without
// rewriting HTTP Host (TLS on the https hop must keep validating the URI host).
#endregion

namespace IdentitySessionCookieForwarding_;

internal class Copies_
{
  private const string ForwardedHostHeader = "X-Forwarded-Host";
  private const string ForwardedProtoHeader = "X-Forwarded-Proto";

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Copies_>();

  public static async Task Cookie_And_Mock_Principal_Header_From_HttpContext()
  {
    CapturingHandler innerCapturingHandler = new();
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Headers.Cookie = $"{IdentitySessionDefaults.CookieName}=ticket";
    string mockPrincipalId = Guid.NewGuid().ToString();
    defaultHttpContext.Request.Headers[MockAuthenticationDefaults.MockPrincipalIdHeader] = mockPrincipalId;

    IdentitySessionCookieForwardingHandler identitySessionCookieForwardingHandler = new(new HttpContextAccessor { HttpContext = defaultHttpContext })
    {
      InnerHandler = innerCapturingHandler
    };

    using HttpClient httpClient = new(identitySessionCookieForwardingHandler);
    await httpClient.GetAsync("https://example.test/api/users/current/profile");

    innerCapturingHandler.LastHttpRequestMessage.ShouldNotBeNull();
    innerCapturingHandler.LastHttpRequestMessage!.Headers.GetValues("Cookie")
      .ShouldContain(value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));
    innerCapturingHandler.LastHttpRequestMessage.Headers.GetValues(MockAuthenticationDefaults.MockPrincipalIdHeader)
      .ShouldContain(mockPrincipalId);
  }

  public static async Task Nothing_When_HttpContext_Has_No_Cookie()
  {
    CapturingHandler innerCapturingHandler = new();
    IdentitySessionCookieForwardingHandler identitySessionCookieForwardingHandler = new(new HttpContextAccessor())
    {
      InnerHandler = innerCapturingHandler
    };

    using HttpClient httpClient = new(identitySessionCookieForwardingHandler);
    await httpClient.GetAsync("https://example.test/api/users/current/profile");

    innerCapturingHandler.LastHttpRequestMessage.ShouldNotBeNull();
    innerCapturingHandler.LastHttpRequestMessage!.Headers.Contains("Cookie").ShouldBeFalse();
    innerCapturingHandler.LastHttpRequestMessage.Headers.Contains(MockAuthenticationDefaults.MockPrincipalIdHeader).ShouldBeFalse();
    innerCapturingHandler.LastHttpRequestMessage.Headers.Contains(ForwardedHostHeader).ShouldBeFalse();
    innerCapturingHandler.LastHttpRequestMessage.Headers.Contains(ForwardedProtoHeader).ShouldBeFalse();
  }

  public static async Task Public_Origin_From_HttpContext_Keeps_Port_And_Scheme_Without_Setting_Http_Host()
  {
    CapturingHandler innerCapturingHandler = new();
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Scheme = "https";
    defaultHttpContext.Request.Host = new HostString("localhost", 63610);

    IdentitySessionCookieForwardingHandler identitySessionCookieForwardingHandler = new(new HttpContextAccessor { HttpContext = defaultHttpContext })
    {
      InnerHandler = innerCapturingHandler
    };

    using HttpClient httpClient = new(identitySessionCookieForwardingHandler);
    await httpClient.GetAsync("https://localhost:63611/api/identity/passkey/authenticate");

    innerCapturingHandler.LastHttpRequestMessage.ShouldNotBeNull();
    innerCapturingHandler.LastHttpRequestMessage!.Headers.GetValues(ForwardedHostHeader).ShouldBe(["localhost:63610"]);
    innerCapturingHandler.LastHttpRequestMessage.Headers.GetValues(ForwardedProtoHeader).ShouldBe(["https"]);
    string.IsNullOrEmpty(innerCapturingHandler.LastHttpRequestMessage.Headers.Host).ShouldBeTrue();
  }

  public static async Task Public_Host_Is_Copied_When_HttpContext_Has_No_Cookie()
  {
    CapturingHandler innerCapturingHandler = new();
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Scheme = "https";
    defaultHttpContext.Request.Host = new HostString("arch.timewarp.work");

    IdentitySessionCookieForwardingHandler identitySessionCookieForwardingHandler = new(new HttpContextAccessor { HttpContext = defaultHttpContext })
    {
      InnerHandler = innerCapturingHandler
    };

    using HttpClient httpClient = new(identitySessionCookieForwardingHandler);
    await httpClient.GetAsync("https://localhost:63611/api/identity/passkey/authenticate");

    innerCapturingHandler.LastHttpRequestMessage.ShouldNotBeNull();
    innerCapturingHandler.LastHttpRequestMessage!.Headers.GetValues(ForwardedHostHeader)
      .ShouldContain("arch.timewarp.work");
    innerCapturingHandler.LastHttpRequestMessage.Headers.GetValues(ForwardedProtoHeader).ShouldBe(["https"]);
    string.IsNullOrEmpty(innerCapturingHandler.LastHttpRequestMessage.Headers.Host).ShouldBeTrue();
    innerCapturingHandler.LastHttpRequestMessage.Headers.Contains("Cookie").ShouldBeFalse();
  }

  public static async Task Public_Origin_From_Forwarded_Headers_When_Behind_Ingress_Keeps_Port_And_Proto()
  {
    CapturingHandler innerCapturingHandler = new();
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Scheme = "http";
    defaultHttpContext.Request.Host = new HostString("web-server", 8080);
    defaultHttpContext.Request.Headers[ForwardedHostHeader] = "arch.timewarp.work:8443";
    defaultHttpContext.Request.Headers[ForwardedProtoHeader] = "https";

    IdentitySessionCookieForwardingHandler identitySessionCookieForwardingHandler = new(new HttpContextAccessor { HttpContext = defaultHttpContext })
    {
      InnerHandler = innerCapturingHandler
    };

    using HttpClient httpClient = new(identitySessionCookieForwardingHandler);
    await httpClient.GetAsync("http://web-server/api/identity/passkey/authenticate");

    innerCapturingHandler.LastHttpRequestMessage.ShouldNotBeNull();
    innerCapturingHandler.LastHttpRequestMessage!.Headers.GetValues(ForwardedHostHeader).ShouldBe(["arch.timewarp.work:8443"]);
    innerCapturingHandler.LastHttpRequestMessage.Headers.GetValues(ForwardedProtoHeader).ShouldBe(["https"]);
    string.IsNullOrEmpty(innerCapturingHandler.LastHttpRequestMessage.Headers.Host).ShouldBeTrue();
  }

  public static async Task Self_Call_Headers_Give_Rp_Id_Without_Port_And_Mail_Origin_With_Port()
  {
    CapturingHandler innerCapturingHandler = new();
    DefaultHttpContext circuitDefaultHttpContext = new();
    circuitDefaultHttpContext.Request.Host = new HostString("web-server", 8080);
    circuitDefaultHttpContext.Request.Headers[ForwardedHostHeader] = "arch.timewarp.work:8443";
    circuitDefaultHttpContext.Request.Headers[ForwardedProtoHeader] = "https";

    IdentitySessionCookieForwardingHandler identitySessionCookieForwardingHandler = new(new HttpContextAccessor { HttpContext = circuitDefaultHttpContext })
    {
      InnerHandler = innerCapturingHandler
    };

    using HttpClient httpClient = new(identitySessionCookieForwardingHandler);
    await httpClient.GetAsync("http://web-server/api/feedback");

    DefaultHttpContext selfCallDefaultHttpContext = new();
    selfCallDefaultHttpContext.Request.Scheme = "http";
    selfCallDefaultHttpContext.Request.Host = new HostString("web-server");
    selfCallDefaultHttpContext.Request.Headers[ForwardedHostHeader] = innerCapturingHandler.LastHttpRequestMessage!.Headers.GetValues(ForwardedHostHeader).ToArray();
    selfCallDefaultHttpContext.Request.Headers[ForwardedProtoHeader] = innerCapturingHandler.LastHttpRequestMessage.Headers.GetValues(ForwardedProtoHeader).ToArray();

    HttpRequestHostAccessor.GetPublicHost(selfCallDefaultHttpContext.Request).ShouldBe("arch.timewarp.work");
    HttpAppBaseUrlAccessor.GetRequestOrigin(selfCallDefaultHttpContext.Request).ShouldBe(new Uri("https://arch.timewarp.work:8443/"));
  }

  public static async Task Http_Host_Already_Set_Is_Left_Alone_And_Public_Host_Is_Copied()
  {
    CapturingHandler innerCapturingHandler = new();
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Scheme = "https";
    defaultHttpContext.Request.Host = new HostString("arch.timewarp.work");

    IdentitySessionCookieForwardingHandler identitySessionCookieForwardingHandler = new(new HttpContextAccessor { HttpContext = defaultHttpContext })
    {
      InnerHandler = innerCapturingHandler
    };

    using HttpClient httpClient = new(identitySessionCookieForwardingHandler);
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "https://localhost:63611/api/identity/passkey/authenticate");
    httpRequestMessage.Headers.Host = "already.set.test";
    await httpClient.SendAsync(httpRequestMessage);

    innerCapturingHandler.LastHttpRequestMessage.ShouldNotBeNull();
    innerCapturingHandler.LastHttpRequestMessage!.Headers.Host.ShouldBe("already.set.test");
    innerCapturingHandler.LastHttpRequestMessage.Headers.GetValues(ForwardedHostHeader)
      .ShouldContain("arch.timewarp.work");
  }

  public static async Task Public_Host_Already_Set_Is_Not_Overwritten()
  {
    CapturingHandler innerCapturingHandler = new();
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Scheme = "https";
    defaultHttpContext.Request.Host = new HostString("arch.timewarp.work");

    IdentitySessionCookieForwardingHandler identitySessionCookieForwardingHandler = new(new HttpContextAccessor { HttpContext = defaultHttpContext })
    {
      InnerHandler = innerCapturingHandler
    };

    using HttpClient httpClient = new(identitySessionCookieForwardingHandler);
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "https://localhost:63611/api/identity/passkey/authenticate");
    httpRequestMessage.Headers.TryAddWithoutValidation(ForwardedHostHeader, "already.set.test");
    await httpClient.SendAsync(httpRequestMessage);

    innerCapturingHandler.LastHttpRequestMessage.ShouldNotBeNull();
    innerCapturingHandler.LastHttpRequestMessage!.Headers.GetValues(ForwardedHostHeader)
      .ShouldContain("already.set.test");
    innerCapturingHandler.LastHttpRequestMessage.Headers.GetValues(ForwardedHostHeader)
      .ShouldNotContain("arch.timewarp.work");
    innerCapturingHandler.LastHttpRequestMessage.Headers.GetValues(ForwardedProtoHeader).ShouldBe(["https"]);
    string.IsNullOrEmpty(innerCapturingHandler.LastHttpRequestMessage.Headers.Host).ShouldBeTrue();
  }

  public static async Task Public_Proto_Already_Set_Is_Not_Overwritten()
  {
    CapturingHandler innerCapturingHandler = new();
    DefaultHttpContext defaultHttpContext = new();
    defaultHttpContext.Request.Scheme = "http";
    defaultHttpContext.Request.Host = new HostString("arch.timewarp.work", 8443);

    IdentitySessionCookieForwardingHandler identitySessionCookieForwardingHandler = new(new HttpContextAccessor { HttpContext = defaultHttpContext })
    {
      InnerHandler = innerCapturingHandler
    };

    using HttpClient httpClient = new(identitySessionCookieForwardingHandler);
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "https://localhost:63611/api/identity/passkey/authenticate");
    httpRequestMessage.Headers.TryAddWithoutValidation(ForwardedProtoHeader, "https");
    await httpClient.SendAsync(httpRequestMessage);

    innerCapturingHandler.LastHttpRequestMessage.ShouldNotBeNull();
    innerCapturingHandler.LastHttpRequestMessage!.Headers.GetValues(ForwardedProtoHeader).ShouldBe(["https"]);
    innerCapturingHandler.LastHttpRequestMessage.Headers.GetValues(ForwardedHostHeader).ShouldBe(["arch.timewarp.work:8443"]);
  }

  private sealed class CapturingHandler : HttpMessageHandler
  {
    public HttpRequestMessage? LastHttpRequestMessage { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(
      HttpRequestMessage request,
      CancellationToken cancellationToken)
    {
      LastHttpRequestMessage = request;
      return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
    }
  }
}
