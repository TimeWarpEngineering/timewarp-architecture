#region Purpose
// Shared host factory, HTML fetch, role / credential seeding and assertion helpers for the protected-page
// deep-link test classes.
#endregion

#region Design
// C-create: each test class owns its HostGraph (CreateHostAsync in SetupOnce, DisposeAsync in
// CleanUpOnce) and passes its WebTestServerApplication to the helpers that touch the host. The
// fixture keeps no host state, so no host is shared across classes.
// AddAgentKeyAsync: Store-level insert (same shape as AddEntraAccountAsync): the count under test is "active credentials of any kind", so the material only needs to be a distinct AgentKey row.
#endregion

namespace ProtectedPageDeepLink_;

using EntraAuthenticationOptions = TimeWarp.Architecture.Features.Identity.Application.EntraAuthenticationOptions;

internal static class ProtectedPageDeepLinkFixture
{
  public static Task<HostGraph> CreateHostAsync() =>
#if(api)
    HostGraphFactory.CreateWebWithApiAsync();
#else
    HostGraphFactory.CreateWebAsync();
#endif

  public const string LastCredentialHint = "Add another passkey or agent key before revoking this one.";

  public static string FindTagContaining(string html, string marker)
  {
    int searchFrom = 0;
    while (searchFrom < html.Length)
    {
      int start = IndexOfOpeningTag(html, searchFrom);
      if (start < 0)
      {
        break;
      }

      int end = html.IndexOf('>', start, StringComparison.Ordinal);
      if (end < 0)
      {
        break;
      }

      string tag = html[start..(end + 1)];
      if (tag.Contains(marker, StringComparison.Ordinal))
      {
        return tag;
      }

      searchFrom = end + 1;
    }

    throw new ShouldAssertException($"Expected an opening button tag containing {marker}.");
  }

  public static int IndexOfOpeningTag(string html, int startIndex)
  {
    int fluentButton = html.IndexOf("<fluent-button", startIndex, StringComparison.OrdinalIgnoreCase);
    int button = html.IndexOf("<button", startIndex, StringComparison.OrdinalIgnoreCase);
    if (fluentButton < 0)
    {
      return button;
    }

    if (button < 0)
    {
      return fluentButton;
    }

    return Math.Min(fluentButton, button);
  }

  public static async Task<HttpResponseMessage> GetPageHtml(WebTestServerApplication webTestServerApplication, string path, string sessionCookie)
  {
    using HttpClient httpClient = CreateNoRedirectClient(webTestServerApplication);
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Get, path);
    httpRequestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));
    return await httpClient.SendAsync(httpRequestMessage);
  }

  public static async Task SetRolesAsync(WebTestServerApplication webTestServerApplication, PrincipalId principalId, RoleId[] roleIds)
  {
    await using AsyncServiceScope asyncServiceScope = webTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, roleIds);
  }

  public static async Task<Guid> AddEntraAccountAsync(WebTestServerApplication webTestServerApplication, PrincipalId principalId, string accountHint)
  {
    await using AsyncServiceScope asyncServiceScope = webTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalStore principalStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>();
    Guid tenantId = Guid.NewGuid();
    await principalStore.AddCredentialAsync(
      Credential.Create(
        principalId,
        CredentialType.EntraAccount,
        EntraAccountHandle.Encode(tenantId, Guid.NewGuid()),
        EntraIssuerMaterial.FromTenantId(tenantId),
        label: "Microsoft 365",
        accountHint: accountHint));
    return tenantId;
  }

  public static async Task AddAgentKeyAsync(WebTestServerApplication webTestServerApplication, PrincipalId principalId, string label)
  {
    await using AsyncServiceScope asyncServiceScope = webTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalStore principalStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>();
    byte[] keyId = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
    byte[] publicMaterial = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
    await principalStore.AddCredentialAsync(
      Credential.Create(principalId, CredentialType.AgentKey, keyId, publicMaterial, label));
  }

  public static async Task RevokePasskeysAsync(WebTestServerApplication webTestServerApplication, PrincipalId principalId)
  {
    await using AsyncServiceScope asyncServiceScope = webTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalStore principalStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>();
    IReadOnlyList<Credential> credentials = await principalStore.ListCredentialsAsync(principalId);
    foreach (Credential credential in credentials.Where(credential => credential.CredentialType == CredentialType.Passkey && !credential.IsRevoked))
    {
      credential.Revoke();
      await principalStore.UpdateCredentialAsync(credential);
    }
  }

  public static async Task<IAsyncDisposable> EnableMicrosoft365OfferedAsync(WebTestServerApplication webTestServerApplication)
  {
    AsyncServiceScope asyncServiceScope = webTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    EntraAuthenticationOptions entraAuthenticationOptions =
      asyncServiceScope.ServiceProvider.GetRequiredService<IOptions<EntraAuthenticationOptions>>().Value;
    ISiteSettingsStore siteSettingsStore = asyncServiceScope.ServiceProvider.GetRequiredService<ISiteSettingsStore>();
    SiteSettings? siteSettings = await siteSettingsStore.GetAsync();
    siteSettings.ShouldNotBeNull();
    string previousClientId = entraAuthenticationOptions.ClientId;
    bool previousSignIn = siteSettings.EntraSignInEnabled;
    bool previousBootstrap = siteSettings.EntraAllowBootstrap;
    PasskeyPromptMode previousPasskeyPromptMode = siteSettings.PasskeyPromptMode;
    entraAuthenticationOptions.ClientId = "00000000-0000-0000-0000-000000000001";
    siteSettings.ReplacePolicy(true, previousBootstrap, previousPasskeyPromptMode);
    await siteSettingsStore.UpdateAsync(siteSettings);
    return new RestoreMicrosoft365Offered(asyncServiceScope, entraAuthenticationOptions, previousClientId, siteSettingsStore, previousSignIn, previousBootstrap, previousPasskeyPromptMode);
  }

  internal sealed class RestoreMicrosoft365Offered : IAsyncDisposable
  {
    private readonly AsyncServiceScope AsyncServiceScope;
    private readonly EntraAuthenticationOptions EntraAuthenticationOptions;
    private readonly string PreviousClientId;
    private readonly ISiteSettingsStore SiteSettingsStore;
    private readonly bool PreviousSignIn;
    private readonly bool PreviousBootstrap;
    private readonly PasskeyPromptMode PreviousPasskeyPromptMode;

    public RestoreMicrosoft365Offered(
      AsyncServiceScope asyncServiceScope,
      EntraAuthenticationOptions entraAuthenticationOptions,
      string previousClientId,
      ISiteSettingsStore siteSettingsStore,
      bool previousSignIn,
      bool previousBootstrap,
      PasskeyPromptMode previousPasskeyPromptMode)
    {
      AsyncServiceScope = asyncServiceScope;
      EntraAuthenticationOptions = entraAuthenticationOptions;
      PreviousClientId = previousClientId;
      SiteSettingsStore = siteSettingsStore;
      PreviousSignIn = previousSignIn;
      PreviousBootstrap = previousBootstrap;
      PreviousPasskeyPromptMode = previousPasskeyPromptMode;
    }

    public async ValueTask DisposeAsync()
    {
      EntraAuthenticationOptions.ClientId = PreviousClientId;
      SiteSettings? restoreSiteSettings = await SiteSettingsStore.GetAsync();
      restoreSiteSettings.ShouldNotBeNull();
      restoreSiteSettings.ReplacePolicy(PreviousSignIn, PreviousBootstrap, PreviousPasskeyPromptMode);
      await SiteSettingsStore.UpdateAsync(restoreSiteSettings);
      await AsyncServiceScope.DisposeAsync();
    }
  }

  public static HttpClient CreateNoRedirectClient(WebTestServerApplication webTestServerApplication)
  {
    HttpClientHandler httpClientHandler = new()
    {
      AllowAutoRedirect = false,
      CheckCertificateRevocationList = true,
    };
    return new HttpClient(httpClientHandler) { BaseAddress = webTestServerApplication.HttpClient.BaseAddress };
  }

  public static void AssertRedirectToLogin(HttpResponseMessage httpResponseMessage, string expectedReturnUrl)
  {
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Redirect);
    httpResponseMessage.Headers.Location.ShouldNotBeNull();

    string location = httpResponseMessage.Headers.Location.IsAbsoluteUri
      ? httpResponseMessage.Headers.Location.PathAndQuery
      : httpResponseMessage.Headers.Location.OriginalString;

    string expected =
      IdentitySessionCookieChallenge.LoginPath
      + $"?{IdentitySessionCookieChallenge.ReturnUrlQueryParameter}"
      + $"={Uri.EscapeDataString(expectedReturnUrl)}";
    location.ShouldBe(expected);
  }
}
