#region Purpose
// GetCredentials availability flags: CanRevoke only while the caller holds more than one active
// credential, CanRename on every active credential, and CanLinkMicrosoft365 only while Microsoft 365 sign-in
// is offered and none is linked — the same CredentialRules the handlers enforce — and a stale Revoke is still 409.
#endregion

#region Design
// Two halves. CredentialRules_ is host-free and pins the rule table the flags come from, including the
// revoked-Entra case. GetCredentialsAvailability_Returns_ is real HTTP with isolated HttpClients, same
// posture as credential-revoke-tests.cs: only a round trip exercises [EndpointAuthorize], the handler's
// wiring of CredentialRules and EntraSignInOffer, and the real RevokeCredential operation changing the
// flags. Each principal is minted fresh (RegisterPasskeyAndMintSessionAsync starts with one active
// credential; AddPasskey adds more) so tests never share credential counts. The in-proc host starts with
// Entra off; the Microsoft 365 "offered" cases turn it on in-proc for the one test
// (EntraAuthenticationOptions.ClientId set + SiteSettings.ReplacePolicy) and restore it afterwards — the
// toggle-and-restore pattern of the protected-page-deep-link tests.
// The stale-Revoke case is the "flags are guidance, the endpoint is the rule" pin: a client holding a
// snapshot where both rows said CanRevoke revokes one, then the other, and the server answers 409.
#endregion

namespace CredentialAvailability_;

using AddPasskey = TimeWarp.Architecture.Features.Identity.AddPasskey;
using RevokeCredential = TimeWarp.Architecture.Features.Identity.RevokeCredential;
using GetCredentials = TimeWarp.Architecture.Features.Identity.GetCredentials;

using EntraAuthenticationOptions = TimeWarp.Architecture.Features.Identity.Application.EntraAuthenticationOptions;
using CredentialRules = TimeWarp.Architecture.Features.Identity.Application.CredentialRules;

internal class CredentialRules_
{
  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<CredentialRules_>();

  public static Task Refuse_Revoke_Given_One_Active_Credential()
  {
    CredentialRules.CanRevoke(1).ShouldBeFalse();
    CredentialRules.CanRevoke(0).ShouldBeFalse();
    return Task.CompletedTask;
  }

  public static Task Allow_Revoke_Given_Two_Active_Credentials()
  {
    CredentialRules.CanRevoke(2).ShouldBeTrue();
    return Task.CompletedTask;
  }

  public static Task Allow_Link_Microsoft365_Only_When_Offered_And_Not_Linked()
  {
    CredentialRules.CanLinkMicrosoft365(true, [CredentialType.Passkey]).ShouldBeTrue();
    CredentialRules.CanLinkMicrosoft365(true, [CredentialType.Passkey, CredentialType.EntraAccount]).ShouldBeFalse();
    CredentialRules.CanLinkMicrosoft365(false, [CredentialType.Passkey]).ShouldBeFalse();
    return Task.CompletedTask;
  }
}

internal class GetCredentialsAvailability_Returns_
{
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<GetCredentialsAvailability_Returns_>();

  public static async Task SetupOnce()
  {
#if(api)
    HostGraph = await HostGraphFactory.CreateWebWithApiAsync();
#else
    HostGraph = await HostGraphFactory.CreateWebAsync();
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

  public static async Task CanRevoke_And_CanRename_On_Each_Credential_Given_Two_Active()
  {
    using HttpClient httpClient = await PrincipalWithCredentialsAsync(2);

    GetCredentials.Response response = await ListAsync(httpClient);

    response.Credentials.Count.ShouldBe(2);
    response.Credentials.ShouldAllBe(static credentialSummary => credentialSummary.CanRevoke && credentialSummary.CanRename);
  }

  public static async Task No_CanRevoke_Given_Exactly_One_Active_Credential()
  {
    using HttpClient httpClient = await PrincipalWithCredentialsAsync(1);

    GetCredentials.Response response = await ListAsync(httpClient);

    GetCredentials.CredentialSummary onlyCredentialSummary = response.Credentials.ShouldHaveSingleItem();
    onlyCredentialSummary.CanRevoke.ShouldBeFalse();
    onlyCredentialSummary.CanRename.ShouldBeTrue();
  }

  public static async Task No_Flags_On_Revoked_Rows_And_CanRevoke_Drops_After_Revoke()
  {
    using HttpClient httpClient = await PrincipalWithCredentialsAsync(2);
    GetCredentials.Response beforeResponse = await ListAsync(httpClient);
    GetCredentials.CredentialSummary targetCredentialSummary = beforeResponse.Credentials[0];

    (await RevokeAsync(httpClient, targetCredentialSummary.CredentialId)).StatusCode.ShouldBe(HttpStatusCode.OK);

    GetCredentials.Response afterResponse = await ListAsync(httpClient, includeRevoked: true);
    afterResponse.Credentials.Count.ShouldBe(2);
    GetCredentials.CredentialSummary revokedCredentialSummary = afterResponse.Credentials.Single(credentialSummary => credentialSummary.CredentialId == targetCredentialSummary.CredentialId);
    revokedCredentialSummary.IsActive.ShouldBeFalse();
    revokedCredentialSummary.CanRevoke.ShouldBeFalse();
    revokedCredentialSummary.CanRename.ShouldBeFalse();
    GetCredentials.CredentialSummary remainingCredentialSummary = afterResponse.Credentials.Single(credentialSummary => credentialSummary.CredentialId != targetCredentialSummary.CredentialId);
    remainingCredentialSummary.CanRevoke.ShouldBeFalse("the last active credential");
    remainingCredentialSummary.CanRename.ShouldBeTrue();
  }

  public static async Task Refuse_A_Stale_Revoke_With_409()
  {
    using HttpClient httpClient = await PrincipalWithCredentialsAsync(2);
    GetCredentials.Response snapshotResponse = await ListAsync(httpClient);
    snapshotResponse.Credentials.ShouldAllBe(static credentialSummary => credentialSummary.CanRevoke);

    (await RevokeAsync(httpClient, snapshotResponse.Credentials[0].CredentialId)).StatusCode.ShouldBe(HttpStatusCode.OK);
    HttpResponseMessage staleHttpResponseMessage = await RevokeAsync(httpClient, snapshotResponse.Credentials[1].CredentialId);

    staleHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    (await ListAsync(httpClient)).Credentials.ShouldHaveSingleItem().CredentialId.ShouldBe(snapshotResponse.Credentials[1].CredentialId);
  }

  public static async Task No_CanLinkMicrosoft365_Given_Entra_Not_Offered()
  {
    using HttpClient httpClient = await PrincipalWithCredentialsAsync(1);

    GetCredentials.Response response = await ListAsync(httpClient);

    response.CanLinkMicrosoft365.ShouldBeFalse();
  }

  public static async Task CanLinkMicrosoft365_Given_Entra_Offered_And_Not_Linked()
  {
    using HttpClient httpClient = await PrincipalWithCredentialsAsync(1);
    await using IAsyncDisposable offeredAsyncDisposable = await EnableMicrosoft365OfferedAsync();

    GetCredentials.Response response = await ListAsync(httpClient);

    response.CanLinkMicrosoft365.ShouldBeTrue();
  }

  public static async Task No_CanLinkMicrosoft365_Given_Entra_Offered_And_An_Active_Account_Linked()
  {
    (PrincipalId principalId, HttpClient httpClient) = await PrincipalAsync(1);
    using HttpClient _ = httpClient;
    await AddEntraAccountAsync(principalId);
    await using IAsyncDisposable offeredAsyncDisposable = await EnableMicrosoft365OfferedAsync();

    GetCredentials.Response response = await ListAsync(httpClient);

    response.Credentials.ShouldContain(static credentialSummary => credentialSummary.CredentialType == CredentialType.EntraAccount && credentialSummary.IsActive);
    response.CanLinkMicrosoft365.ShouldBeFalse();
  }

  private static Task<HttpResponseMessage> RevokeAsync(HttpClient httpClient, CredentialId credentialId)
  {
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    var revokeCommand = new RevokeCredential.Command { CredentialId = credentialId };
    return testApiService.GetHttpResponseMessage(revokeCommand, CancellationToken.None);
  }

  private static async Task<HttpClient> PrincipalWithCredentialsAsync(int credentialCount) =>
    (await PrincipalAsync(credentialCount)).Client;

  private static async Task<(PrincipalId PrincipalId, HttpClient Client)> PrincipalAsync(int credentialCount)
  {
    (PrincipalId principalId, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    for (int added = 1; added < credentialCount; added++)
    {
      (string credentialId, string clientDataJson, string attestationObject) =
        await CredentialCeremonyHelpers.BuildPasskeyAttestationAsync(WebTestServerApplication, sessionCookie: sessionCookie);
      var addCommand = new AddPasskey.Command
      {
        CredentialId = credentialId,
        ClientDataJson = clientDataJson,
        AttestationObject = attestationObject
      };
      HttpResponseMessage addHttpResponseMessage = await testApiService.GetHttpResponseMessage(addCommand, CancellationToken.None);
      addHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    return (principalId, httpClient);
  }

  private static async Task AddEntraAccountAsync(PrincipalId principalId)
  {
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalStore principalStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>();
    Guid tenantId = Guid.NewGuid();
    await principalStore.AddCredentialAsync(
      Credential.Create(
        principalId,
        CredentialType.EntraAccount,
        EntraAccountHandle.Encode(tenantId, Guid.NewGuid()),
        EntraIssuerMaterial.FromTenantId(tenantId),
        label: "Microsoft 365",
        accountHint: "linked@example.test"));
  }

  private static async Task<IAsyncDisposable> EnableMicrosoft365OfferedAsync()
  {
    AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    EntraAuthenticationOptions entraAuthenticationOptions =
      asyncServiceScope.ServiceProvider.GetRequiredService<IOptions<EntraAuthenticationOptions>>().Value;
    ISiteSettingsStore siteSettingsStore = asyncServiceScope.ServiceProvider.GetRequiredService<ISiteSettingsStore>();
    SiteSettings siteSettings = (await siteSettingsStore.GetAsync()).ShouldNotBeNull();
    string previousClientId = entraAuthenticationOptions.ClientId;
    bool previousSignIn = siteSettings.EntraSignInEnabled;
    bool previousBootstrap = siteSettings.EntraAllowBootstrap;
    PasskeyPromptMode previousPasskeyPromptMode = siteSettings.PasskeyPromptMode;
    entraAuthenticationOptions.ClientId = "00000000-0000-0000-0000-000000000001";
    siteSettings.ReplacePolicy(true, previousBootstrap, previousPasskeyPromptMode);
    await siteSettingsStore.UpdateAsync(siteSettings);
    return new Restore
    (
      async () =>
      {
        entraAuthenticationOptions.ClientId = previousClientId;
        SiteSettings restoreSiteSettings = (await siteSettingsStore.GetAsync()).ShouldNotBeNull();
        restoreSiteSettings.ReplacePolicy(previousSignIn, previousBootstrap, previousPasskeyPromptMode);
        await siteSettingsStore.UpdateAsync(restoreSiteSettings);
        await asyncServiceScope.DisposeAsync();
      }
    );
  }

  private sealed class Restore(Func<Task> restore) : IAsyncDisposable
  {
    public async ValueTask DisposeAsync() => await restore();
  }

  private static async Task<GetCredentials.Response> ListAsync(HttpClient httpClient, bool includeRevoked = false)
  {
    var query = new GetCredentials.Query { IncludeRevoked = includeRevoked };
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(query.GetRouteWithQueryString());
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    GetCredentials.Response? parsedResponse =
      JsonSerializer.Deserialize<GetCredentials.Response>(await httpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    parsedResponse.ShouldNotBeNull();
    return parsedResponse;
  }
}
