#region Purpose
// Proves the named entra OIDC challenge emits PublicOrigin redirect_uri when set, else request-derived.
#endregion

#region Design
// Isolated TestServer with the real OpenIdConnectHandler (not FakeEntraHandler). Static OIDC
// metadata avoids a live tenant. Auto-redirect is off so the 302 Location is the assertion.
// PublicOrigin is mutated on the bound options object per test — the redirect event reads IOptions
// at request time. Correlation/nonce Set-Cookie must carry Secure on this http TestServer because
// SecurePolicy is Always.
#endregion

namespace EntraPublicOrigin_;

internal class Challenge_Given_
{
  private const string PublicOrigin = "https://arch.timewarp.work";
  private const string AuthorizationEndpoint = "https://login.microsoftonline.com/common/oauth2/v2.0/authorize";

  private static WebApplication? WebApplication;
  private static HttpClient? HttpClient;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Challenge_Given_>();

  public static async Task SetupOnce()
  {
    Guid tenantId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(
      new WebApplicationOptions { EnvironmentName = Environments.Development });
    webApplicationBuilder.WebHost.UseTestServer();
    webApplicationBuilder.Logging.ClearProviders();
    webApplicationBuilder.Configuration.AddInMemoryCollection
    (
      new Dictionary<string, string?>
      {
        ["SignInOptions:Methods:0"] = "Passkey",
        ["SignInOptions:Methods:1"] = "Microsoft365",
        ["Authentication:Entra:Instance"] = "https://login.microsoftonline.com/",
        ["Authentication:Entra:TenantId"] = tenantId.ToString("D"),
        ["Authentication:Entra:ClientId"] = Guid.NewGuid().ToString("D"),
        ["Authentication:Entra:CallbackPath"] = "/signin-oidc",
        ["Authentication:Entra:AllowBootstrap"] = "true"
      }
    );

    webApplicationBuilder.Services.AddHttpContextAccessor();
    webApplicationBuilder.Services.AddSingleton<ISiteSettingsStore, InMemorySiteSettingsStore>();
    webApplicationBuilder.Services.AddScoped<IEntraSignInPolicy, SiteSettingsEntraSignInPolicy>();
    webApplicationBuilder.Services.AddOptions<EntraAuthenticationOptions>()
      .Bind(webApplicationBuilder.Configuration.GetSection(EntraAuthenticationOptions.SectionKey));

    AuthenticationBuilder authenticationBuilder = webApplicationBuilder.Services
      .AddAuthentication(IdentitySessionDefaults.Scheme)
      .AddCookie(IdentitySessionDefaults.Scheme);
    EntraAuthenticationRegistration.AddNamedEntraScheme(authenticationBuilder, webApplicationBuilder.Configuration);
    webApplicationBuilder.Services.Configure<OpenIdConnectOptions>
    (
      EntraLinkDefaults.Scheme,
      options =>
      {
        options.Configuration = new OpenIdConnectConfiguration
        {
          AuthorizationEndpoint = AuthorizationEndpoint,
          TokenEndpoint = "https://login.microsoftonline.com/common/oauth2/v2.0/token",
          Issuer = "https://login.microsoftonline.com/common/v2.0"
        };
      }
    );

    webApplicationBuilder.Services.AddAuthorization();
    webApplicationBuilder.Services.AddFastEndpoints(options =>
    {
      options.DisableAutoDiscovery = true;
      options.Assemblies = [typeof(ChallengeEntraEndpoint).Assembly];
      options.Filter = type => type == typeof(ChallengeEntraEndpoint);
    });

    WebApplication = webApplicationBuilder.Build();
    WebApplication.UseAuthentication();
    WebApplication.UseAuthorization();
    WebApplication.UseFastEndpoints(config =>
    {
      config.Endpoints.RoutePrefix = null;
      config.Endpoints.AllowEmptyRequestDtos = true;
    });

    await WebApplication.StartAsync();
    ISiteSettingsStore siteSettingsStore = WebApplication.Services.GetRequiredService<ISiteSettingsStore>();
    await siteSettingsStore.AddAsync(
      SiteSettings.Create(
        entraSignInEnabled: true,
        entraAllowBootstrap: true,
        passkeyPromptMode: PasskeyPromptMode.Soft));
    TestServer testServer = WebApplication.GetTestServer();
    HttpClient = new HttpClient(testServer.CreateHandler())
    {
      BaseAddress = testServer.BaseAddress
    };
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

  public static async Task Unset_Public_Origin_Should_Use_Request_Derived_Redirect_Uri()
  {
    HttpResponseMessage httpResponseMessage = await ChallengeBootstrapAsync();
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    httpResponseMessage.Headers.Location.ShouldNotBeNull();
    ReadRedirectUri(httpResponseMessage.Headers.Location!).ShouldBe("http://localhost/signin-oidc");
    AssertSecureOidcCookies(httpResponseMessage);
  }

  public static async Task Set_Public_Origin_Should_Override_Redirect_Uri()
  {
    WebApplication.ShouldNotBeNull();
    EntraAuthenticationOptions entraAuthenticationOptions = WebApplication.Services.GetRequiredService<IOptions<EntraAuthenticationOptions>>().Value;
    string? previous = entraAuthenticationOptions.PublicOrigin;
    entraAuthenticationOptions.PublicOrigin = PublicOrigin;
    try
    {
      HttpResponseMessage httpResponseMessage = await ChallengeBootstrapAsync();
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
      httpResponseMessage.Headers.Location.ShouldNotBeNull();
      httpResponseMessage.Headers.Location!.GetLeftPart(UriPartial.Path).ShouldBe(AuthorizationEndpoint);
      ReadRedirectUri(httpResponseMessage.Headers.Location).ShouldBe($"{PublicOrigin}/signin-oidc");
      AssertSecureOidcCookies(httpResponseMessage);
    }
    finally
    {
      entraAuthenticationOptions.PublicOrigin = previous;
    }
  }

  private static async Task<HttpResponseMessage> ChallengeBootstrapAsync()
  {
    HttpClient.ShouldNotBeNull();
    using HttpRequestMessage httpRequestMessage = new(
      HttpMethod.Get,
      "/api/identity/entra/challenge?mode=bootstrap&returnUrl=%2FProfile");
    return await HttpClient.SendAsync(httpRequestMessage);
  }

  private static string ReadRedirectUri(Uri locationUri)
  {
    Dictionary<string, Microsoft.Extensions.Primitives.StringValues> query = QueryHelpers.ParseQuery(locationUri.Query);
    query.TryGetValue("redirect_uri", out Microsoft.Extensions.Primitives.StringValues stringValues).ShouldBeTrue();
    return stringValues.ToString();
  }

  private static void AssertSecureOidcCookies(HttpResponseMessage httpResponseMessage)
  {
    httpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues).ShouldBeTrue();
    setCookieValues.ShouldNotBeNull();
    setCookieValues.ShouldContain
    (
      value => value.Contains(".AspNetCore.Correlation", StringComparison.Ordinal)
        && value.Contains("secure", StringComparison.OrdinalIgnoreCase)
    );
    setCookieValues.ShouldContain
    (
      value => value.Contains(".AspNetCore.OpenIdConnect.Nonce", StringComparison.Ordinal)
        && value.Contains("secure", StringComparison.OrdinalIgnoreCase)
    );
  }
}
