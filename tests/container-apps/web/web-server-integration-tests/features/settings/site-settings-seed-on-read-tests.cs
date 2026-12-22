#region Purpose
// HTTP proof that an emptied site-settings store gets a default row on the next read, and that the row copies nothing from configuration.
#endregion

#region Design
// Stands in for `dev db reset` while web-server keeps running. The test host registers a
// keyed SeedOnReadSiteSettingsStore.InnerStoreKey store it can empty, so the production decorator
// and hosted service run unchanged over it. The seeded row is SiteSettings.Create(): Microsoft 365
// offered, bootstrap off, Restricted with an empty accepted list. The host is pinned with
// PostConfigure to a GUID TenantId, so a copy from configuration would show up as a non-empty
// stored list; instead that tenant is the home tenant, which the policy accepts and the response
// reports as ConfigurationHomeTenantId, while an unrelated tenant is refused. Options are pinned
// with PostConfigure so developer user secrets cannot change the expected values.
#endregion

namespace SiteSettingsSeedOnRead_;

using GetSignInMethods = TimeWarp.Architecture.Features.Identity.GetSignInMethods;
using static TimeWarp.Architecture.Web.Server.Integration.Tests.Features.Identity.Infrastructure.CredentialCeremonyHelpers;

internal class Given_Emptied_Store_
{
  [ExternalId("Microsoft Entra mints the tenant id.")]
  private static readonly Guid HomeTenantId = Guid.Parse("11111111-2222-3333-4444-555555555555");
  [ExternalId("Microsoft Entra mints the tenant id.")]
  private static readonly Guid OtherTenantId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
  private static readonly EmptiableSiteSettingsStore StoreEmptiableSiteSettingsStore = new();
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Given_Emptied_Store_>();

  public static async Task SetupOnce()
  {
#if(api)
    HostGraph = await HostGraphFactory.CreateWebWithApiAsync(configureWeb: ConfigureWeb);
#else
    HostGraph = await HostGraphFactory.CreateWebAsync(ConfigureWeb);
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  public static async Task Settings_Get_Should_Return_Default_Row_Not_503()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await using (AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope())
    {
      IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
      await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId]);
    }

    StoreEmptiableSiteSettingsStore.Clear();
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/settings");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    GetSiteSettings.Response settingsResponse =
      JsonSerializer.Deserialize<GetSiteSettings.Response>(
        await httpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetSiteSettings deserialized to null.");
    settingsResponse.EntraSignInEnabled.ShouldBeTrue();
    settingsResponse.EntraAllowBootstrap.ShouldBeFalse();
    settingsResponse.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Restricted);
    settingsResponse.EntraAcceptedTenants.ShouldBeEmpty("the home tenant is read from configuration, never copied into the stored list");
    settingsResponse.ConfigurationHomeTenantId.ShouldBe(HomeTenantId);
    settingsResponse.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Soft);
    settingsResponse.Version.ShouldBe(0);
  }

  public static async Task Offered_Should_Create_The_Deleted_Row_From_Defaults()
  {
    StoreEmptiableSiteSettingsStore.Clear();
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/identity/sign-in-methods");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    GetSignInMethods.Response? offeredResponse =
      JsonSerializer.Deserialize<GetSignInMethods.Response>(
        await httpResponseMessage.Content.ReadAsStringAsync(),
        ContractSerializationDefaults.JsonSerializerOptions);
    offeredResponse.ShouldNotBeNull();
    offeredResponse.Methods.ShouldContain(SignInMethod.Passkey);
    offeredResponse.Methods.ShouldNotContain(SignInMethod.Microsoft365, "Microsoft 365 is not wired: Authentication:Entra:ClientId is empty");
    SiteSettings? seededSiteSettings = await StoreEmptiableSiteSettingsStore.GetAsync();
    seededSiteSettings.ShouldNotBeNull();
    seededSiteSettings.EntraSignInEnabled.ShouldBeTrue();
    seededSiteSettings.EntraAllowBootstrap.ShouldBeFalse();
    seededSiteSettings.EntraTenantAcceptanceMode.ShouldBe(EntraTenantAcceptanceMode.Restricted);
    seededSiteSettings.EntraAcceptedTenants.ShouldBeEmpty();
    seededSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Soft);
  }

  public static async Task Policy_Should_Accept_Home_Tenant_And_Refuse_Another_Over_The_Seeded_Row()
  {
    StoreEmptiableSiteSettingsStore.Clear();
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    SiteSettingsEntraSignInPolicy siteSettingsEntraSignInPolicy = new(
      asyncServiceScope.ServiceProvider.GetRequiredService<ISiteSettingsStore>(),
      asyncServiceScope.ServiceProvider.GetRequiredService<IOptions<EntraAuthenticationOptions>>());

    EntraSignInDecision homeEntraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.SyncHit, HomeTenantId);
    EntraSignInDecision otherEntraSignInDecision = await siteSettingsEntraSignInPolicy.EvaluateAsync(EntraSignInMode.SyncHit, OtherTenantId);

    homeEntraSignInDecision.Allowed.ShouldBeTrue();
    otherEntraSignInDecision.Allowed.ShouldBeFalse();
    (await StoreEmptiableSiteSettingsStore.GetAsync())!.EntraAcceptedTenants.ShouldBeEmpty();
  }

  private static void ConfigureWeb(IServiceCollection serviceCollection)
  {
    serviceCollection.AddKeyedSingleton<ISiteSettingsStore>(SeedOnReadSiteSettingsStore.InnerStoreKey, StoreEmptiableSiteSettingsStore);
    serviceCollection.PostConfigure<EntraAuthenticationOptions>(entraAuthenticationOptions =>
    {
      entraAuthenticationOptions.ClientId = "";
      entraAuthenticationOptions.TenantId = HomeTenantId.ToString("D");
    });
  }

  private sealed class EmptiableSiteSettingsStore : ISiteSettingsStore
  {
    private InMemorySiteSettingsStore CurrentInMemorySiteSettingsStore = new();

    public void Clear() => CurrentInMemorySiteSettingsStore = new InMemorySiteSettingsStore();

    public Task<SiteSettings?> GetAsync(CancellationToken cancellationToken = default) =>
      CurrentInMemorySiteSettingsStore.GetAsync(cancellationToken);

    public Task AddAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default) =>
      CurrentInMemorySiteSettingsStore.AddAsync(siteSettings, cancellationToken);

    public Task UpdateAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default) =>
      CurrentInMemorySiteSettingsStore.UpdateAsync(siteSettings, cancellationToken);
  }
}
