#region Purpose
// Exercise document selection independently of membership and grant authorization.
#endregion

#region Design
// The identity contracts are platform-wide in production. MarkGeneratedEndpoint adds the
// same metadata as [EndpointTenant] only in the test host, retaining each generated delegate,
// its policy and its real authentication handler. The generator suite checks marker emission.
#endregion

namespace TimeWarp.Architecture.Tenancy_;

using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using GetCurrentSession = TimeWarp.Architecture.Features.Identity.GetCurrentSession;

[TestTag("Integration")]
internal class Resolve_Given_Tenancy_
{
  private static readonly OrganizationId AlphaOrganizationId = OrganizationId.New();
  private static readonly OrganizationId BetaOrganizationId = OrganizationId.New();
  private static readonly PrincipalId CallerPrincipalId = PrincipalId.New();

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Resolve_Given_Tenancy_>();

  public static async Task Document_Should_RejectUnknownAndConflictingSelectorsBeforeRendering()
  {
#if (api)
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebWithApiAsync(configureWeb: Configure);
#else
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(configureWeb: Configure);
#endif
    HttpClient httpClient = hostGraph.WebTestServerApplication!.HttpClient;
    foreach ((string host, string path, string? expectedBase) in new (string, string, string?)[]
    {
      ("alpha.test", "/o/alpha/", "/o/alpha/"),
      ("alpha.test", "/o/beta", null),
      ("alpha.test", "/o/unknown", null),
      ("unknown.test", "/o/unknown", null),
      ("unknown.test", "/o/beta/", "/o/beta/"),
      ("alpha.test", "/", "/"),
      ("unknown.test", "/", "/")
    })
    {
      using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, path);
      httpRequestMessage.Headers.Host = host;
      httpRequestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));
      using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);
      string html = await httpResponseMessage.Content.ReadAsStringAsync();
      if (expectedBase is null)
      {
        httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        html.ShouldNotContain("<html");
        continue;
      }

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      html.ShouldContain($"<base href=\"{expectedBase}\"");
      html.ShouldContain("href=\"brand.css\"");
      html.ShouldContain("href=\"manifest.json\"");
    }

    using HttpRequestMessage forwardedHttpRequestMessage = new(HttpMethod.Get, "/o/beta/");
    forwardedHttpRequestMessage.Headers.Add("X-Forwarded-Host", "alpha.test:443");
    using HttpResponseMessage forwardedHttpResponseMessage = await httpClient.SendAsync(forwardedHttpRequestMessage);
    forwardedHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NotFound);

    foreach (string document in new[] { "brand.css", "brand.json", "manifest.json" })
    {
      using HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("/o/alpha/" + document);
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    static void Configure(IServiceCollection serviceCollection) =>
      serviceCollection.AddSingleton<ITenantDirectory>(new DirectoryStub());
  }

  public static async Task TenantSignIn_Should_ShareCookiesWithRootAndKeepChallengeBase()
  {
#if (api)
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebWithApiAsync(configureWeb: Configure);
#else
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(configureWeb: Configure);
#endif
    WebTestServerApplication webTestServerApplication = hostGraph.WebTestServerApplication!;
    using HttpClientHandler httpClientHandler = new() { AllowAutoRedirect = false, CheckCertificateRevocationList = true };
    using HttpClient httpClient = new(httpClientHandler) { BaseAddress = webTestServerApplication.HttpClient.BaseAddress };
    (string credentialId, string clientDataJson, string attestationObject) =
      await CredentialCeremonyHelpers.BuildPasskeyAttestationAsync(webTestServerApplication);
    using HttpResponseMessage registrationHttpResponseMessage = await httpClient.PostAsJsonAsync(
      "/o/alpha/" + CompletePasskeyRegistration.Command.RouteTemplate.TrimStart('/'),
      new CompletePasskeyRegistration.Command
      {
        CredentialId = credentialId,
        ClientDataJson = clientDataJson,
        AttestationObject = attestationObject
      }, ContractSerializationDefaults.JsonSerializerOptions);
    registrationHttpResponseMessage.EnsureSuccessStatusCode();
    httpClientHandler.CookieContainer.GetAllCookies().Single(cookie => cookie.Name == IdentitySessionDefaults.CookieName).Path.ShouldBe("/");
    GetCurrentSession.Response? sessionResponse = await httpClient.GetFromJsonAsync<GetCurrentSession.Response>(
      GetCurrentSession.Query.RouteTemplate, ContractSerializationDefaults.JsonSerializerOptions);
    sessionResponse.ShouldNotBeNull().IsAuthenticated.ShouldBeTrue();

    foreach (OrganizationId organizationId in new[] { BetaOrganizationId, AlphaOrganizationId })
    {
      using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, "/api/identity/credentials");
      httpRequestMessage.Headers.Add("X-Organization-Id", organizationId.ToString());
      using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);
      httpResponseMessage.StatusCode.ShouldBe(organizationId == AlphaOrganizationId ? HttpStatusCode.OK : HttpStatusCode.Forbidden);
    }

    SignOutBrowserSession.AntiforgeryToken? antiforgeryToken =
      await httpClient.GetFromJsonAsync<SignOutBrowserSession.AntiforgeryToken>("/o/alpha" + SignOutBrowserSession.AntiforgeryTokenPath);
    antiforgeryToken.ShouldNotBeNull();
    httpClientHandler.CookieContainer.GetAllCookies().Single(cookie => cookie.Name.StartsWith(".AspNetCore.Antiforgery.", StringComparison.Ordinal)).Path.ShouldBe("/");
    using FormUrlEncodedContent formUrlEncodedContent = new([new(antiforgeryToken.FormFieldName, antiforgeryToken.RequestToken)]);
    using HttpResponseMessage signOutHttpResponseMessage = await httpClient.PostAsync(SignOutBrowserSession.Path, formUrlEncodedContent);
    signOutHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.SeeOther);
    using HttpResponseMessage challengeHttpResponseMessage = await httpClient.GetAsync("/o/alpha/Settings?tab=one");
    challengeHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    challengeHttpResponseMessage.Headers.Location!.OriginalString.ShouldBe("/o/alpha/Login?returnUrl=%2Fo%2Falpha%2FSettings%3Ftab%3Done");

    static void Configure(IServiceCollection serviceCollection)
    {
      serviceCollection.AddSingleton<ITenantDirectory>(new DirectoryStub());
      serviceCollection.AddSingleton<ITenantMembership, AlphaMembership>();
      serviceCollection.AddSingleton<IAuthorizationMiddlewareResultHandler, MarkGeneratedEndpoint>();
    }
  }

  public static async Task GeneratedEndpoints_Should_UseValidatedAgentGrantOnEachHost()
  {
    using AgentKeyPair agentKeyPair = AgentKeyPair.Generate();
#if (api)
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebWithApiAsync(configureApi: Configure, configureWeb: Configure);
    await CheckAsync(hostGraph.ApiTestServerApplication!.HttpClient, hostGraph.ApiTestServerApplication.WebApplicationHost.ServiceProvider, "/api/agent/bearer/me");
#else
    await using HostGraph hostGraph = await HostGraphFactory.CreateWebAsync(configureWeb: Configure);
#endif
    await CheckAsync(hostGraph.WebTestServerApplication!.HttpClient, hostGraph.WebTestServerApplication.WebApplicationHost.ServiceProvider, "/api/identity/agent/me");

    static void Configure(IServiceCollection serviceCollection)
    {
      serviceCollection.AddSingleton<IAgentTokenStore, GrantStore>();
      serviceCollection.AddSingleton<ITenantMembership, AlphaMembership>();
      serviceCollection.AddSingleton<IAuthorizationMiddlewareResultHandler, MarkGeneratedEndpoint>();
    }

    async Task CheckAsync(HttpClient httpClient, IServiceProvider serviceProvider, string path)
    {
      await using AsyncServiceScope asyncServiceScope = serviceProvider.CreateAsyncScope();
      IPrincipalStore principalStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>();
      Principal principal = Principal.Create(PrincipalKind.Agent);
      principal.RecordCredentialAttached();
      await principalStore.AddPrincipalAsync(principal);
      Credential credential = Credential.Create(principal.Id, CredentialType.AgentKey, RandomNumberGenerator.GetBytes(32), RandomNumberGenerator.GetBytes(32), "agent");
      await principalStore.AddCredentialAsync(credential);
      GrantStore grantStore = (GrantStore)serviceProvider.GetRequiredService<IAgentTokenStore>();
      grantStore.AgentTokenGrant = new AgentTokenGrant(principal.Id, credential.Id, [AgentScopes.IdentityRead],
        DateTimeOffset.UtcNow.AddMinutes(15), agentKeyPair.PublicEcP256Jwk.Thumbprint);
      Uri requestUri = new(httpClient.BaseAddress!, path);
      foreach ((string token, OrganizationId? headerOrganizationId, HttpStatusCode expectedHttpStatusCode) in new (string, OrganizationId?, HttpStatusCode)[]
      {
        ("bound", null, HttpStatusCode.OK),
        ("unbound", AlphaOrganizationId, HttpStatusCode.Forbidden),
        ("bound", BetaOrganizationId, HttpStatusCode.Forbidden)
      })
      {
        using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, requestUri);
        httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        httpRequestMessage.Headers.Add(DPoPProof.HeaderName, DPoPProof.Create(agentKeyPair, "GET", DPoPProof.Htu(requestUri), token));
        if (headerOrganizationId.HasValue)
        {
          httpRequestMessage.Headers.Add("X-Organization-Id", headerOrganizationId.ToString());
        }

        using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);
        httpResponseMessage.StatusCode.ShouldBe(expectedHttpStatusCode, path + " " + token);
        if (expectedHttpStatusCode == HttpStatusCode.OK)
        {
          httpResponseMessage.Headers.GetValues("X-Test-Organization").Single().ShouldBe(AlphaOrganizationId.ToString());
        }
      }
    }
  }

  private sealed class GrantStore : IAgentTokenStore
  {
    public AgentTokenGrant AgentTokenGrant { get; set; } = null!;

    public AgentTokenGrant? Validate(string token) => token switch
    {
      "bound" => AgentTokenGrant with { OrganizationId = AlphaOrganizationId },
      "unbound" => AgentTokenGrant,
      _ => null
    };

    public string Issue(PrincipalId principalId, CredentialId credentialId, IReadOnlyCollection<string> scopes,
      TimeSpan lifetime, string confirmationThumbprint, AgentTokenDelegation? agentTokenDelegation = null) =>
      throw new NotSupportedException();
  }

  private sealed class AlphaMembership : ITenantMembership
  {
    public ValueTask<bool> ContainsAsync(PrincipalId principalId, OrganizationId organizationId, CancellationToken cancellationToken) =>
      new(organizationId == AlphaOrganizationId);
  }

  private sealed class MarkGeneratedEndpoint : IAuthorizationMiddlewareResultHandler
  {
    private readonly AuthorizationMiddlewareResultHandler DefaultAuthorizationMiddlewareResultHandler = new();

    public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
      if (context.Request.Path.Value is not ("/api/identity/credentials" or "/api/identity/agent/me" or "/api/agent/bearer/me"))
      {
        return DefaultAuthorizationMiddlewareResultHandler.HandleAsync(next, context, policy, authorizeResult);
      }

      Microsoft.AspNetCore.Http.Endpoint endpoint = context.GetEndpoint()!;
      context.SetEndpoint(new Microsoft.AspNetCore.Http.Endpoint(endpoint.RequestDelegate,
        new EndpointMetadataCollection([.. endpoint.Metadata, new TenantEndpointAttribute()]), endpoint.DisplayName));
      context.Response.OnStarting(() =>
      {
        if (context.Response.StatusCode == StatusCodes.Status200OK)
        {
          context.Response.Headers["X-Test-Organization"] = context.RequestServices.GetRequiredService<TenantContext>().OrganizationId.ToString();
        }

        return Task.CompletedTask;
      });
      return DefaultAuthorizationMiddlewareResultHandler.HandleAsync(next, context, policy, authorizeResult);
    }
  }

  public static async Task Endpoint_Should_RequireMembershipOrBoundGrant()
  {
    (await InvokeAsync(null)).ShouldBeNull();
    (await InvokeAsync(" ")).ShouldBeNull();
    (await InvokeAsync(AlphaOrganizationId.ToString(), membership: false)).ShouldBeNull();
    (await InvokeAsync(BetaOrganizationId.ToString())).ShouldBeNull();
    (await InvokeAsync(AlphaOrganizationId.ToString())).ShouldBe(AlphaOrganizationId);
    (await InvokeAsync(AlphaOrganizationId.ToString(), grant: true)).ShouldBeNull();
    (await InvokeAsync(BetaOrganizationId.ToString(), grant: true, organizationId: AlphaOrganizationId)).ShouldBeNull();
    (await InvokeAsync(null, grant: true, organizationId: AlphaOrganizationId)).ShouldBe(AlphaOrganizationId);
  }

  public static Task BackgroundAndDrafts_Should_IsolateOrganization()
  {
    TenantContext tenantContext = new();
    Should.Throw<InvalidOperationException>(() => tenantContext.OrganizationId);
    Should.Throw<InvalidOperationException>(() => tenantContext.BindBackground(new TenantPayload(default)));
    tenantContext.BindBackground(new TenantPayload(AlphaOrganizationId));
    tenantContext.OrganizationId.ShouldBe(AlphaOrganizationId);
    TimeWarp.Architecture.Features.Applications.FormDraftState.StorageKey("edit", AlphaOrganizationId.ToString()).ShouldNotBe(TimeWarp.Architecture.Features.Applications.FormDraftState.StorageKey("edit", BetaOrganizationId.ToString()));
    TimeWarp.Architecture.Features.Applications.FormDraftState.StorageKey("edit", null).ShouldBe("edit");
    BrandThemeScript.Render(new BrandOptions(), true).ShouldNotContain("localStorage.setItem");
    return Task.CompletedTask;
  }

  private static async Task<OrganizationId?> InvokeAsync(string? header, bool membership = true, bool grant = false, OrganizationId? organizationId = null)
  {
    ServiceCollection serviceCollection = new();
    serviceCollection.AddTenancy();
    if (membership)
    {
      serviceCollection.AddSingleton<ITenantMembership>(new DirectoryStub());
    }

    await using ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
    ApplicationBuilder applicationBuilder = new(serviceProvider);
    applicationBuilder.UseTenantEndpoints();
    OrganizationId? resultOrganizationId = null;
    applicationBuilder.Run(httpContext =>
    {
      resultOrganizationId = httpContext.RequestServices.GetRequiredService<TenantContext>().OrganizationId;
      return Task.CompletedTask;
    });
    DefaultHttpContext defaultHttpContext = new() { RequestServices = serviceProvider };
    defaultHttpContext.SetEndpoint(new Microsoft.AspNetCore.Http.Endpoint(null, new EndpointMetadataCollection(new TenantEndpointAttribute()), "tenant"));
    defaultHttpContext.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("timewarp:principal_id", CallerPrincipalId.ToString())], "test"));
    if (header is not null)
    {
      defaultHttpContext.Request.Headers["X-Organization-Id"] = header;
    }

    if (grant)
    {
      serviceProvider.GetRequiredService<TenantContext>().BindGrant(organizationId);
    }

    await applicationBuilder.Build()(defaultHttpContext);
    return resultOrganizationId;
  }

  private sealed class DirectoryStub : ITenantDirectory, ITenantMembership
  {
    public ValueTask<OrganizationId?> FindSlugAsync(string slug, CancellationToken cancellationToken) =>
      new(slug switch { "alpha" => AlphaOrganizationId, "beta" => BetaOrganizationId, _ => (OrganizationId?)null });

    public ValueTask<OrganizationId?> FindVerifiedHostAsync(string host, CancellationToken cancellationToken) =>
      new(host == "alpha.test" ? AlphaOrganizationId : (OrganizationId?)null);

    public ValueTask<bool> ContainsAsync(PrincipalId principalId, OrganizationId organizationId, CancellationToken cancellationToken) =>
      new(principalId == CallerPrincipalId && organizationId == AlphaOrganizationId);
  }
}
