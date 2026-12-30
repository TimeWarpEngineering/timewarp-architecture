#region Purpose
// Real OpenIdConnectHandler round-trip: signed RSA id_token from a stub OIDC authority.
#endregion

#region Design
// Isolated TestServer with AddNamedEntraScheme (real OpenIdConnectHandler, MapInboundClaims=false,
// identity-session DefaultScheme). Static Configuration skips live metadata; BackchannelHttpHandler
// serves the token endpoint. The authorization code carries the challenge nonce so the stub can
// mint an Entra v2-shaped id_token (iss/aud/tid/oid/sub/name/preferred_username/ver/nonce/exp/nbf/iat)
// without shared mutable nonce state. PKCE is enabled on the scheme; the stub does not verify the
// verifier. Correlation and nonce cookies from the challenge are replayed on GET /signin-oidc.
// This path reproduced Invalid Entra token / missing iss: OpenIdConnectOptions deletes iss
// after TokenValidated. ClaimActions.Remove("iss") plus copying SecurityToken.Issuer keeps
// the pin on the principal so TryRead succeeds.
#endregion

namespace EntraOidcHandlerRoundTrip_;

internal class Callback_Given_
{
  [ExternalId("Microsoft Entra mints the tenant id.")]
  private static readonly Guid TrustedTenantId = Guid.Parse("00000000-0000-0000-0000-000000000001");
  [ExternalId("Microsoft Entra mints the object id (oid claim).")]
  private static readonly Guid ObjectId = Guid.Parse("bbbbbbbb-cccc-dddd-eeee-ffffffffffff");
  private static readonly string ClientId = Guid.Parse("f6d55605-aed5-4b5e-8b54-6260de4b323a").ToString("D");
  private const string ClientSecret = "test-client-secret";
  private const string AuthorizationEndpoint = "https://stub.example.test/oauth2/v2.0/authorize";
  private const string TokenEndpoint = "https://stub.example.test/oauth2/v2.0/token";

  [ExternalId("Microsoft Entra mints the tenant id.")]
  private static readonly Guid PartnerTenantId = Guid.Parse("11111111-2222-3333-4444-555555555555");
  private const string WorkAuthorize = "https://stub.example.test/organizations/authorize";
  private const string WorkToken = "https://stub.example.test/organizations/token";
  private static RSA? PartnerRsa;
  private static RSA? Rsa;
  private static RsaSecurityKey? SigningRsaSecurityKey;
  private static WebApplication? WebApplication;
  private static HttpClient? HttpClient;
  private static string? Issuer;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Callback_Given_>();

  public static async Task SetupOnce()
  {
    Issuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(TrustedTenantId));
    Rsa = RSA.Create(2048);
    SigningRsaSecurityKey = new RsaSecurityKey(Rsa) { KeyId = "stub-key" };
    StubOidcTokenHandler stubOidcTokenHandler = new(SigningRsaSecurityKey, ClientId, Issuer, TrustedTenantId, ObjectId);

    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(
      new WebApplicationOptions { EnvironmentName = Environments.Development });
    webApplicationBuilder.WebHost.UseTestServer();
    webApplicationBuilder.Logging.ClearProviders();
    webApplicationBuilder.Configuration.AddInMemoryCollection
    (
      new Dictionary<string, string?>
      {
        ["Authentication:Entra:Instance"] = "https://login.microsoftonline.com/",
        ["Authentication:Entra:TenantId"] = TrustedTenantId.ToString("D"),
        ["Authentication:Entra:ClientId"] = ClientId,
        ["Authentication:Entra:ClientSecret"] = ClientSecret,
        ["Authentication:Entra:CallbackPath"] = "/signin-oidc"
      }
    );

    webApplicationBuilder.Services.AddHttpContextAccessor();
    EntraChallenge_.EntraChallengeFixture.AddAccountServices(webApplicationBuilder.Services);
    webApplicationBuilder.Services.AddSingleton<ISiteSettingsStore, InMemorySiteSettingsStore>();
    webApplicationBuilder.Services.AddScoped<IEntraSignInPolicy, SiteSettingsEntraSignInPolicy>();
    webApplicationBuilder.Services.AddScoped<IBrowserSessionService, CookieBrowserSessionService>();
    webApplicationBuilder.Services.AddSingleton<CredentialUsageRecorder>();
    webApplicationBuilder.Services.AddScoped<EntraTicketProcessor>();
    webApplicationBuilder.Services.AddSingleton<IParkedEntraClaimsStore, InMemoryParkedEntraClaimsStore>();
    webApplicationBuilder.Services.AddScoped<IEntraChoiceTicketAccessor, HttpEntraChoiceTicketAccessor>();
    webApplicationBuilder.Services.AddOptions<EntraAuthenticationOptions>()
      .Bind(webApplicationBuilder.Configuration.GetSection(EntraAuthenticationOptions.SectionKey));

    AuthenticationBuilder authenticationBuilder = webApplicationBuilder.Services
      .AddAuthentication(IdentitySessionDefaults.Scheme)
      .AddCookie
      (
        IdentitySessionDefaults.Scheme,
        cookieAuthenticationOptions => cookieAuthenticationOptions.Cookie.Name = IdentitySessionDefaults.CookieName
      );
    EntraAuthenticationRegistration.AddNamedEntraScheme(authenticationBuilder, webApplicationBuilder.Configuration);
    webApplicationBuilder.Services.Configure<OpenIdConnectOptions>
    (
      EntraLinkDefaults.Scheme,
      openIdConnectOptions =>
      {
        openIdConnectOptions.RequireHttpsMetadata = false;
        openIdConnectOptions.BackchannelHttpHandler = stubOidcTokenHandler;
        openIdConnectOptions.Configuration = new OpenIdConnectConfiguration
        {
          AuthorizationEndpoint = AuthorizationEndpoint,
          TokenEndpoint = TokenEndpoint,
          Issuer = Issuer
        };
        openIdConnectOptions.Configuration.SigningKeys.Add(SigningRsaSecurityKey);
        openIdConnectOptions.TokenValidationParameters.IssuerSigningKey = SigningRsaSecurityKey;
        openIdConnectOptions.TokenValidationParameters.ValidateIssuerSigningKey = true;
        openIdConnectOptions.TokenValidationParameters.ValidAudience = ClientId;
      }
    );

    PartnerRsa = RSA.Create(2048);
    RsaSecurityKey partnerRsaSecurityKey = new(PartnerRsa) { KeyId = "partner" };
    string partnerIssuer = Encoding.UTF8.GetString(EntraIssuerMaterial.FromTenantId(PartnerTenantId));
    webApplicationBuilder.Services.Configure<OpenIdConnectOptions>("entra-organizations", openIdConnectOptions =>
    {
      openIdConnectOptions.Authority.ShouldBe("https://login.microsoftonline.com/organizations/v2.0");
      openIdConnectOptions.BackchannelHttpHandler = new StubOidcTokenHandler(partnerRsaSecurityKey,
        ClientId, partnerIssuer, PartnerTenantId, ObjectId) { Endpoint = WorkToken };
      openIdConnectOptions.Configuration = new OpenIdConnectConfiguration
      {
        AuthorizationEndpoint = WorkAuthorize,
        TokenEndpoint = WorkToken,
        Issuer = partnerIssuer
      };
      openIdConnectOptions.Configuration.SigningKeys.Add(partnerRsaSecurityKey);
    });

    webApplicationBuilder.Services.AddAuthorization();
    webApplicationBuilder.Services.AddFastEndpoints(endpointDiscoveryOptions =>
    {
      endpointDiscoveryOptions.DisableAutoDiscovery = true;
      endpointDiscoveryOptions.Assemblies = [typeof(ChallengeEntraEndpoint).Assembly];
      endpointDiscoveryOptions.Filter = type => type == typeof(ChallengeEntraEndpoint);
    });

    WebApplication = webApplicationBuilder.Build();
    WebApplication.UseAuthentication();
    WebApplication.UseAuthorization();
    WebApplication.UseFastEndpoints(config =>
    {
      config.Endpoints.RoutePrefix = null;
      config.Endpoints.AllowEmptyRequestDtos = true;
    });

    WebApplication.MapPost("/test/signin/{principalId:guid}", async (Guid principalId, IBrowserSessionService browserSessionService) =>
    {
      await browserSessionService.IssueAsync(PrincipalId.From(principalId), "Local", CancellationToken.None);
      return Results.NoContent();
    });
    await WebApplication.StartAsync();
    ISiteSettingsStore siteSettingsStore = WebApplication.Services.GetRequiredService<ISiteSettingsStore>();
    await siteSettingsStore.AddAsync(
      SiteSettings.Create(
        entraSignInEnabled: true,
        entraAllowBootstrap: true,
        passkeyPromptMode: PasskeyPromptMode.Soft,
        entraAcceptedTenants: [EntraAcceptedTenant.IdOnly(TrustedTenantId)]));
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

    PartnerRsa?.Dispose();
    Rsa?.Dispose();
    Rsa = null;
    SigningRsaSecurityKey = null;
  }

  public static async Task Signed_Id_Token_Through_Real_Handler_Should_Issue_Identity_Session()
  {
    HttpClient.ShouldNotBeNull();
    using HttpRequestMessage challengeHttpRequestMessage = new(
      HttpMethod.Get,
      "/api/identity/entra/challenge?mode=bootstrap&returnUrl=%2FProfile");
    HttpResponseMessage challengeHttpResponseMessage = await HttpClient.SendAsync(challengeHttpRequestMessage);
    challengeHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    challengeHttpResponseMessage.Headers.Location.ShouldNotBeNull();
    Uri locationUri = challengeHttpResponseMessage.Headers.Location!;
    QueryHelpers.ParseQuery(locationUri.Query)["scope"].ToString().ShouldBe("openid profile");
    locationUri.GetLeftPart(UriPartial.Path).ShouldBe(AuthorizationEndpoint);

    Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(locationUri.Query);
    query.TryGetValue("state", out StringValues stateStringValues).ShouldBeTrue();
    query.TryGetValue("nonce", out StringValues nonceStringValues).ShouldBeTrue();
    query.TryGetValue("code_challenge", out StringValues codeChallengeStringValues).ShouldBeTrue();
    codeChallengeStringValues.ToString().ShouldNotBeNullOrWhiteSpace();
    string state = stateStringValues.ToString();
    string nonce = nonceStringValues.ToString();
    state.ShouldNotBeNullOrWhiteSpace();
    nonce.ShouldNotBeNullOrWhiteSpace();

    string cookieHeader = CookieHeaderFrom(challengeHttpResponseMessage);
    cookieHeader.ShouldContain(".AspNetCore.Correlation", Case.Sensitive);
    cookieHeader.ShouldContain(".AspNetCore.OpenIdConnect.Nonce", Case.Sensitive);

    using HttpRequestMessage callbackHttpRequestMessage = new(
      HttpMethod.Get,
      $"/signin-oidc?code={Uri.EscapeDataString(nonce)}&state={Uri.EscapeDataString(state)}");
    callbackHttpRequestMessage.Headers.TryAddWithoutValidation("Cookie", cookieHeader);
    HttpResponseMessage callbackHttpResponseMessage = await HttpClient.SendAsync(callbackHttpRequestMessage);
    string body = await callbackHttpResponseMessage.Content.ReadAsStringAsync();
    callbackHttpResponseMessage.StatusCode.ShouldBe(
      HttpStatusCode.Redirect,
      $"Expected choose-page redirect after real OIDC ticket. Body: {body}");
    callbackHttpResponseMessage.Headers.Location.ShouldNotBeNull();
    callbackHttpResponseMessage.Headers.Location!.ToString().ShouldStartWith(EntraChoiceCookie.ChoosePath);
    callbackHttpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues).ShouldBeTrue();
    setCookieValues.ShouldNotBeNull();
    setCookieValues.ShouldContain(
      value => value.Contains(EntraChoiceCookie.CookieName, StringComparison.Ordinal));
    await VerifyLinkAndSignInAsync();
  }

  private static async Task VerifyLinkAndSignInAsync()
  {
    HttpClient httpClient = HttpClient.ShouldNotBeNull();
    IPrincipalStore principalStore = WebApplication!.Services.GetRequiredService<IPrincipalStore>();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);
    await principalStore.AddCredentialAsync(Credential.Create(principal.Id, CredentialType.EntraAccount,
      EntraAccountHandle.Encode(TrustedTenantId, Guid.NewGuid()), EntraIssuerMaterial.FromTenantId(TrustedTenantId), "Microsoft 365"));
    string session = await EntraChallenge_.EntraChallengeFixture.SignInAsync(httpClient, principal.Id);

    async Task<HttpResponseMessage> RoundTripAsync(string mode, bool sendSession)
    {
      using HttpRequestMessage challengeHttpRequestMessage = new(HttpMethod.Get, $"/api/identity/entra/challenge?mode={mode}&returnUrl=%2FSettings");
      if (mode == "link")
      {
        challengeHttpRequestMessage.Headers.TryAddWithoutValidation("Cookie", session);
      }

      HttpResponseMessage redirectHttpResponseMessage = await httpClient.SendAsync(challengeHttpRequestMessage);
      Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(redirectHttpResponseMessage.Headers.Location!.Query);
      query["prompt"].ToString().ShouldBe("select_account");
      using HttpRequestMessage callbackHttpRequestMessage = new(HttpMethod.Get,
        $"/signin-oidc?code={Uri.EscapeDataString(query["nonce"].ToString())}&state={Uri.EscapeDataString(query["state"].ToString())}");
      callbackHttpRequestMessage.Headers.TryAddWithoutValidation("Cookie", CookieHeaderFrom(redirectHttpResponseMessage) + (sendSession ? "; " + session : ""));
      return await httpClient.SendAsync(callbackHttpRequestMessage);
    }

    (await RoundTripAsync("link", false)).Headers.Location!.OriginalString.ShouldBe("/Settings?link=sessionchanged");
    (await RoundTripAsync("link", true)).StatusCode.ShouldBe(HttpStatusCode.Redirect);
    (await principalStore.ListCredentialsAsync(principal.Id)).Count.ShouldBe(2);
    HttpResponseMessage signedInHttpResponseMessage = await RoundTripAsync("bootstrap", false);
    signedInHttpResponseMessage.Headers.Location!.ToString().ShouldBe("/Settings");
    CookieHeaderFrom(signedInHttpResponseMessage).ShouldContain(IdentitySessionDefaults.CookieName);
  }

  public static async Task Saved_Policy_Selects_The_Next_Exchange_And_Rechecks_The_Current_List()
  {
    ISiteSettingsStore siteSettingsStore = WebApplication!.Services.GetRequiredService<ISiteSettingsStore>();
    async Task SaveAsync(bool partner, bool confirmed, bool any = false)
    {
      SiteSettings siteSettings = (await siteSettingsStore.GetAsync()).ShouldNotBeNull();
      siteSettings.ReplaceEntraTenantAcceptance(any ? EntraTenantAcceptanceMode.Any : EntraTenantAcceptanceMode.Restricted,
        partner ? [EntraAcceptedTenant.IdOnly(PartnerTenantId)] : []);
      siteSettings.ConfirmWorkAccountRegistration(confirmed ? ClientId : null);
      await siteSettingsStore.UpdateAsync(siteSettings);
    }

    async Task<HttpRequestMessage> StartAsync(string endpoint)
    {
      using HttpResponseMessage redirectHttpResponseMessage = await HttpClient!.GetAsync("/api/identity/entra/challenge?mode=bootstrap");
      Uri locationUri = redirectHttpResponseMessage.Headers.Location.ShouldNotBeNull();
      locationUri.GetLeftPart(UriPartial.Path).ShouldBe(endpoint);
      Dictionary<string, StringValues> query = QueryHelpers.ParseQuery(locationUri.Query);
      HttpRequestMessage callbackHttpRequestMessage = new(HttpMethod.Get,
        $"/signin-oidc?code={Uri.EscapeDataString(query["nonce"].ToString())}&state={Uri.EscapeDataString(query["state"].ToString())}");
      callbackHttpRequestMessage.Headers.TryAddWithoutValidation("Cookie", CookieHeaderFrom(redirectHttpResponseMessage));
      return callbackHttpRequestMessage;
    }

    await SaveAsync(true, false);
    using HttpRequestMessage homeHttpRequestMessage = await StartAsync(AuthorizationEndpoint);
    await SaveAsync(true, true);
    (await HttpClient!.SendAsync(homeHttpRequestMessage)).StatusCode.ShouldBe(HttpStatusCode.Redirect);
    using HttpRequestMessage partnerHttpRequestMessage = await StartAsync(WorkAuthorize);
    (await HttpClient.SendAsync(partnerHttpRequestMessage)).StatusCode.ShouldBe(HttpStatusCode.Redirect);
    await SaveAsync(false, true, true);
    using HttpRequestMessage anyHttpRequestMessage = await StartAsync(WorkAuthorize);
    await SaveAsync(false, true);
    (await HttpClient.SendAsync(anyHttpRequestMessage)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    using HttpRequestMessage restoredHttpRequestMessage = await StartAsync(AuthorizationEndpoint);
    await SaveAsync(false, false);
  }

  private static string CookieHeaderFrom(HttpResponseMessage httpResponseMessage)
  {
    httpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues).ShouldBeTrue();
    setCookieValues.ShouldNotBeNull();
    return string.Join(
      "; ",
      setCookieValues.Select(setCookie => setCookie.Split(';', 2)[0]));
  }

  internal sealed class StubOidcTokenHandler : HttpMessageHandler
  {
    internal string Endpoint { get; init; } = TokenEndpoint;
    internal string Scope { get; set; } = "openid profile";
    internal string? TenantOverride { get; set; }
    private readonly RsaSecurityKey SigningKeyValueRsaSecurityKey;
    private readonly string Audience;
    private readonly string TokenIssuer;
    [ExternalId("Microsoft Entra mints the tenant id.")]
    private readonly Guid TenantId;
    [ExternalId("Microsoft Entra mints the object id (oid claim).")]
    private readonly Guid TokenObjectId;

    public StubOidcTokenHandler
    (
      RsaSecurityKey signingRsaSecurityKey,
      string audience,
      string tokenIssuer,
      [ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId,
      [ExternalId("Microsoft Entra mints the object id (oid claim).")] Guid tokenObjectId
    )
    {
      SigningKeyValueRsaSecurityKey = signingRsaSecurityKey;
      Audience = audience;
      TokenIssuer = tokenIssuer;
      TenantId = tenantId;
      TokenObjectId = tokenObjectId;
    }

    protected override async Task<HttpResponseMessage> SendAsync
    (
      HttpRequestMessage request,
      CancellationToken cancellationToken
    )
    {
      if (request.RequestUri is null
        || !string.Equals(request.RequestUri.AbsoluteUri, Endpoint, StringComparison.Ordinal)
        || request.Method != HttpMethod.Post
        || request.Content is null)
      {
        return new HttpResponseMessage(HttpStatusCode.NotFound);
      }

      string form = await request.Content.ReadAsStringAsync(cancellationToken);
      Dictionary<string, StringValues> fields = QueryHelpers.ParseQuery(form);
      string nonce = fields.TryGetValue("code", out StringValues codeStringValues)
        ? codeStringValues.ToString()
        : "";
      if (string.IsNullOrWhiteSpace(nonce))
      {
        return new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
          Content = new StringContent("""{"error":"invalid_grant"}""", Encoding.UTF8, "application/json")
        };
      }

      string idToken = CreateIdToken(nonce);
      string json =
        $"{{\"token_type\":\"Bearer\",\"scope\":\"{Scope}\",\"expires_in\":3600,\"access_token\":\"not-used\",\"id_token\":\"{idToken}\"}}";
      return new HttpResponseMessage(HttpStatusCode.OK)
      {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
      };
    }

    private string CreateIdToken(string nonce)
    {
      DateTime utcNow = DateTime.UtcNow;
      JsonWebTokenHandler jsonWebTokenHandler = new() { MapInboundClaims = false };
      SecurityTokenDescriptor securityTokenDescriptor = new()
      {
        Issuer = TokenIssuer,
        Audience = Audience,
        SigningCredentials = new SigningCredentials(SigningKeyValueRsaSecurityKey, SecurityAlgorithms.RsaSha256),
        Claims = new Dictionary<string, object>
        {
          ["tid"] = TenantOverride ?? TenantId.ToString("D"),
          ["oid"] = TokenObjectId.ToString("D"),
          ["sub"] = TokenObjectId.ToString("D"),
          ["name"] = "Test User",
          ["preferred_username"] = "user@example.com",
          ["ver"] = "2.0",
          ["nonce"] = nonce
        },
        NotBefore = utcNow.AddMinutes(-1),
        IssuedAt = utcNow,
        Expires = utcNow.AddMinutes(10)
      };
      return jsonWebTokenHandler.CreateToken(securityTokenDescriptor);
    }
  }
}
