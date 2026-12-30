#region Purpose
// Shared host builder and request helpers for the Entra challenge test classes. Builds an isolated
// TestServer with FakeEntraHandler so each class owns its host and the arrange code lives once.
#endregion

#region Design
// Isolated TestServer (not the full web-server HostGraph) with FakeEntraHandler standing in for
// OpenIdConnect. Challenge immediately completes the ticket via EntraTicketHttp using tid/oid/iss
// from test headers. CredentialUsageRecorder is registered as the singleton the real host's
// InMemoryIdentityStoresModule provides, so a test can assert the last-used stamp end-to-end
// The settings row is Restricted and lists both trusted tenants; options.ClientId wires Microsoft 365 and
// options.TenantId is the OIDC authority (and, as a GUID, the home tenant). Each test class calls StartAsync in its SetupOnce and owns that host.
#endregion

namespace EntraChallenge_;

internal static class EntraChallengeFixture
{
  public const string TenantIdHeader = FakeEntraHeaders.TenantId;
  public const string ObjectIdHeader = FakeEntraHeaders.ObjectId;

  [ExternalId("Microsoft Entra mints the tenant id.")]
  public static readonly Guid TrustedTenantId = Guid.Parse("00000000-0000-0000-0000-000000000001");
  [ExternalId("Microsoft Entra mints the tenant id.")]
  public static readonly Guid PartnerTenantId = Guid.Parse("00000000-0000-0000-0000-000000000002");
  [ExternalId("Microsoft Entra mints the tenant id.")]
  public static readonly Guid UntrustedTenantId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

  public static void AddAccountServices(IServiceCollection serviceCollection)
  {
    serviceCollection.AddSingleton<IPrincipalStore, InMemoryPrincipalStore>();
    serviceCollection.AddSingleton<IPrincipalRoleStore, InMemoryPrincipalRoleStore>();
    serviceCollection.AddSingleton<MemoryMergeBoundary>();
    serviceCollection.AddSingleton<IMergeBoundary>(serviceProvider => serviceProvider.GetRequiredService<MemoryMergeBoundary>());
    serviceCollection.AddScoped<IAccountMergeStep, RoleMergeStep>();
    serviceCollection.AddScoped<AccountMerger>();
  }

  public static async Task<WebApplication> StartAsync(TimeProvider? timeProvider = null, Action<IServiceCollection>? configureServices = null)
  {
    WebApplicationBuilder webApplicationBuilder = WebApplication.CreateBuilder(
      new WebApplicationOptions { EnvironmentName = Environments.Development });
    webApplicationBuilder.WebHost.UseTestServer();
    webApplicationBuilder.Logging.ClearProviders();

    webApplicationBuilder.Services.AddHttpContextAccessor();
    webApplicationBuilder.Services.AddLogging();
    AddAccountServices(webApplicationBuilder.Services);
    webApplicationBuilder.Services.AddSingleton<ISiteSettingsStore, InMemorySiteSettingsStore>();
    webApplicationBuilder.Services.AddScoped<IEntraSignInPolicy, SiteSettingsEntraSignInPolicy>();
    webApplicationBuilder.Services.AddScoped<IBrowserSessionService, CookieBrowserSessionService>();
    webApplicationBuilder.Services.AddSingleton<CredentialUsageRecorder>();
    webApplicationBuilder.Services.AddScoped<EntraTicketProcessor>();
    webApplicationBuilder.Services.AddSingleton<IParkedEntraClaimsStore>(new InMemoryParkedEntraClaimsStore(timeProvider));
    webApplicationBuilder.Services.AddScoped<TimeWarp.Architecture.Features.Identity.Application.GetEntraMerge.Handler>();
    webApplicationBuilder.Services.AddScoped<IEntraChoiceTicketAccessor, HttpEntraChoiceTicketAccessor>();
    webApplicationBuilder.Services.AddScoped<TimeWarp.Architecture.Features.Identity.Application.CompleteEntraBootstrapCreate.Handler>();
    webApplicationBuilder.Services.Configure<EntraAuthenticationOptions>(entraAuthenticationOptions =>
    {
      entraAuthenticationOptions.ClientId = "11111111-1111-1111-1111-111111111111";
      entraAuthenticationOptions.TenantId = TrustedTenantId.ToString("D");
    });

    webApplicationBuilder.Services
      .AddAuthentication(IdentitySessionDefaults.Scheme)
      .AddCookie
      (
        IdentitySessionDefaults.Scheme,
        cookieAuthenticationOptions =>
        {
          cookieAuthenticationOptions.Cookie.Name = IdentitySessionDefaults.CookieName;
          cookieAuthenticationOptions.Events.OnRedirectToLogin = redirectContext =>
          {
            redirectContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
          };
        }
      )
      .AddScheme<AuthenticationSchemeOptions, FakeEntraHandler>(EntraLinkDefaults.Scheme, _ => { });

    webApplicationBuilder.Services.AddAuthorization();
    webApplicationBuilder.Services.AddFastEndpoints(endpointDiscoveryOptions =>
    {
      endpointDiscoveryOptions.DisableAutoDiscovery = true;
      endpointDiscoveryOptions.Assemblies = [typeof(ChallengeEntraEndpoint).Assembly];
      endpointDiscoveryOptions.Filter = type => type == typeof(ChallengeEntraEndpoint) || type == typeof(ConfirmEntraMergeEndpoint);
    });

    configureServices?.Invoke(webApplicationBuilder.Services);
    WebApplication webApplication = webApplicationBuilder.Build();
    webApplication.UseAuthentication();
    webApplication.UseAuthorization();
    webApplication.UseFastEndpoints(config =>
    {
      config.Endpoints.RoutePrefix = null;
      config.Endpoints.AllowEmptyRequestDtos = true;
    });
    webApplication.MapGet("/api/identity/entra/merge",
      async (TimeWarp.Architecture.Features.Identity.Application.GetEntraMerge.Handler handler, HttpContext httpContext) =>
        (await handler.Handle(new TimeWarp.Architecture.Features.Identity.GetEntraMerge.Query(), httpContext.RequestAborted)).AsT0);
    webApplication.MapPost
    (
      "/test/signin/{principalId:guid}",
      async (Guid principalId, IBrowserSessionService browserSessionService) =>
      {
        await browserSessionService.IssueAsync(PrincipalId.From(principalId), "test", CancellationToken.None);
        return Results.NoContent();
      }
    );
    webApplication.MapPost
    (
      "/api/identity/entra/choice/create",
      async (TimeWarp.Architecture.Features.Identity.Application.CompleteEntraBootstrapCreate.Handler handler, HttpContext httpContext) =>
      {
        OneOf<TimeWarp.Architecture.Features.Identity.CompleteEntraBootstrapCreate.Response, SharedProblemDetails> result =
          await handler.Handle(new TimeWarp.Architecture.Features.Identity.CompleteEntraBootstrapCreate.Command(), httpContext.RequestAborted);
        if (result.IsT1)
        {
          httpContext.Response.StatusCode = result.AsT1.Status ?? StatusCodes.Status400BadRequest;
          await httpContext.Response.WriteAsJsonAsync(
            result.AsT1,
            ContractSerializationDefaults.JsonSerializerOptions,
            httpContext.RequestAborted);
          return;
        }

        await httpContext.Response.WriteAsJsonAsync(
          result.AsT0,
          ContractSerializationDefaults.JsonSerializerOptions,
          httpContext.RequestAborted);
      }
    );

    await webApplication.StartAsync();
    ISiteSettingsStore siteSettingsStore = webApplication.Services.GetRequiredService<ISiteSettingsStore>();
    await siteSettingsStore.AddAsync(
      SiteSettings.Create(
        entraSignInEnabled: true,
        entraAllowBootstrap: true,
        passkeyPromptMode: PasskeyPromptMode.Soft,
        entraAcceptedTenants: [EntraAcceptedTenant.IdOnly(TrustedTenantId), new EntraAcceptedTenant(PartnerTenantId, "south.example.test") { DisplayName = "Southridge Design" }]));

    return webApplication;
  }

  public static async Task<HttpResponseMessage> SendChallengeAsync
  (
    HttpClient? httpClient,
    string mode,
    [ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId,
    [ExternalId("Microsoft Entra mints the object id (oid claim).")] Guid objectId,
    string? cookie = null,
    string? preferredUsername = null,
    string? name = null
  )
  {
    httpClient.ShouldNotBeNull();
    using HttpRequestMessage httpRequestMessage = new(
      HttpMethod.Get,
      $"/api/identity/entra/challenge?mode={mode}&returnUrl=%2F");
    httpRequestMessage.Headers.TryAddWithoutValidation(TenantIdHeader, tenantId.ToString("D"));
    httpRequestMessage.Headers.TryAddWithoutValidation(ObjectIdHeader, objectId.ToString("D"));
    if (!string.IsNullOrEmpty(cookie))
    {
      httpRequestMessage.Headers.TryAddWithoutValidation("Cookie", cookie);
    }

    if (!string.IsNullOrEmpty(preferredUsername))
    {
      httpRequestMessage.Headers.TryAddWithoutValidation(FakeEntraHeaders.PreferredUsername, preferredUsername);
    }

    if (!string.IsNullOrEmpty(name))
    {
      httpRequestMessage.Headers.TryAddWithoutValidation(FakeEntraHeaders.Name, name);
    }

    return await httpClient.SendAsync(httpRequestMessage);
  }

  public static async Task<string> SignInAsync(HttpClient? httpClient, PrincipalId principalId)
  {
    httpClient.ShouldNotBeNull();
    HttpResponseMessage httpResponseMessage = await httpClient.PostAsync($"/test/signin/{principalId.Value:D}", content: null);
    httpResponseMessage.EnsureSuccessStatusCode();
    httpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues).ShouldBeTrue();
    string setCookie = setCookieValues.First(value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));
    return setCookie.Split(';', 2)[0];
  }

  public static async Task<SharedProblemDetails> ReadProblemAsync(HttpResponseMessage httpResponseMessage)
  {
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    SharedProblemDetails? sharedProblemDetails = System.Text.Json.JsonSerializer.Deserialize<SharedProblemDetails>(
      json,
      ContractSerializationDefaults.JsonSerializerOptions);
    sharedProblemDetails.ShouldNotBeNull();
    return sharedProblemDetails;
  }
}
