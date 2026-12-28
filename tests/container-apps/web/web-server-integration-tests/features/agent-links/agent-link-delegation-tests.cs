#region Purpose
// End-to-end proof over HTTP that a linked agent acts for its human only through a delegated
// token: issued only on an approved link with a live grant, limited to the grant, never for
// credential or link management, ended by a revoke or a cleared grant, and refused beside
// another principal's cookie.
#endregion

#region Design
// Task 409. Real HTTP with isolated HttpClients, same posture as AgentLinkRevoke_: the agent
// carries its bound bearer (Authorization plus DPoP), the human only a session cookie. Setup
// reuses CredentialCeremonyHelpers for the agent key and the passkey session, then issues the
// delegated token with ActForPrincipalId through the same start/complete ceremony.
// UpdateProfile (profile.write) is the granted human-feature contract, and the same contract under
// a profile.read-only grant is the one outside the grant (feedback contracts are left out because
// the feedback slice ships only with postgres); GetCredentials and ListAgentHumanLinks are the never-delegable
// ones. GetProfile (anonymous route, task 409 review M2) and GetSiteSettings (settings.read)
// prove a delegated bearer reaches routes that were session-only or anonymous before, inside the
// grant only. Losing a right and expiry are proved host-free in the agent-links runfile
// (agent-link-delegation-tests.cs) because they need a role edit or a clock move that would
// leak into other classes sharing this host.
#endregion

namespace AgentLinkDelegation_;

using CompleteAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.CompleteAgentTokenIssuance;
using GetCredentials = TimeWarp.Architecture.Features.Identity.GetCredentials;
using GetProfile = TimeWarp.Architecture.Features.Profiles.GetProfile;
using GetSiteSettings = TimeWarp.Architecture.Features.Settings.GetSiteSettings;
using StartAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.StartAgentTokenIssuance;
using UpdateProfile = TimeWarp.Architecture.Features.Profiles.UpdateProfile;

internal class Delegated_
{
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Delegated_>();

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

  public static async Task Forbidden_On_Issuance_Given_No_Link()
  {
    AgentWithKey agentWithKey = await RegisterAgentAsync();
    (PrincipalId humanPrincipalId, string _) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenResult =
      await IssueDelegatedTokenAsync(agentWithKey, humanPrincipalId);

    AssertUnapprovedDelegation(tokenResult);
  }

  public static async Task Forbidden_On_Issuance_Given_Approved_Link_Without_Grant()
  {
    LinkedPair linkedPair = await ApprovedLinkAsync(grantsAllPermissions: false, grantedPermissionIds: []);

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenResult =
      await IssueDelegatedTokenAsync(linkedPair.AgentWithKey, linkedPair.HumanPrincipalId);

    AssertUnapprovedDelegation(tokenResult);
  }

  public static async Task Ok_On_Granted_Contract_Given_Delegated_Token()
  {
    LinkedPair linkedPair = await ApprovedLinkAsync(grantsAllPermissions: false, grantedPermissionIds: [PermissionIds.ProfileWrite]);
    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenResult =
      await IssueDelegatedTokenAsync(linkedPair.AgentWithKey, linkedPair.HumanPrincipalId);
    tokenResult.IsT0.ShouldBeTrue("A delegated token should be issued on an approved link with a grant.");
    tokenResult.AsT0.PrincipalId.ShouldBe(linkedPair.AgentWithKey.AgentPrincipalId);
    tokenResult.AsT0.ActingForPrincipalId.ShouldBe(linkedPair.HumanPrincipalId);

    HttpResponseMessage updateHttpResponseMessage =
      await SendAsBearerAsync(linkedPair.AgentWithKey, tokenResult.AsT0.AccessToken, UpdateProfileCommand("Set by my agent"));

    updateHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    (await GetDisplayNameWithCookieAsync(linkedPair.SessionCookie)).ShouldBe("Set by my agent");
  }

  public static async Task Forbidden_Beyond_The_Grant()
  {
    LinkedPair linkedPair = await ApprovedLinkAsync(grantsAllPermissions: false, grantedPermissionIds: [PermissionIds.ProfileRead]);
    string accessToken = await IssueDelegatedTokenOrFailAsync(linkedPair);

    HttpResponseMessage updateHttpResponseMessage =
      await SendAsBearerAsync(linkedPair.AgentWithKey, accessToken, UpdateProfileCommand("Outside the grant"));

    updateHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    (await GetDisplayNameWithCookieAsync(linkedPair.SessionCookie)).ShouldNotBe("Outside the grant");
  }

  public static async Task Ok_On_GetProfile_Given_ProfileRead_Grant()
  {
    LinkedPair linkedPair = await ApprovedLinkAsync(
      grantsAllPermissions: false,
      grantedPermissionIds: [PermissionIds.ProfileRead, PermissionIds.ProfileWrite]);
    string accessToken = await IssueDelegatedTokenOrFailAsync(linkedPair);
    (await SendAsBearerAsync(linkedPair.AgentWithKey, accessToken, UpdateProfileCommand("Read by my agent")))
      .StatusCode.ShouldBe(HttpStatusCode.OK);

    HttpResponseMessage getHttpResponseMessage =
      await SendAsBearerAsync(linkedPair.AgentWithKey, accessToken, new GetProfile.Query());

    getHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    GetProfile.Response? response = JsonSerializer.Deserialize<GetProfile.Response>(
      await getHttpResponseMessage.Content.ReadAsStringAsync(),
      ContractSerializationDefaults.JsonSerializerOptions);
    response.ShouldNotBeNull();
    response.DisplayName.ShouldBe("Read by my agent", "the delegated bearer must read the human's profile, not the anonymous demo profile");
  }

  public static async Task Forbidden_On_GetProfile_Given_Grant_Without_ProfileRead()
  {
    LinkedPair linkedPair = await ApprovedLinkAsync(grantsAllPermissions: false, grantedPermissionIds: [PermissionIds.ProfileWrite]);
    string accessToken = await IssueDelegatedTokenOrFailAsync(linkedPair);

    (await SendAsBearerAsync(linkedPair.AgentWithKey, accessToken, new GetProfile.Query()))
      .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task SiteSettings_Should_FollowTheGrant()
  {
    LinkedPair readerLinkedPair = await ApprovedLinkAsync(grantsAllPermissions: false, grantedPermissionIds: [PermissionIds.SettingsRead]);
    string readerAccessToken = await IssueDelegatedTokenOrFailAsync(readerLinkedPair);
    (await SendAsBearerAsync(readerLinkedPair.AgentWithKey, readerAccessToken, new GetSiteSettings.Query()))
      .StatusCode.ShouldBe(HttpStatusCode.OK);

    LinkedPair writerLinkedPair = await ApprovedLinkAsync(grantsAllPermissions: false, grantedPermissionIds: [PermissionIds.ProfileWrite]);
    string writerAccessToken = await IssueDelegatedTokenOrFailAsync(writerLinkedPair);
    (await SendAsBearerAsync(writerLinkedPair.AgentWithKey, writerAccessToken, new GetSiteSettings.Query()))
      .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Forbidden_On_Never_Delegable_Given_Everything_Grant()
  {
    LinkedPair linkedPair = await ApprovedLinkAsync(grantsAllPermissions: true, grantedPermissionIds: []);
    string accessToken = await IssueDelegatedTokenOrFailAsync(linkedPair);

    (await SendAsBearerAsync(linkedPair.AgentWithKey, accessToken, UpdateProfileCommand("Everything grant")))
      .StatusCode.ShouldBe(HttpStatusCode.OK);
    (await SendAsBearerAsync(linkedPair.AgentWithKey, accessToken, new GetCredentials.Query()))
      .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    (await SendAsBearerAsync(linkedPair.AgentWithKey, accessToken, new ListAgentHumanLinks.Query()))
      .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Lock_Should_Interrupt_Both_Cookie_And_Delegated_Token_Until_Unlock()
  {
    await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    LinkedPair linkedPair = await ApprovedLinkAsync(grantsAllPermissions: true, grantedPermissionIds: []);
    string accessToken = await IssueDelegatedTokenOrFailAsync(linkedPair);
    using IServiceScope serviceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateScope();
    AccountLockService accountLockService = serviceScope.ServiceProvider.GetRequiredService<AccountLockService>();
    (await accountLockService.SetFromSyncAsync(linkedPair.HumanPrincipalId, true, "Directory")).ShouldBeNull();
    (await SendWithCookieAsync(linkedPair.SessionCookie, UpdateProfileCommand("Blocked"))).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    (await SendAsBearerAsync(linkedPair.AgentWithKey, accessToken, UpdateProfileCommand("Blocked"))).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

    (await accountLockService.SetFromSyncAsync(linkedPair.HumanPrincipalId, false, "Directory")).ShouldBeNull();
    (await SendWithCookieAsync(linkedPair.SessionCookie, UpdateProfileCommand("Restored"))).StatusCode.ShouldBe(HttpStatusCode.OK);
    (await SendAsBearerAsync(linkedPair.AgentWithKey, accessToken, UpdateProfileCommand("Restored"))).StatusCode.ShouldBe(HttpStatusCode.OK);
  }

  public static async Task Unauthorized_On_Next_Call_Given_Link_Revoked()
  {
    LinkedPair linkedPair = await ApprovedLinkAsync(grantsAllPermissions: true, grantedPermissionIds: []);
    string accessToken = await IssueDelegatedTokenOrFailAsync(linkedPair);
    (await SendAsBearerAsync(linkedPair.AgentWithKey, accessToken, UpdateProfileCommand("Before revoke")))
      .StatusCode.ShouldBe(HttpStatusCode.OK);

    RevokeAgentHumanLink.Command revokeCommand = new();
    revokeCommand.AgentHumanLinkId = linkedPair.AgentHumanLinkId;
    revokeCommand.RevokeAgentKeys = false;
    (await SendWithCookieAsync(linkedPair.SessionCookie, revokeCommand)).StatusCode.ShouldBe(HttpStatusCode.OK);

    (await SendAsBearerAsync(linkedPair.AgentWithKey, accessToken, UpdateProfileCommand("After revoke")))
      .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    (await GetDisplayNameWithCookieAsync(linkedPair.SessionCookie)).ShouldBe("Before revoke");
  }

  public static async Task Unauthorized_On_Next_Call_Given_Grant_Cleared()
  {
    LinkedPair linkedPair = await ApprovedLinkAsync(grantsAllPermissions: false, grantedPermissionIds: [PermissionIds.ProfileWrite]);
    string accessToken = await IssueDelegatedTokenOrFailAsync(linkedPair);

    SetAgentHumanLinkGrant.Command clearCommand = new();
    clearCommand.AgentHumanLinkId = linkedPair.AgentHumanLinkId;
    (await SendWithCookieAsync(linkedPair.SessionCookie, clearCommand)).StatusCode.ShouldBe(HttpStatusCode.OK);

    (await SendAsBearerAsync(linkedPair.AgentWithKey, accessToken, UpdateProfileCommand("After clear")))
      .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task BadRequest_On_Grant_Given_Never_Delegable_Permission()
  {
    LinkedPair linkedPair = await ApprovedLinkAsync(grantsAllPermissions: false, grantedPermissionIds: []);

    SetAgentHumanLinkGrant.Command grantCommand = new();
    grantCommand.AgentHumanLinkId = linkedPair.AgentHumanLinkId;
    grantCommand.GrantedPermissionIds = [PermissionIds.CredentialManageSelf];

    (await SendWithCookieAsync(linkedPair.SessionCookie, grantCommand)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
  }

  public static async Task Refused_Given_Delegated_Bearer_And_Another_Principals_Cookie()
  {
    LinkedPair linkedPair = await ApprovedLinkAsync(grantsAllPermissions: false, grantedPermissionIds: [PermissionIds.ProfileWrite]);
    string accessToken = await IssueDelegatedTokenOrFailAsync(linkedPair);
    (PrincipalId _, string otherSessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    string otherDisplayNameBefore = await GetDisplayNameWithCookieAsync(otherSessionCookie);
    string humanDisplayNameBefore = await GetDisplayNameWithCookieAsync(linkedPair.SessionCookie);

    using HttpClient httpClient = BoundAgentHttp.Create(
      WebTestServerApplication.HttpClient.BaseAddress,
      accessToken,
      linkedPair.AgentWithKey.IntegrationSoftwareAgentKey);
    httpClient.DefaultRequestHeaders.Add("Cookie", otherSessionCookie);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    HttpResponseMessage mixedHttpResponseMessage =
      await testApiService.GetHttpResponseMessage(UpdateProfileCommand("Mixed credentials"), CancellationToken.None);

    mixedHttpResponseMessage.StatusCode.ShouldBeOneOf(HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden);
    (await GetDisplayNameWithCookieAsync(otherSessionCookie)).ShouldBe(otherDisplayNameBefore);
    (await GetDisplayNameWithCookieAsync(linkedPair.SessionCookie)).ShouldBe(humanDisplayNameBefore);
  }

  private static void AssertUnapprovedDelegation(OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenResult)
  {
    tokenResult.IsT2.ShouldBeTrue("Issuance without a live delegation must be refused.");
    tokenResult.AsT2.Status.ShouldBe(StatusCodes.Status403Forbidden);
    tokenResult.AsT2.Title.ShouldBe("unapproved_delegation");
  }

  private static UpdateProfile.Command UpdateProfileCommand(string displayName) => new()
  {
    DisplayName = displayName,
    Language = "en-US",
    Region = "US",
    Theme = "system",
    Notifications = false,
  };

  private static async Task<AgentWithKey> RegisterAgentAsync()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId agentPrincipalId, string keyId, string accessToken) = await CredentialCeremonyHelpers.RegisterAgentKeyAndIssueTokenAsync(
      WebTestServerApplication,
      integrationSoftwareAgentKey,
      [AgentScopes.IdentityRead]);
    return new AgentWithKey(agentPrincipalId, keyId, accessToken, integrationSoftwareAgentKey);
  }

  private static async Task<LinkedPair> ApprovedLinkAsync(bool grantsAllPermissions, List<string> grantedPermissionIds)
  {
    AgentWithKey agentWithKey = await RegisterAgentAsync();
    (PrincipalId humanPrincipalId, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    HttpResponseMessage requestHttpResponseMessage = await SendAsBearerAsync(
      agentWithKey,
      agentWithKey.OwnAccessToken,
      new RequestAgentHumanLink.Command { HumanPrincipalId = humanPrincipalId });
    requestHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    RequestAgentHumanLink.Response? requestResponse = JsonSerializer.Deserialize<RequestAgentHumanLink.Response>(
      await requestHttpResponseMessage.Content.ReadAsStringAsync(),
      ContractSerializationDefaults.JsonSerializerOptions);
    requestResponse.ShouldNotBeNull();

    ApproveAgentHumanLink.Command approveCommand = new();
    approveCommand.AgentHumanLinkId = requestResponse.AgentHumanLinkId;
    approveCommand.GrantsAllPermissions = grantsAllPermissions;
    approveCommand.GrantedPermissionIds = grantedPermissionIds;
    (await SendWithCookieAsync(sessionCookie, approveCommand)).StatusCode.ShouldBe(HttpStatusCode.OK);

    return new LinkedPair(requestResponse.AgentHumanLinkId, humanPrincipalId, sessionCookie, agentWithKey);
  }

  private static async Task<string> IssueDelegatedTokenOrFailAsync(LinkedPair linkedPair)
  {
    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenResult =
      await IssueDelegatedTokenAsync(linkedPair.AgentWithKey, linkedPair.HumanPrincipalId);
    tokenResult.IsT0.ShouldBeTrue("A delegated token should be issued on an approved link with a grant.");
    return tokenResult.AsT0.AccessToken;
  }

  private static async Task<OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails>> IssueDelegatedTokenAsync(
    AgentWithKey agentWithKey,
    PrincipalId actForPrincipalId)
  {
    OneOf<StartAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenStart =
      await WebTestServerApplication.GetResponse<StartAgentTokenIssuance.Response>(new StartAgentTokenIssuance.Command(), CancellationToken.None);
    byte[] tokenChallenge = Base64Url.DecodeFromChars(tokenStart.AsT0.Challenge);
    byte[] tokenSignature = agentWithKey.IntegrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.TokenIssuance, tokenChallenge);

    var tokenCommand = new CompleteAgentTokenIssuance.Command
    {
      KeyId = agentWithKey.KeyId,
      Challenge = Base64Url.EncodeToString(tokenChallenge),
      Signature = Base64Url.EncodeToString(tokenSignature),
      Scopes = [AgentScopes.IdentityRead],
      ActForPrincipalId = actForPrincipalId
    };

    return await WebTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);
  }

  private static async Task<HttpResponseMessage> SendAsBearerAsync(AgentWithKey agentWithKey, string accessToken, IApiRequest apiRequest)
  {
    using HttpClient httpClient = BoundAgentHttp.Create(
      WebTestServerApplication.HttpClient.BaseAddress,
      accessToken,
      agentWithKey.IntegrationSoftwareAgentKey);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    return await testApiService.GetHttpResponseMessage(apiRequest, CancellationToken.None);
  }

  private static async Task<HttpResponseMessage> SendWithCookieAsync(string sessionCookie, IApiRequest apiRequest)
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    return await testApiService.GetHttpResponseMessage(apiRequest, CancellationToken.None);
  }

  private static async Task<string> GetDisplayNameWithCookieAsync(string sessionCookie)
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(GetProfile.Query.RouteTemplate);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    GetProfile.Response? response = JsonSerializer.Deserialize<GetProfile.Response>(
      await httpResponseMessage.Content.ReadAsStringAsync(),
      ContractSerializationDefaults.JsonSerializerOptions);
    response.ShouldNotBeNull();
    return response.DisplayName;
  }

  private sealed record AgentWithKey(
    PrincipalId AgentPrincipalId,
    string KeyId,
    string OwnAccessToken,
    IntegrationSoftwareAgentKey IntegrationSoftwareAgentKey);

  private sealed record LinkedPair(
    AgentHumanLinkId AgentHumanLinkId,
    PrincipalId HumanPrincipalId,
    string SessionCookie,
    AgentWithKey AgentWithKey);
}
