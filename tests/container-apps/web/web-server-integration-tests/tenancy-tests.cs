#region Purpose
// Exercise document selection independently of membership and grant authorization.
#endregion

namespace TimeWarp.Architecture.Tenancy_;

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
