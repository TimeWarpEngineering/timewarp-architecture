#region Purpose
// ResolveEntraTenant records the server tenant. The page merges that tenant into its command.
#endregion

#region Design
// In-proc SPA container, same mediator and state registrations as StaticRenderHost, with a
// scripted IWebServerApiService. The action is sent as its concrete type. The scripted
// response is the only tenant id the client stores: this test never calls Microsoft.
// The action leaves the draft untouched. Normalization merges missing details by id.
#endregion

namespace AuthenticationTenantLookup_;

[TestTag("Unit")]
internal class ResolveEntraTenant_Action_Should_
{
  [ExternalId("Microsoft Entra mints the tenant id.")]
  private static readonly Guid TenantId = Guid.Parse("11111111-2222-3333-4444-555555555555");

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<ResolveEntraTenant_Action_Should_>();

  public static async Task Store_The_Server_Tenant_Without_A_Draft_List()
  {
    ScriptedWebServer scriptedWebServer = new(new ResolveEntraTenant.Response(TenantId, "contoso.com"));
    await using ServiceProvider serviceProvider = Host(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(new ScopeHost(serviceProvider));

    await spaTestScope.Send(new SiteSettingsState.ResolveEntraTenantActionSet.Action("contoso.com"));

    SiteSettingsState siteSettingsState = spaTestScope.Store.GetState<SiteSettingsState>();
    siteSettingsState.ResolvedEntraAcceptedTenant.ShouldBe(new EntraAcceptedTenant(TenantId, "contoso.com"));
    siteSettingsState.AcceptedTenantsMessage.ShouldBeNull();
    siteSettingsState.TenantLookupCount.ShouldBe(1);
    siteSettingsState.SiteSettingsResponse.ShouldBeNull();
    scriptedWebServer.Calls.ShouldBe(1);
  }

  public static async Task Skip_The_Server_When_The_Domain_Is_Invalid()
  {
    ScriptedWebServer scriptedWebServer = new(new ResolveEntraTenant.Response(TenantId, "contoso.com"));
    await using ServiceProvider serviceProvider = Host(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(new ScopeHost(serviceProvider));

    await spaTestScope.Send(new SiteSettingsState.ResolveEntraTenantActionSet.Action(""));
    spaTestScope.Store.GetState<SiteSettingsState>().AcceptedTenantsMessage.ShouldBe("Enter a domain or organization ID.");
    await spaTestScope.Send(new SiteSettingsState.ResolveEntraTenantActionSet.Action("11111111-2222"));
    SiteSettingsState siteSettingsState = spaTestScope.Store.GetState<SiteSettingsState>();
    siteSettingsState.ResolvedEntraAcceptedTenant.ShouldBeNull();
    siteSettingsState.AcceptedTenantsMessage.ShouldBe("'11111111-2222' is not a domain or an organization ID.");
    siteSettingsState.TenantLookupCount.ShouldBe(2);
    scriptedWebServer.Calls.ShouldBe(0);
  }

  public static async Task Show_The_Lookup_Failure_At_The_Box()
  {
    ScriptedWebServer scriptedWebServer = new(new SharedProblemDetails
    {
      Status = 503, Title = "Organization lookup failed", Detail = "The lookup for 'contoso.com' did not complete. Try again."
    });
    await using ServiceProvider serviceProvider = Host(scriptedWebServer);
    using SpaTestScope spaTestScope = SpaTestScope.Create(new ScopeHost(serviceProvider));
    await spaTestScope.Send(new SiteSettingsState.ResolveEntraTenantActionSet.Action("contoso.com"));
    spaTestScope.Store.GetState<SiteSettingsState>().AcceptedTenantsMessage
      .ShouldBe("Organization lookup failed. The lookup for 'contoso.com' did not complete. Try again.");
  }

  public static Task Merge_Missing_Details_Without_Losing_The_Other_Field()
  {
    EntraAcceptedTenant namedEntraAcceptedTenant = new(TenantId, null) { DisplayName = "Contoso" };
    EntraAcceptedTenant domainEntraAcceptedTenant = new(TenantId, "contoso.com");
    EntraAcceptedTenant completeEntraAcceptedTenant = domainEntraAcceptedTenant with { DisplayName = "Contoso" };
    foreach (EntraAcceptedTenant[] entries in new[] { new[] { namedEntraAcceptedTenant, domainEntraAcceptedTenant }, new[] { domainEntraAcceptedTenant, namedEntraAcceptedTenant }, new[] { completeEntraAcceptedTenant, domainEntraAcceptedTenant } })
    {
      EntraTenantIds.TryNormalize(entries, out IReadOnlyList<EntraAcceptedTenant> normalized, out string? error).ShouldBeTrue();
      error.ShouldBeNull();
      normalized.Single().ShouldBe(completeEntraAcceptedTenant);
    }

    return Task.CompletedTask;
  }

  private static ServiceProvider Host(ScriptedWebServer scriptedWebServer)
  {
    ServiceCollection serviceCollection = StaticRenderHost.CreateServices();
    serviceCollection.AddScoped<IWebServerApiService>(_ => scriptedWebServer);
    return serviceCollection.BuildServiceProvider();
  }

  private sealed class ScopeHost(IServiceProvider serviceProvider) : ISpaTestApplication
  {
    public IServiceProvider ServiceProvider { get; } = serviceProvider;
  }

  private sealed class ScriptedWebServer(params object[] outcomes) : IWebServerApiService
  {
    public int Calls { get; private set; }

    public Task<OneOf<TResponse, FileResponse, SharedProblemDetails>> GetResponse<TResponse>(
      IApiRequest apiRequest,
      CancellationToken cancellationToken) where TResponse : class
    {
      ArgumentNullException.ThrowIfNull(apiRequest);
      cancellationToken.ThrowIfCancellationRequested();
      Calls++;
      object outcome = outcomes[Calls - 1];
      OneOf<TResponse, FileResponse, SharedProblemDetails> result = outcome switch
      {
        TResponse response => response,
        SharedProblemDetails sharedProblemDetails => sharedProblemDetails,
        _ => new SharedProblemDetails { Status = 500, Title = "No scripted outcome." }
      };
      return Task.FromResult(result);
    }
  }
}
