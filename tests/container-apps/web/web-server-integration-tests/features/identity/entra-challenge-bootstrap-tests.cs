#region Purpose
// Integration tests for the Entra bootstrap challenge mode (sync-hit, choose redirect, create).
#endregion

#region Design
// Host and request helpers are in EntraChallengeFixture. Unknown-handle bootstrap parks claims and
// 302s to /Login/Microsoft365/Choose (no principal). Create is exercised via the real
// CompleteEntraBootstrapCreate handler mapped on this host. Sync-hit asserts the last-used stamp
// One case switches the tenant row to Any and expects UntrustedTenantId to reach choose.
#endregion

namespace EntraChallenge_;

using static EntraChallenge_.EntraChallengeFixture;

internal class Challenge_Bootstrap_Given_
{
  private static WebApplication? WebApplication;
  private static HttpClient? HttpClient;
  private static IPrincipalStore? PrincipalStore;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Challenge_Bootstrap_Given_>();

  public static async Task SetupOnce()
  {
    WebApplication = await EntraChallengeFixture.StartAsync();
    HttpClient = WebApplication.GetTestClient();
    PrincipalStore = WebApplication.Services.GetRequiredService<IPrincipalStore>();
  }

  public static async Task CleanUpOnce()
  {
    HttpClient?.Dispose();
    HttpClient = null;
    PrincipalStore = null;
    if (WebApplication is not null)
    {
      await WebApplication.DisposeAsync();
      WebApplication = null;
    }
  }

  public static async Task Bootstrap_Untrusted_Tenant_Should_403()
  {
    HttpResponseMessage httpResponseMessage = await SendChallengeAsync("bootstrap", UntrustedTenantId, Guid.NewGuid());
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    SharedProblemDetails sharedProblemDetails = await ReadProblemAsync(httpResponseMessage);
    sharedProblemDetails.Title.ShouldBe("Untrusted tenant");
  }

  public static async Task Bootstrap_Any_Mode_Untrusted_Tenant_Should_Redirect_To_Choose()
  {
    WebApplication.ShouldNotBeNull();
    PrincipalStore.ShouldNotBeNull();
    ISiteSettingsStore siteSettingsStore = WebApplication.Services.GetRequiredService<ISiteSettingsStore>();
    SiteSettings? currentSiteSettings = await siteSettingsStore.GetAsync();
    currentSiteSettings.ShouldNotBeNull();
    EntraTenantAcceptanceMode previousEntraTenantAcceptanceMode = currentSiteSettings!.EntraTenantAcceptanceMode;
    IReadOnlyList<EntraAcceptedTenant> previousTenants = currentSiteSettings.EntraAcceptedTenants;
    currentSiteSettings.ReplaceEntraTenantAcceptance(EntraTenantAcceptanceMode.Any, previousTenants);
    await siteSettingsStore.UpdateAsync(currentSiteSettings);
    try
    {
      int principalCount = (await PrincipalStore.ListPrincipalsAsync()).Count;
      HttpResponseMessage httpResponseMessage = await SendChallengeAsync("bootstrap", UntrustedTenantId, Guid.NewGuid());
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
      httpResponseMessage.Headers.Location.ShouldNotBeNull();
      httpResponseMessage.Headers.Location!.ToString().ShouldStartWith(EntraChoiceCookie.ChoosePath);
      (await PrincipalStore.ListPrincipalsAsync()).Count.ShouldBe(principalCount);
    }
    finally
    {
      SiteSettings? restoreSiteSettings = await siteSettingsStore.GetAsync();
      restoreSiteSettings.ShouldNotBeNull();
      restoreSiteSettings!.ReplaceEntraTenantAcceptance(previousEntraTenantAcceptanceMode, previousTenants);
      await siteSettingsStore.UpdateAsync(restoreSiteSettings);
    }
  }

  public static async Task Bootstrap_Unknown_Handle_Should_Redirect_To_Choose_Without_Creating_Principal()
  {
    PrincipalStore.ShouldNotBeNull();
    int principalCount = (await PrincipalStore.ListPrincipalsAsync()).Count;
    HttpResponseMessage httpResponseMessage = await SendChallengeAsync("bootstrap", TrustedTenantId, Guid.NewGuid());
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    httpResponseMessage.Headers.Location.ShouldNotBeNull();
    httpResponseMessage.Headers.Location!.ToString().ShouldStartWith(EntraChoiceCookie.ChoosePath);
    (await PrincipalStore.ListPrincipalsAsync()).Count.ShouldBe(principalCount);
    httpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues).ShouldBeTrue();
    setCookieValues.ShouldNotBeNull();
    setCookieValues.ShouldContain(value => value.Contains(EntraChoiceCookie.CookieName, StringComparison.Ordinal));
    setCookieValues.ShouldNotContain(value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal)
      && !value.Contains("expires=", StringComparison.OrdinalIgnoreCase));
  }

  public static async Task Bootstrap_Choose_Create_Should_Mint_Principal_Credential_And_Session()
  {
    PrincipalStore.ShouldNotBeNull();
    HttpClient.ShouldNotBeNull();
    int principalCount = (await PrincipalStore.ListPrincipalsAsync()).Count;
    Guid objectId = Guid.NewGuid();
    HttpResponseMessage chooseHttpResponseMessage = await SendChallengeAsync("bootstrap", TrustedTenantId, objectId);
    chooseHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    chooseHttpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues).ShouldBeTrue();
    string choiceCookie = setCookieValues!
      .First(value => value.Contains(EntraChoiceCookie.CookieName, StringComparison.Ordinal))
      .Split(';', 2)[0];

    using HttpRequestMessage createHttpRequestMessage = new(HttpMethod.Post, "/api/identity/entra/choice/create");
    createHttpRequestMessage.Headers.TryAddWithoutValidation("Cookie", choiceCookie);
    createHttpRequestMessage.Content = new StringContent("{}", Encoding.UTF8, "application/json");
    HttpResponseMessage createHttpResponseMessage = await HttpClient.SendAsync(createHttpRequestMessage);
    createHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    (await PrincipalStore.ListPrincipalsAsync()).Count.ShouldBe(principalCount + 1);
    Credential? foundCredential = await PrincipalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(TrustedTenantId, objectId));
    foundCredential.ShouldNotBeNull();
    foundCredential!.IsRevoked.ShouldBeFalse();
    createHttpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? sessionCookies).ShouldBeTrue();
    sessionCookies.ShouldContain(value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));
  }

  private sealed class FailingSiteSettingsStore : ISiteSettingsStore
  {
    private readonly InMemorySiteSettingsStore InMemorySiteSettingsStore = new();
    public bool Attempted { get; private set; }

    public Task AddAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default) =>
      InMemorySiteSettingsStore.AddAsync(siteSettings, cancellationToken);

    public Task<SiteSettings?> GetAsync(CancellationToken cancellationToken = default) =>
      InMemorySiteSettingsStore.GetAsync(cancellationToken);

    public Task UpdateAsync(SiteSettings siteSettings, CancellationToken cancellationToken = default)
    {
      Attempted = true;
      throw new InvalidOperationException("Synthetic storage failure");
    }
  }

  private sealed class DiscoveryHandler : HttpMessageHandler
  {
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
      Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
      {
        Content = new StringContent($$"""{"issuer":"https://login.microsoftonline.com/{{TrustedTenantId:D}}/v2.0"}""")
      });
  }

  public static async Task Failed_Label_Update_Should_Still_Issue_The_Session()
  {
    var failingSiteSettingsStore = new FailingSiteSettingsStore();
    await using WebApplication webApplication = await EntraChallengeFixture.StartAsync(configureServices: serviceCollection =>
    {
      serviceCollection.AddSingleton<ISiteSettingsStore>(failingSiteSettingsStore);
      EntraTenantResolver.Register(serviceCollection);
      serviceCollection.AddHttpClient(EntraTenantResolver.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => new DiscoveryHandler());
    });
    using HttpClient httpClient = webApplication.GetTestClient();
    IPrincipalStore principalStore = webApplication.Services.GetRequiredService<IPrincipalStore>();
    Guid objectId = Guid.NewGuid();
    Principal principal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(principal);
    await principalStore.AddCredentialAsync(Credential.Create(principal.Id, CredentialType.EntraAccount,
      EntraAccountHandle.Encode(TrustedTenantId, objectId), EntraIssuerMaterial.FromTenantId(TrustedTenantId), "Microsoft 365"));

    using HttpResponseMessage httpResponseMessage = await EntraChallengeFixture.SendChallengeAsync(
      httpClient, "bootstrap", TrustedTenantId, objectId, preferredUsername: "a@partner.example");
    failingSiteSettingsStore.Attempted.ShouldBeTrue();
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    httpResponseMessage.Headers.GetValues("Set-Cookie").ShouldContain(value => value.StartsWith(IdentitySessionDefaults.CookieName + "=", StringComparison.Ordinal));
  }

  public static async Task Bootstrap_Sync_Hit_Should_Reuse_Existing_Principal()
  {
    PrincipalStore.ShouldNotBeNull();
    Guid objectId = Guid.NewGuid();
    Principal existingPrincipal = Principal.Create(PrincipalKind.Human);
    await PrincipalStore.AddPrincipalAsync(existingPrincipal);
    await PrincipalStore.AddCredentialAsync(
      Credential.Create(
        existingPrincipal.Id,
        CredentialType.EntraAccount,
        EntraAccountHandle.Encode(TrustedTenantId, objectId),
        EntraIssuerMaterial.FromTenantId(TrustedTenantId),
        "Microsoft 365"));
    int principalCount = (await PrincipalStore.ListPrincipalsAsync()).Count;

    HttpResponseMessage httpResponseMessage = await SendChallengeAsync("bootstrap", TrustedTenantId, objectId);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    (await PrincipalStore.ListPrincipalsAsync()).Count.ShouldBe(principalCount);
    Credential? foundCredential = await PrincipalStore.FindCredentialByHandleAsync(
      CredentialType.EntraAccount,
      EntraAccountHandle.Encode(TrustedTenantId, objectId));
    foundCredential.ShouldNotBeNull();
    foundCredential!.PrincipalId.ShouldBe(existingPrincipal.Id);
    foundCredential.LastUsedAt.ShouldNotBeNull("a Microsoft 365 sign-in stamps last-used (task 252)");
  }

  public static async Task Bootstrap_When_Not_Allowed_Should_403()
  {
    WebApplication.ShouldNotBeNull();
    ISiteSettingsStore siteSettingsStore = WebApplication.Services.GetRequiredService<ISiteSettingsStore>();
    SiteSettings? currentSiteSettings = await siteSettingsStore.GetAsync();
    currentSiteSettings.ShouldNotBeNull();
    bool previous = currentSiteSettings!.EntraAllowBootstrap;
    currentSiteSettings.ReplacePolicy(currentSiteSettings.EntraSignInEnabled, false, currentSiteSettings.PasskeyPromptMode);
    await siteSettingsStore.UpdateAsync(currentSiteSettings);
    try
    {
      HttpResponseMessage httpResponseMessage = await SendChallengeAsync("bootstrap", TrustedTenantId, Guid.NewGuid());
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      SharedProblemDetails sharedProblemDetails = await ReadProblemAsync(httpResponseMessage);
      sharedProblemDetails.Title.ShouldBe("Bootstrap not allowed");
    }
    finally
    {
      SiteSettings? restoreSiteSettings = await siteSettingsStore.GetAsync();
      restoreSiteSettings.ShouldNotBeNull();
      restoreSiteSettings!.ReplacePolicy(restoreSiteSettings.EntraSignInEnabled, previous, restoreSiteSettings.PasskeyPromptMode);
      await siteSettingsStore.UpdateAsync(restoreSiteSettings);
    }
  }

  public static async Task Bootstrap_With_Public_Origin_Should_Redirect_To_Local_Return_Url()
  {
    WebApplication.ShouldNotBeNull();
    EntraAuthenticationOptions entraAuthenticationOptions = WebApplication.Services.GetRequiredService<IOptions<EntraAuthenticationOptions>>().Value;
    string? previous = entraAuthenticationOptions.PublicOrigin;
    entraAuthenticationOptions.PublicOrigin = "https://arch.timewarp.work";
    try
    {
      HttpResponseMessage httpResponseMessage = await SendChallengeAsync("bootstrap", TrustedTenantId, Guid.NewGuid());
      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
      httpResponseMessage.Headers.Location.ShouldNotBeNull();
      httpResponseMessage.Headers.Location.ShouldNotBeNull();
      httpResponseMessage.Headers.Location!.ToString().ShouldStartWith(EntraChoiceCookie.ChoosePath);
    }
    finally
    {
      entraAuthenticationOptions.PublicOrigin = previous;
    }
  }

  private static Task<HttpResponseMessage> SendChallengeAsync(
    string mode,
    [ExternalId("Microsoft Entra mints the tenant id.")] Guid tenantId,
    [ExternalId("Microsoft Entra mints the object id (oid claim).")] Guid objectId,
    string? cookie = null,
    string? preferredUsername = null,
    string? name = null) =>
    EntraChallengeFixture.SendChallengeAsync(HttpClient, mode, tenantId, objectId, cookie, preferredUsername, name);
}
