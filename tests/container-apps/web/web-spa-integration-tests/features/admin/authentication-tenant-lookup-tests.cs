#region Purpose
// ResolveEntraTenant records the server tenant. The page merges that tenant into its command.
#endregion

#region Design
// In-proc SPA container, same mediator and state registrations as StaticRenderHost, with a
// scripted IWebServerApiService. The action is sent as its concrete type. The scripted
// response is the only tenant id the client stores: this test never calls Microsoft.
// The action does not edit a draft list. TryApplyLookedUpTenant and TryAddTenantId own the
// merge: a second domain for a tenant that already has one leaves the list unchanged, and a
// row with no domain takes the looked-up domain.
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

    await spaTestScope.Send(new SiteSettingsState.ResolveEntraTenantActionSet.Action("not a domain"));

    SiteSettingsState siteSettingsState = spaTestScope.Store.GetState<SiteSettingsState>();
    siteSettingsState.ResolvedEntraAcceptedTenant.ShouldBeNull();
    siteSettingsState.AcceptedTenantsMessage.ShouldBe("'not a domain' is not a domain name.");
    siteSettingsState.TenantLookupCount.ShouldBe(1);
    scriptedWebServer.Calls.ShouldBe(0);
  }

  public static Task Leave_The_List_When_The_Tenant_Is_Already_Listed()
  {
    EntraAcceptedTenant listedEntraAcceptedTenant = new(TenantId, "contoso.com");
    bool applied = AuthenticationPage.TryApplyLookedUpTenant(
      [listedEntraAcceptedTenant],
      new EntraAcceptedTenant(TenantId, "fabrikam.com"),
      out List<EntraAcceptedTenant> next,
      out string? message);

    applied.ShouldBeFalse();
    next.ShouldBe([listedEntraAcceptedTenant]);
    message.ShouldBe($"Tenant {TenantId:D} is already listed under contoso.com.");
    return Task.CompletedTask;
  }

  public static Task Fill_The_Domain_Of_A_Guid_Only_Row()
  {
    bool added = AuthenticationPage.TryAddTenantId(
      [],
      TenantId.ToString("D"),
      out List<EntraAcceptedTenant> idOnly,
      out string? addMessage);
    added.ShouldBeTrue();
    addMessage.ShouldBeNull();

    bool applied = AuthenticationPage.TryApplyLookedUpTenant(
      idOnly,
      new EntraAcceptedTenant(TenantId, "contoso.com"),
      out List<EntraAcceptedTenant> next,
      out string? message);

    applied.ShouldBeTrue();
    message.ShouldBeNull();
    next.ShouldBe([new EntraAcceptedTenant(TenantId, "contoso.com")]);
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
