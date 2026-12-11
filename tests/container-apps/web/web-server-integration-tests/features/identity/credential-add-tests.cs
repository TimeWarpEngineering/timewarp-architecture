#region Purpose
// End-to-end proof of AddPasskey/AddAgentKey endpoints: both attach to the CALLER's
// EXISTING principal (never mint a new one), and agent key rotation (add new, revoke old) leaves
// exactly one active key. After the revoke, the old key's token gets 401 and the list is read with a
// token issued from the new key.
#endregion

#region Design
// Deliberately real HTTP with isolated HttpClients — same rationale as Credential_List_Tests.cs.
// Ceremony setup goes through CredentialCeremonyHelpers; a FRESH IntegrationSoftwareAuthenticator/
// IntegrationSoftwareAgentKey per credential is what makes "add a SECOND credential to the same
// principal" possible without a handle/KeyId collision against the first (see those fixtures' own
// Design regions).
// Conflict_Given_Same_Passkey_Handle_Registered_Twice: Two INDEPENDENT ceremonies (fresh challenge each) but the SAME authenticator instance, so the underlying credential HANDLE collides — a literal replay of one already-submitted command would 400 on the one-time challenge before ever reaching the duplicate-handle check, so this is the only way to exercise that specific 409 path.
#endregion

namespace CredentialAdd_;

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

  public static async Task Unauthorized_Given_Anonymous_AddPasskey()
  {
    (string credentialId, string clientDataJson, string attestationObject) =
      await CredentialCeremonyHelpers.BuildPasskeyAttestationAsync(WebTestServerApplication);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    var command = new AddPasskey.Command
    {
      CredentialId = credentialId,
      ClientDataJson = clientDataJson,
      AttestationObject = attestationObject
    };

    HttpResponseMessage httpResponseMessage = await testApiService.GetHttpResponseMessage(command, CancellationToken.None);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Ok_With_Two_Active_Credentials_Given_AddPasskey_On_Cookie_Principal()
  {
    (PrincipalId principalId, string sessionCookie) =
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
      AttestationObject = attestationObject,
      Nickname = "second-device"
    };

    HttpResponseMessage addHttpResponseMessage = await testApiService.GetHttpResponseMessage(addCommand, CancellationToken.None);
    addHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    AddPasskey.Response? addResultResponse =
      JsonSerializer.Deserialize<AddPasskey.Response>(await addHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    addResultResponse.ShouldNotBeNull();
    addResultResponse.CredentialId.IsEmpty.ShouldBeFalse();

    var listQuery = new GetCredentials.Query();
    HttpResponseMessage listHttpResponseMessage = await httpClient.GetAsync(listQuery.GetRouteWithQueryString());
    GetCredentials.Response? response =
      JsonSerializer.Deserialize<GetCredentials.Response>(await listHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    response.ShouldNotBeNull();
    response.Credentials.Count.ShouldBe(2);
    response.Credentials.ShouldAllBe(c => c.IsActive);
    response.Credentials.ShouldContain(c => c.Nickname == "second-device");
  }

  public static async Task Captures_Registration_Context_And_Fingerprint_Given_Browser_Hints_And_UserAgent()
  {
    (PrincipalId _, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
      "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/128.0.0.0 Safari/537.36");
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);

    (string credentialId, string clientDataJson, string attestationObject) =
      await CredentialCeremonyHelpers.BuildPasskeyAttestationAsync(WebTestServerApplication, sessionCookie: sessionCookie);
    var addCommand = new AddPasskey.Command
    {
      CredentialId = credentialId,
      ClientDataJson = clientDataJson,
      AttestationObject = attestationObject,
      AuthenticatorAttachment = "platform",
      Transports = ["internal", "hybrid"]
    };

    HttpResponseMessage addHttpResponseMessage = await testApiService.GetHttpResponseMessage(addCommand, CancellationToken.None);
    addHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    AddPasskey.Response? addResultResponse =
      JsonSerializer.Deserialize<AddPasskey.Response>(await addHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    addResultResponse.ShouldNotBeNull();

    var listQuery = new GetCredentials.Query();
    HttpResponseMessage listHttpResponseMessage = await httpClient.GetAsync(listQuery.GetRouteWithQueryString());
    string listJson = await listHttpResponseMessage.Content.ReadAsStringAsync();
    GetCredentials.Response? response =
      JsonSerializer.Deserialize<GetCredentials.Response>(listJson, ContractSerializationDefaults.JsonSerializerOptions);
    response.ShouldNotBeNull();

    GetCredentials.CredentialSummary addedCredentialSummary = response.Credentials.Single(c => c.CredentialId == addResultResponse.CredentialId);
    addedCredentialSummary.RegisteredWith.AuthenticatorAttachment.ShouldBe(AuthenticatorAttachment.Platform);
    addedCredentialSummary.RegisteredWith.Browser.ShouldBe("Chrome");
    addedCredentialSummary.RegisteredWith.Os.ShouldBe("Windows");
    addedCredentialSummary.Nickname.ShouldBeNull();
    addedCredentialSummary.Fingerprint.Length.ShouldBe(CredentialFingerprint.Length);
    addedCredentialSummary.Fingerprint.ShouldAllBe(c => Uri.IsHexDigit(c) && !char.IsUpper(c));

    GetCredentials.CredentialSummary firstCredentialSummary = response.Credentials.Single(c => c.CredentialId != addResultResponse.CredentialId);
    firstCredentialSummary.RegisteredWith.IsUnknown.ShouldBeTrue();
    firstCredentialSummary.Fingerprint.ShouldNotBe(addedCredentialSummary.Fingerprint);

    listJson.ShouldNotContain("Mozilla");
    listJson.ShouldNotContain("AppleWebKit");
  }

  public static async Task Conflict_Given_Same_Passkey_Handle_Registered_Twice()
  {
    (PrincipalId _, string sessionCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);

    var integrationSoftwareAuthenticator = new IntegrationSoftwareAuthenticator();

    (string firstCredentialId, string firstClientDataJson, string firstAttestationObject) =
      await CredentialCeremonyHelpers.BuildPasskeyAttestationAsync(WebTestServerApplication, integrationSoftwareAuthenticator, sessionCookie);
    var firstCommand = new AddPasskey.Command
    {
      CredentialId = firstCredentialId,
      ClientDataJson = firstClientDataJson,
      AttestationObject = firstAttestationObject
    };
    HttpResponseMessage firstHttpResponseMessage = await testApiService.GetHttpResponseMessage(firstCommand, CancellationToken.None);
    firstHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

    (string secondCredentialId, string secondClientDataJson, string secondAttestationObject) =
      await CredentialCeremonyHelpers.BuildPasskeyAttestationAsync(WebTestServerApplication, integrationSoftwareAuthenticator, sessionCookie);
    var secondCommand = new AddPasskey.Command
    {
      CredentialId = secondCredentialId,
      ClientDataJson = secondClientDataJson,
      AttestationObject = secondAttestationObject
    };
    HttpResponseMessage secondHttpResponseMessage = await testApiService.GetHttpResponseMessage(secondCommand, CancellationToken.None);
    secondHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);
  }

  public static async Task Ok_With_Two_Active_Credentials_Given_AddAgentKey_On_Bearer_Principal()
  {
    var firstIntegrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId principalId, string _, string accessToken) =
      await CredentialCeremonyHelpers.RegisterAgentKeyAndIssueTokenAsync(WebTestServerApplication, firstIntegrationSoftwareAgentKey, [AgentScopes.CredentialManage]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);

    var secondIntegrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (string publicKey, string challenge, string signature) =
      await CredentialCeremonyHelpers.BuildAgentKeyRegistrationProofAsync(WebTestServerApplication, secondIntegrationSoftwareAgentKey);
    var addCommand = new AddAgentKey.Command
    {
      PublicKey = publicKey,
      Challenge = challenge,
      Signature = signature,
      Nickname = "rotated-key"
    };

    HttpResponseMessage addHttpResponseMessage = await testApiService.GetHttpResponseMessage(addCommand, CancellationToken.None);
    addHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    AddAgentKey.Response? addResultResponse =
      JsonSerializer.Deserialize<AddAgentKey.Response>(await addHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    addResultResponse.ShouldNotBeNull();

    var listQuery = new GetCredentials.Query();
    HttpResponseMessage listHttpResponseMessage = await httpClient.GetAsync(listQuery.GetRouteWithQueryString());
    GetCredentials.Response? response =
      JsonSerializer.Deserialize<GetCredentials.Response>(await listHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    response.ShouldNotBeNull();
    response.Credentials.Count.ShouldBe(2);
    response.Credentials.ShouldAllBe(c => c.IsActive);
  }

  public static async Task Ok_With_One_Active_Key_Given_Rotation_Adds_New_Then_Revokes_Old()
  {
    var originalIntegrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId _, string _, string accessToken) =
      await CredentialCeremonyHelpers.RegisterAgentKeyAndIssueTokenAsync(WebTestServerApplication, originalIntegrationSoftwareAgentKey, [AgentScopes.CredentialManage]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);

    var listBeforeQuery = new GetCredentials.Query();
    HttpResponseMessage listBeforeHttpResponseMessage = await httpClient.GetAsync(listBeforeQuery.GetRouteWithQueryString());
    GetCredentials.Response? response =
      JsonSerializer.Deserialize<GetCredentials.Response>(await listBeforeHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    response.ShouldNotBeNull();
    response.Credentials.Count.ShouldBe(1);
    CredentialId originalCredentialId = response.Credentials[0].CredentialId;

    var newIntegrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (string publicKey, string challenge, string signature) =
      await CredentialCeremonyHelpers.BuildAgentKeyRegistrationProofAsync(WebTestServerApplication, newIntegrationSoftwareAgentKey);
    var addCommand = new AddAgentKey.Command
    {
      PublicKey = publicKey,
      Challenge = challenge,
      Signature = signature
    };
    HttpResponseMessage addHttpResponseMessage = await testApiService.GetHttpResponseMessage(addCommand, CancellationToken.None);
    addHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    AddAgentKey.Response? addResponse =
      JsonSerializer.Deserialize<AddAgentKey.Response>(await addHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    addResponse.ShouldNotBeNull();

    var revokeCommand = new RevokeCredential.Command { CredentialId = originalCredentialId };
    HttpResponseMessage revokeHttpResponseMessage = await testApiService.GetHttpResponseMessage(revokeCommand, CancellationToken.None);
    revokeHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

    var revokedTokenQuery = new GetCredentials.Query();
    HttpResponseMessage revokedTokenHttpResponseMessage = await httpClient.GetAsync(revokedTokenQuery.GetRouteWithQueryString());
    revokedTokenHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

    string newAccessToken =
      await CredentialCeremonyHelpers.IssueAgentTokenAsync(WebTestServerApplication, newIntegrationSoftwareAgentKey, addResponse.KeyId, [AgentScopes.CredentialManage]);
    using HttpClient newKeyHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    newKeyHttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", newAccessToken);

    var listAfterQuery = new GetCredentials.Query();
    HttpResponseMessage listAfterHttpResponseMessage = await newKeyHttpClient.GetAsync(listAfterQuery.GetRouteWithQueryString());
    listAfterHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    GetCredentials.Response? otherListAfterResponse =
      JsonSerializer.Deserialize<GetCredentials.Response>(await listAfterHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    otherListAfterResponse.ShouldNotBeNull();
    otherListAfterResponse.Credentials.Count.ShouldBe(1);
    otherListAfterResponse.Credentials[0].CredentialId.ShouldNotBe(originalCredentialId);
  }

  public static async Task Conflict_Given_Passkey_Handle_Already_Owned_By_Another_Principal()
  {
    var sharedIntegrationSoftwareAuthenticator = new IntegrationSoftwareAuthenticator();

    (PrincipalId principalAPrincipalId, string principalACookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication, sharedIntegrationSoftwareAuthenticator);

    (PrincipalId principalBPrincipalId, string principalBCookie) =
      await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    using HttpClient principalBHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    principalBHttpClient.DefaultRequestHeaders.Add("Cookie", principalBCookie);
    var principalBTestApiService = new TestApiService(principalBHttpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);

    (string credentialId, string clientDataJson, string attestationObject) =
      await CredentialCeremonyHelpers.BuildPasskeyAttestationAsync(WebTestServerApplication, sharedIntegrationSoftwareAuthenticator, principalBCookie);
    var addCommand = new AddPasskey.Command
    {
      CredentialId = credentialId,
      ClientDataJson = clientDataJson,
      AttestationObject = attestationObject
    };

    HttpResponseMessage httpResponseMessage = await principalBTestApiService.GetHttpResponseMessage(addCommand, CancellationToken.None);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);

    using HttpClient principalBReadHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    principalBReadHttpClient.DefaultRequestHeaders.Add("Cookie", principalBCookie);
    var principalBListQuery = new GetCredentials.Query();
    HttpResponseMessage principalBListHttpResponseMessage = await principalBReadHttpClient.GetAsync(principalBListQuery.GetRouteWithQueryString());
    GetCredentials.Response? otherPrincipalBListResponse = JsonSerializer.Deserialize<GetCredentials.Response>
      (await principalBListHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    otherPrincipalBListResponse.ShouldNotBeNull();
    otherPrincipalBListResponse.Credentials.Count.ShouldBe(1);

    using HttpClient principalAHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    principalAHttpClient.DefaultRequestHeaders.Add("Cookie", principalACookie);
    var principalAListQuery = new GetCredentials.Query();
    HttpResponseMessage principalAListHttpResponseMessage = await principalAHttpClient.GetAsync(principalAListQuery.GetRouteWithQueryString());
    GetCredentials.Response? otherPrincipalAListResponse = JsonSerializer.Deserialize<GetCredentials.Response>
      (await principalAListHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    otherPrincipalAListResponse.ShouldNotBeNull();
    otherPrincipalAListResponse.Credentials.Count.ShouldBe(1);
    otherPrincipalAListResponse.Credentials[0].IsActive.ShouldBeTrue();
  }

  public static async Task Conflict_Given_AgentKey_Handle_Already_Owned_By_Another_Principal()
  {
    var principalAIntegrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId principalAPrincipalId, string principalAKeyId, string principalAToken) =
      await CredentialCeremonyHelpers.RegisterAgentKeyAndIssueTokenAsync(WebTestServerApplication, principalAIntegrationSoftwareAgentKey, [AgentScopes.CredentialManage]);

    var principalBIntegrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId principalBPrincipalId, string _, string principalBToken) =
      await CredentialCeremonyHelpers.RegisterAgentKeyAndIssueTokenAsync(WebTestServerApplication, principalBIntegrationSoftwareAgentKey, [AgentScopes.CredentialManage]);

    using HttpClient principalBHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    principalBHttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", principalBToken);
    var principalBTestApiService = new TestApiService(principalBHttpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);

    (string publicKey, string challenge, string signature) =
      await CredentialCeremonyHelpers.BuildAgentKeyRegistrationProofAsync(WebTestServerApplication, principalAIntegrationSoftwareAgentKey);
    var addCommand = new AddAgentKey.Command { PublicKey = publicKey, Challenge = challenge, Signature = signature };

    HttpResponseMessage httpResponseMessage = await principalBTestApiService.GetHttpResponseMessage(addCommand, CancellationToken.None);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);

    var principalBListQuery = new GetCredentials.Query();
    HttpResponseMessage principalBListHttpResponseMessage = await principalBHttpClient.GetAsync(principalBListQuery.GetRouteWithQueryString());
    GetCredentials.Response? otherPrincipalBListResponse = JsonSerializer.Deserialize<GetCredentials.Response>
      (await principalBListHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    otherPrincipalBListResponse.ShouldNotBeNull();
    otherPrincipalBListResponse.Credentials.Count.ShouldBe(1);

    using HttpClient principalAHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    principalAHttpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", principalAToken);
    var principalAListQuery = new GetCredentials.Query();
    HttpResponseMessage principalAListHttpResponseMessage = await principalAHttpClient.GetAsync(principalAListQuery.GetRouteWithQueryString());
    GetCredentials.Response? otherPrincipalAListResponse = JsonSerializer.Deserialize<GetCredentials.Response>
      (await principalAListHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    otherPrincipalAListResponse.ShouldNotBeNull();
    otherPrincipalAListResponse.Credentials.Count.ShouldBe(1);
    otherPrincipalAListResponse.Credentials[0].IsActive.ShouldBeTrue();
  }

}
