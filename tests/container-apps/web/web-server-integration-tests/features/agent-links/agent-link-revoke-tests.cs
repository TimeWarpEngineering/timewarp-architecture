#region Purpose
// End-to-end proof of RevokeAgentHumanLink over HTTP: only the link's human can revoke, a revoked
// link refuses GetHumanUx, and revoking the agent's keys makes its existing bearer token get 401.
#endregion

#region Design
// Task 603. Real HTTP with isolated HttpClients, same posture as Credential_Revoke_Tests: the agent
// carries its bound bearer (Authorization plus DPoP), each human only their session cookie. Setup
// reuses CredentialCeremonyHelpers (agent key + identity:read token, passkey + session). The agent
// calls /api/identity/agent/me (GetAgentIdentity) as its "next API call" because it needs nothing
// but a live token. An agent bearer on the revoke route gets 401: the contract accepts only the
// session schemes, so the bearer is never read there.
#endregion

namespace AgentLinkRevoke_;

using GetAgentIdentity = TimeWarp.Architecture.Features.Identity.GetAgentIdentity;

internal class Returns_
{
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Returns_>();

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

  public static async Task Unauthorized_On_Next_Call_Given_Linked_Human_Revoked_The_Agents_Keys()
  {
    LinkedPair linkedPair = await ApprovedLinkAsync();
    (await SendAsBearerAsync(linkedPair, HumanUxQuery(linkedPair.AgentHumanLinkId))).StatusCode.ShouldBe(HttpStatusCode.OK);

    (PrincipalId _, string otherSessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    (await SendWithCookieAsync(otherSessionCookie, RevokeCommand(linkedPair.AgentHumanLinkId, revokeAgentKeys: true)))
      .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    (await SendAsBearerAsync(linkedPair, RevokeCommand(linkedPair.AgentHumanLinkId, revokeAgentKeys: true)))
      .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    (await GetAgentMeAsync(linkedPair)).StatusCode.ShouldBe(HttpStatusCode.OK);

    HttpResponseMessage revokeHttpResponseMessage =
      await SendWithCookieAsync(linkedPair.SessionCookie, RevokeCommand(linkedPair.AgentHumanLinkId, revokeAgentKeys: true));

    revokeHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    RevokeAgentHumanLink.Response? response = JsonSerializer.Deserialize<RevokeAgentHumanLink.Response>(
      await revokeHttpResponseMessage.Content.ReadAsStringAsync(),
      ContractSerializationDefaults.JsonSerializerOptions);
    response.ShouldNotBeNull();
    response.Status.ShouldBe("Revoked");
    response.RevokedAgentKeyCount.ShouldBe(1);
    (await GetAgentMeAsync(linkedPair)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Conflict_On_HumanUx_Given_Link_Revoked_Without_Keys()
  {
    LinkedPair linkedPair = await ApprovedLinkAsync();

    (await SendWithCookieAsync(linkedPair.SessionCookie, RevokeCommand(linkedPair.AgentHumanLinkId, revokeAgentKeys: false)))
      .StatusCode.ShouldBe(HttpStatusCode.OK);

    (await GetAgentMeAsync(linkedPair)).StatusCode.ShouldBe(HttpStatusCode.OK);
    (await SendAsBearerAsync(linkedPair, HumanUxQuery(linkedPair.AgentHumanLinkId))).StatusCode.ShouldBe(HttpStatusCode.Conflict);
    (await SendWithCookieAsync(linkedPair.SessionCookie, RevokeCommand(linkedPair.AgentHumanLinkId, revokeAgentKeys: false)))
      .StatusCode.ShouldBe(HttpStatusCode.Conflict);
  }

  private static async Task<LinkedPair> ApprovedLinkAsync()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId _, string _, string accessToken) = await CredentialCeremonyHelpers.RegisterAgentKeyAndIssueTokenAsync(
      WebTestServerApplication,
      integrationSoftwareAgentKey,
      [AgentScopes.IdentityRead]);
    (PrincipalId humanPrincipalId, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    using HttpClient requestHttpClient = BoundAgentHttp.Create(
      WebTestServerApplication.HttpClient.BaseAddress,
      accessToken,
      integrationSoftwareAgentKey);
    var requestTestApiService = new TestApiService(requestHttpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    HttpResponseMessage requestHttpResponseMessage =
      await requestTestApiService.GetHttpResponseMessage(
        new RequestAgentHumanLink.Command { HumanPrincipalId = humanPrincipalId },
        CancellationToken.None);
    requestHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    RequestAgentHumanLink.Response? requestResponse = JsonSerializer.Deserialize<RequestAgentHumanLink.Response>(
      await requestHttpResponseMessage.Content.ReadAsStringAsync(),
      ContractSerializationDefaults.JsonSerializerOptions);
    requestResponse.ShouldNotBeNull();

    ApproveAgentHumanLink.Command approveCommand = new();
    approveCommand.AgentHumanLinkId = requestResponse.AgentHumanLinkId;
    (await SendWithCookieAsync(sessionCookie, approveCommand)).StatusCode.ShouldBe(HttpStatusCode.OK);

    return new LinkedPair(requestResponse.AgentHumanLinkId, accessToken, sessionCookie, integrationSoftwareAgentKey);
  }

  private static RevokeAgentHumanLink.Command RevokeCommand(AgentHumanLinkId agentHumanLinkId, bool revokeAgentKeys)
  {
    RevokeAgentHumanLink.Command command = new();
    command.AgentHumanLinkId = agentHumanLinkId;
    command.RevokeAgentKeys = revokeAgentKeys;
    return command;
  }

  private static GetHumanUx.Query HumanUxQuery(AgentHumanLinkId agentHumanLinkId)
  {
    GetHumanUx.Query query = new();
    query.AgentHumanLinkId = agentHumanLinkId;
    return query;
  }

  private static async Task<HttpResponseMessage> SendAsBearerAsync(LinkedPair linkedPair, IApiRequest apiRequest)
  {
    using HttpClient httpClient = BoundAgentHttp.Create(
      WebTestServerApplication.HttpClient.BaseAddress,
      linkedPair.AccessToken,
      linkedPair.IntegrationSoftwareAgentKey);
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

  private static async Task<HttpResponseMessage> GetAgentMeAsync(LinkedPair linkedPair)
  {
    using HttpClient httpClient = BoundAgentHttp.Create(
      WebTestServerApplication.HttpClient.BaseAddress,
      linkedPair.AccessToken,
      linkedPair.IntegrationSoftwareAgentKey);
    return await httpClient.GetAsync(GetAgentIdentity.Query.RouteTemplate);
  }

  private sealed record LinkedPair(
    AgentHumanLinkId AgentHumanLinkId,
    string AccessToken,
    string SessionCookie,
    IntegrationSoftwareAgentKey IntegrationSoftwareAgentKey);
}
