#region Purpose
// End-to-end proof of RevokeCredential endpoint: both auth schemes can revoke their
// OWN credentials, and every rejection branch documented on RevokeCredential.Handler's Design
// region — IDOR (404, never 403), last-active-credential guard 409, already-revoked 409,
// unauthenticated 401, and insufficient scope 403 — is real over HTTP, not just annotation.
#endregion

#region Design
// Deliberately real HTTP with isolated HttpClients — same rationale as the sibling
// Credential_List_Tests.cs/Credential_Add_Tests.cs. The retry-loop's OWN concurrency behavior
// (bounded catch-reGet-retry, contention exhaustion) is covered separately and deterministically at
// the handler seam by RevokeCredential_ConcurrencyRetry_Tests.cs — a real HTTP race is
// non-deterministic, so this file sticks to the single-actor rejection/success paths a real client
// can trigger deterministically.
// Ok_And_Reflected_Given_Own_Credential_Via_Cookie: A cookie principal starts with exactly one credential, and the last-active guard forbids revoking it — add a second so the revoke under test is legal.
// Conflict_Given_Already_Revoked_Credential: Add a second credential so the FIRST revoke of it succeeds (not blocked by the last-credential guard), then attempt to revoke the SAME one again.
#endregion

namespace CredentialRevoke_;

using AddAgentKey = TimeWarp.Architecture.Features.Identity.AddAgentKey;
using AddPasskey = TimeWarp.Architecture.Features.Identity.AddPasskey;
using GetCredentials = TimeWarp.Architecture.Features.Identity.GetCredentials;
using RevokeCredential = TimeWarp.Architecture.Features.Identity.RevokeCredential;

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

  public static async Task Unauthorized_Given_Anonymous_Revoke()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    var command = new RevokeCredential.Command { CredentialId = Guid.NewGuid() };

    HttpResponseMessage httpResponseMessage = await testApiService.GetHttpResponseMessage(command, CancellationToken.None);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Forbidden_Given_IdentityReadOnly_Bearer_Token()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId _, string _, string accessToken) =
      await CredentialCeremonyHelpers.RegisterAgentKeyAndIssueTokenAsync(WebTestServerApplication, integrationSoftwareAgentKey, [AgentScopes.IdentityRead]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    var command = new RevokeCredential.Command { CredentialId = Guid.NewGuid() };

    HttpResponseMessage httpResponseMessage = await testApiService.GetHttpResponseMessage(command, CancellationToken.None);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Ok_And_Reflected_Given_Own_Credential_Via_Cookie()
  {
    (PrincipalId _, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);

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
    AddPasskey.Response? addResultResponse =
      JsonSerializer.Deserialize<AddPasskey.Response>(await addHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    addResultResponse.ShouldNotBeNull();

    var revokeCommand = new RevokeCredential.Command { CredentialId = addResultResponse.CredentialId.Value };
    HttpResponseMessage revokeHttpResponseMessage = await testApiService.GetHttpResponseMessage(revokeCommand, CancellationToken.None);
    revokeHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

    var listQuery = new GetCredentials.Query { IncludeRevoked = true };
    HttpResponseMessage listHttpResponseMessage = await httpClient.GetAsync(listQuery.GetRouteWithQueryString());
    GetCredentials.Response? response =
      JsonSerializer.Deserialize<GetCredentials.Response>(await listHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    response.ShouldNotBeNull();
    GetCredentials.CredentialSummary revokedCredentialSummary = response.Credentials.Single(c => c.CredentialId == addResultResponse.CredentialId);
    revokedCredentialSummary.IsActive.ShouldBeFalse();
    revokedCredentialSummary.RevokedAt.ShouldNotBeNull();
  }

  public static async Task Ok_Given_Own_Credential_Via_Agent_Bearer_Token()
  {
    var firstIntegrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId _, string _, string accessToken) =
      await CredentialCeremonyHelpers.RegisterAgentKeyAndIssueTokenAsync(WebTestServerApplication, firstIntegrationSoftwareAgentKey, [AgentScopes.CredentialManage]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);

    var secondIntegrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (string publicKey, string challenge, string signature) =
      await CredentialCeremonyHelpers.BuildAgentKeyRegistrationProofAsync(WebTestServerApplication, secondIntegrationSoftwareAgentKey);
    var addCommand = new AddAgentKey.Command { PublicKey = publicKey, Challenge = challenge, Signature = signature };
    HttpResponseMessage addHttpResponseMessage = await testApiService.GetHttpResponseMessage(addCommand, CancellationToken.None);
    addHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    AddAgentKey.Response? addResultResponse =
      JsonSerializer.Deserialize<AddAgentKey.Response>(await addHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    addResultResponse.ShouldNotBeNull();

    var revokeCommand = new RevokeCredential.Command { CredentialId = addResultResponse.CredentialId.Value };
    HttpResponseMessage revokeHttpResponseMessage = await testApiService.GetHttpResponseMessage(revokeCommand, CancellationToken.None);

    revokeHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
  }

  public static async Task NotFound_Given_Another_Principals_Credential()
  {
    (PrincipalId _, string ownerCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    using HttpClient ownerHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    ownerHttpClient.DefaultRequestHeaders.Add("Cookie", ownerCookie);
    var ownerListQuery = new GetCredentials.Query();
    HttpResponseMessage ownerListHttpResponseMessage = await ownerHttpClient.GetAsync(ownerListQuery.GetRouteWithQueryString());
    GetCredentials.Response? response =
      JsonSerializer.Deserialize<GetCredentials.Response>(await ownerListHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    response.ShouldNotBeNull();
    CredentialId ownersCredentialId = response.Credentials.Single().CredentialId;

    (PrincipalId _, string attackerCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    using HttpClient attackerHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    attackerHttpClient.DefaultRequestHeaders.Add("Cookie", attackerCookie);
    var attackerTestApiService = new TestApiService(attackerHttpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);

    var revokeCommand = new RevokeCredential.Command { CredentialId = ownersCredentialId.Value };
    HttpResponseMessage revokeHttpResponseMessage = await attackerTestApiService.GetHttpResponseMessage(revokeCommand, CancellationToken.None);

    revokeHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NotFound);
  }

  public static async Task NotFound_Given_Unknown_CredentialId()
  {
    (PrincipalId _, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    var command = new RevokeCredential.Command { CredentialId = Guid.NewGuid() };

    HttpResponseMessage httpResponseMessage = await testApiService.GetHttpResponseMessage(command, CancellationToken.None);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NotFound);
  }

  public static async Task Conflict_Given_Last_Active_Credential()
  {
    (PrincipalId _, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);

    var listQuery = new GetCredentials.Query();
    HttpResponseMessage listHttpResponseMessage = await httpClient.GetAsync(listQuery.GetRouteWithQueryString());
    GetCredentials.Response? otherListResponse =
      JsonSerializer.Deserialize<GetCredentials.Response>(await listHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    otherListResponse.ShouldNotBeNull();
    CredentialId onlyCredentialId = otherListResponse.Credentials.Single().CredentialId;

    var revokeCommand = new RevokeCredential.Command { CredentialId = onlyCredentialId.Value };
    HttpResponseMessage httpResponseMessage = await testApiService.GetHttpResponseMessage(revokeCommand, CancellationToken.None);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);
  }

  public static async Task Conflict_Given_Already_Revoked_Credential()
  {
    (PrincipalId _, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);

    (string credentialId, string clientDataJson, string attestationObject) =
      await CredentialCeremonyHelpers.BuildPasskeyAttestationAsync(WebTestServerApplication, sessionCookie: sessionCookie);
    var addCommand = new AddPasskey.Command
    {
      CredentialId = credentialId,
      ClientDataJson = clientDataJson,
      AttestationObject = attestationObject
    };
    HttpResponseMessage addHttpResponseMessage = await testApiService.GetHttpResponseMessage(addCommand, CancellationToken.None);
    AddPasskey.Response? addResultResponse =
      JsonSerializer.Deserialize<AddPasskey.Response>(await addHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    addResultResponse.ShouldNotBeNull();

    var revokeCommand = new RevokeCredential.Command { CredentialId = addResultResponse.CredentialId.Value };
    HttpResponseMessage firstRevokeHttpResponseMessage = await testApiService.GetHttpResponseMessage(revokeCommand, CancellationToken.None);
    firstRevokeHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

    HttpResponseMessage secondRevokeHttpResponseMessage = await testApiService.GetHttpResponseMessage(revokeCommand, CancellationToken.None);

    secondRevokeHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);
  }

}
