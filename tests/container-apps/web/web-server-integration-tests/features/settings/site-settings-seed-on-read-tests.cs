#region Purpose
// HTTP proof that an emptied site-settings store re-seeds on the next read and boot still logs drift.
#endregion

#region Design
// Stands in for `dev db reset` while web-server keeps running. The test host registers a
// keyed SeedOnReadSiteSettingsStore.InnerStoreKey store it can empty, so the production decorator
// and hosted service run unchanged over it. The store starts with EntraAllowBootstrap true against
// configuration false, so the boot seed must log the AllowBootstrap drift warning. Options are
// pinned with PostConfigure so developer user secrets cannot change the expected seed values.
#endregion

namespace SiteSettingsSeedOnRead_;

using GetSignInMethods = TimeWarp.Architecture.Features.Identity.GetSignInMethods;
using static TimeWarp.Architecture.Web.Server.Integration.Tests.Features.Identity.Infrastructure.CredentialCeremonyHelpers;

internal class Given_Emptied_Store_
{
  private static readonly EmptiableSiteSettingsStore StoreEmptiableSiteSettingsStore = new();
  private static readonly CapturingLoggerProvider LogsCapturingLoggerProvider = new();
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Given_Emptied_Store_>();

  public static async Task SetupOnce()
  {
    await StoreEmptiableSiteSettingsStore.AddAsync(SiteSettings.Create(false, true, PasskeyPromptMode.Required));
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

  public static Task Boot_Should_Log_AllowBootstrap_Drift()
  {
    LogsCapturingLoggerProvider.Messages.ShouldContain(message =>
      message.Contains("EntraAllowBootstrap is True", StringComparison.Ordinal)
      && message.Contains("dev entra reseed", StringComparison.Ordinal));
    return Task.CompletedTask;
  }

  public static async Task Settings_Get_Should_Return_Seeded_Values_Not_503()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await using (AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope())
    {
      IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
      await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.Member]);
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
    settingsResponse.EntraSignInEnabled.ShouldBeFalse();
    settingsResponse.EntraAllowBootstrap.ShouldBeFalse();
    settingsResponse.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Soft);
    settingsResponse.Version.ShouldBe(0);
  }

  public static async Task Offered_Should_Reseed_The_Deleted_Row()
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
    offeredResponse.Methods.ShouldNotContain(SignInMethod.Microsoft365);
    SiteSettings? seededSiteSettings = await StoreEmptiableSiteSettingsStore.GetAsync();
    seededSiteSettings.ShouldNotBeNull();
    seededSiteSettings.EntraAllowBootstrap.ShouldBeFalse();
    seededSiteSettings.PasskeyPromptMode.ShouldBe(PasskeyPromptMode.Soft);
  }

  private static void ConfigureWeb(IServiceCollection serviceCollection)
  {
    serviceCollection.AddKeyedSingleton<ISiteSettingsStore>(SeedOnReadSiteSettingsStore.InnerStoreKey, StoreEmptiableSiteSettingsStore);
    serviceCollection.PostConfigure<EntraAuthenticationOptions>(options =>
    {
      options.AllowBootstrap = false;
      options.ReseedSiteSettings = false;
    });
    serviceCollection.AddSingleton<ILoggerProvider>(LogsCapturingLoggerProvider);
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

  private sealed class CapturingLoggerProvider : ILoggerProvider
  {
    private readonly List<string> Captured = [];

    public IReadOnlyList<string> Messages
    {
      get
      {
        lock (Captured)
        {
          return [.. Captured];
        }
      }
    }

    public ILogger CreateLogger(string categoryName) => new CapturingLogger(this);

    public void Dispose() { }

    private sealed class CapturingLogger(CapturingLoggerProvider ownerCapturingLoggerProvider) : ILogger
    {
      public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

      public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

      public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
      {
        if (!IsEnabled(logLevel))
        {
          return;
        }

        lock (ownerCapturingLoggerProvider.Captured)
        {
          ownerCapturingLoggerProvider.Captured.Add(formatter(state, exception));
        }
      }
    }
  }
}
