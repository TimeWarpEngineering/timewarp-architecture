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

  private static HostGraph? Graph;
  private static WebTestServerApplication Web => Graph!.Web!;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Returns_>();

  public static async Task SetupOnce()
  {
#if(api)
    Graph = await HostGraphFactory.CreateWebWithApiAsync();
#else
    Graph = await HostGraphFactory.CreateWebAsync();
#endif
  }

  public static async Task CleanUpOnce()
  {
    if (Graph is not null)
    {
      await Graph.DisposeAsync();
      Graph = null;
    }
  }

  public static async Task Unauthorized_Given_Anonymous_Revoke()
  {
    using HttpClient client = new() { BaseAddress = Web.HttpClient.BaseAddress };
    var testApiService = new TestApiService(client, ContractSerializationDefaults.Options, bearerToken: null);
    var command = new RevokeCredential.Command { CredentialId = Guid.NewGuid() };

    HttpResponseMessage response = await testApiService.GetHttpResponseMessage(command, CancellationToken.None);

    response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Forbidden_Given_IdentityReadOnly_Bearer_Token()
  {
    var key = new IntegrationSoftwareAgentKey();
    (PrincipalId _, string _, string accessToken) =
      await CredentialCeremonyHelpers.RegisterAgentKeyAndIssueTokenAsync(Web, key, [AgentScopes.IdentityRead]);

    using HttpClient client = new() { BaseAddress = Web.HttpClient.BaseAddress };
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    var testApiService = new TestApiService(client, ContractSerializationDefaults.Options, bearerToken: null);
    var command = new RevokeCredential.Command { CredentialId = Guid.NewGuid() };

    HttpResponseMessage response = await testApiService.GetHttpResponseMessage(command, CancellationToken.None);

    response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Ok_And_Reflected_Given_Own_Credential_Via_Cookie()
  {
    (PrincipalId _, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(Web);

    using HttpClient client = new() { BaseAddress = Web.HttpClient.BaseAddress };
    client.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    var testApiService = new TestApiService(client, ContractSerializationDefaults.Options, bearerToken: null);

    (string credentialId, string clientDataJson, string attestationObject) =
      await CredentialCeremonyHelpers.BuildPasskeyAttestationAsync(Web, sessionCookie: sessionCookie);
    var addCommand = new AddPasskey.Command
    {
      CredentialId = credentialId,
      ClientDataJson = clientDataJson,
      AttestationObject = attestationObject
    };
    HttpResponseMessage addResponse = await testApiService.GetHttpResponseMessage(addCommand, CancellationToken.None);
    addResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    AddPasskey.Response? addResult =
      JsonSerializer.Deserialize<AddPasskey.Response>(await addResponse.Content.ReadAsStringAsync(), ContractSerializationDefaults.Options);
    addResult.ShouldNotBeNull();

    var revokeCommand = new RevokeCredential.Command { CredentialId = addResult.CredentialId.Value };
    HttpResponseMessage revokeResponse = await testApiService.GetHttpResponseMessage(revokeCommand, CancellationToken.None);
    revokeResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

    var listQuery = new GetCredentials.Query { IncludeRevoked = true };
    HttpResponseMessage listResponse = await client.GetAsync(listQuery.GetRouteWithQueryString());
    GetCredentials.Response? list =
      JsonSerializer.Deserialize<GetCredentials.Response>(await listResponse.Content.ReadAsStringAsync(), ContractSerializationDefaults.Options);
    list.ShouldNotBeNull();
    GetCredentials.CredentialSummary revoked = list.Credentials.Single(c => c.Id == addResult.CredentialId);
    revoked.IsActive.ShouldBeFalse();
    revoked.RevokedAt.ShouldNotBeNull();
  }

  public static async Task Ok_Given_Own_Credential_Via_Agent_Bearer_Token()
  {
    var firstKey = new IntegrationSoftwareAgentKey();
    (PrincipalId _, string _, string accessToken) =
      await CredentialCeremonyHelpers.RegisterAgentKeyAndIssueTokenAsync(Web, firstKey, [AgentScopes.CredentialManage]);

    using HttpClient client = new() { BaseAddress = Web.HttpClient.BaseAddress };
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    var testApiService = new TestApiService(client, ContractSerializationDefaults.Options, bearerToken: null);

    var secondKey = new IntegrationSoftwareAgentKey();
    (string publicKey, string challenge, string signature) =
      await CredentialCeremonyHelpers.BuildAgentKeyRegistrationProofAsync(Web, secondKey);
    var addCommand = new AddAgentKey.Command { PublicKey = publicKey, Challenge = challenge, Signature = signature };
    HttpResponseMessage addResponse = await testApiService.GetHttpResponseMessage(addCommand, CancellationToken.None);
    addResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    AddAgentKey.Response? addResult =
      JsonSerializer.Deserialize<AddAgentKey.Response>(await addResponse.Content.ReadAsStringAsync(), ContractSerializationDefaults.Options);
    addResult.ShouldNotBeNull();

    var revokeCommand = new RevokeCredential.Command { CredentialId = addResult.CredentialId.Value };
    HttpResponseMessage revokeResponse = await testApiService.GetHttpResponseMessage(revokeCommand, CancellationToken.None);

    revokeResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
  }

  public static async Task NotFound_Given_Another_Principals_Credential()
  {
    (PrincipalId _, string ownerCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(Web);
    using HttpClient ownerClient = new() { BaseAddress = Web.HttpClient.BaseAddress };
    ownerClient.DefaultRequestHeaders.Add("Cookie", ownerCookie);
    var ownerListQuery = new GetCredentials.Query();
    HttpResponseMessage ownerListResponse = await ownerClient.GetAsync(ownerListQuery.GetRouteWithQueryString());
    GetCredentials.Response? ownerList =
      JsonSerializer.Deserialize<GetCredentials.Response>(await ownerListResponse.Content.ReadAsStringAsync(), ContractSerializationDefaults.Options);
    ownerList.ShouldNotBeNull();
    CredentialId ownersCredentialId = ownerList.Credentials.Single().Id;

    (PrincipalId _, string attackerCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(Web);
    using HttpClient attackerClient = new() { BaseAddress = Web.HttpClient.BaseAddress };
    attackerClient.DefaultRequestHeaders.Add("Cookie", attackerCookie);
    var attackerApiService = new TestApiService(attackerClient, ContractSerializationDefaults.Options, bearerToken: null);

    var revokeCommand = new RevokeCredential.Command { CredentialId = ownersCredentialId.Value };
    HttpResponseMessage revokeResponse = await attackerApiService.GetHttpResponseMessage(revokeCommand, CancellationToken.None);

    revokeResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
  }

  public static async Task NotFound_Given_Unknown_CredentialId()
  {
    (PrincipalId _, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(Web);

    using HttpClient client = new() { BaseAddress = Web.HttpClient.BaseAddress };
    client.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    var testApiService = new TestApiService(client, ContractSerializationDefaults.Options, bearerToken: null);
    var command = new RevokeCredential.Command { CredentialId = Guid.NewGuid() };

    HttpResponseMessage response = await testApiService.GetHttpResponseMessage(command, CancellationToken.None);

    response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
  }

  public static async Task Conflict_Given_Last_Active_Credential()
  {
    (PrincipalId _, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(Web);

    using HttpClient client = new() { BaseAddress = Web.HttpClient.BaseAddress };
    client.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    var testApiService = new TestApiService(client, ContractSerializationDefaults.Options, bearerToken: null);

    var listQuery = new GetCredentials.Query();
    HttpResponseMessage listResponse = await client.GetAsync(listQuery.GetRouteWithQueryString());
    GetCredentials.Response? list =
      JsonSerializer.Deserialize<GetCredentials.Response>(await listResponse.Content.ReadAsStringAsync(), ContractSerializationDefaults.Options);
    list.ShouldNotBeNull();
    CredentialId onlyCredentialId = list.Credentials.Single().Id;

    var revokeCommand = new RevokeCredential.Command { CredentialId = onlyCredentialId.Value };
    HttpResponseMessage response = await testApiService.GetHttpResponseMessage(revokeCommand, CancellationToken.None);

    response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
  }

  public static async Task Conflict_Given_Already_Revoked_Credential()
  {
    (PrincipalId _, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(Web);

    using HttpClient client = new() { BaseAddress = Web.HttpClient.BaseAddress };
    client.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    var testApiService = new TestApiService(client, ContractSerializationDefaults.Options, bearerToken: null);

    (string credentialId, string clientDataJson, string attestationObject) =
      await CredentialCeremonyHelpers.BuildPasskeyAttestationAsync(Web, sessionCookie: sessionCookie);
    var addCommand = new AddPasskey.Command
    {
      CredentialId = credentialId,
      ClientDataJson = clientDataJson,
      AttestationObject = attestationObject
    };
    HttpResponseMessage addResponse = await testApiService.GetHttpResponseMessage(addCommand, CancellationToken.None);
    AddPasskey.Response? addResult =
      JsonSerializer.Deserialize<AddPasskey.Response>(await addResponse.Content.ReadAsStringAsync(), ContractSerializationDefaults.Options);
    addResult.ShouldNotBeNull();

    var revokeCommand = new RevokeCredential.Command { CredentialId = addResult.CredentialId.Value };
    HttpResponseMessage firstRevokeResponse = await testApiService.GetHttpResponseMessage(revokeCommand, CancellationToken.None);
    firstRevokeResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

    HttpResponseMessage secondRevokeResponse = await testApiService.GetHttpResponseMessage(revokeCommand, CancellationToken.None);

    secondRevokeResponse.StatusCode.ShouldBe(HttpStatusCode.Conflict);
  }

}
