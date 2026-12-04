#region Purpose
// End-to-end proof of RenameCredential endpoint over real HTTP: the caller can rename
// their OWN credential (cookie and bearer), validation rejects an oversize nickname, and another
// principal's credential is a 404 indistinguishable from an unknown id.
#endregion

#region Design
// Real HTTP with isolated HttpClients — same rationale as Credential_Revoke_Tests.cs (only a real
// round-trip exercises [EndpointAuthorize(Policy=credential.manage.self)] on the dual scheme). The
// handler-level happy/404/validator matrix lives in the co-located rename-credential-tests.cs
// runfile; this file pins the HTTP seam (route, auth, status mapping, and that GetCredentials reflects
// the new nickname while Label stays the provider name).
#endregion

namespace CredentialRename_;

using RenameCredential = TimeWarp.Architecture.Features.Identity.RenameCredential;
using GetCredentials = TimeWarp.Architecture.Features.Identity.GetCredentials;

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

  public static async Task Unauthorized_Given_Anonymous_Rename()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    var command = new RenameCredential.Command { CredentialId = Guid.NewGuid(), Nickname = "x" };

    HttpResponseMessage httpResponseMessage = await testApiService.GetHttpResponseMessage(command, CancellationToken.None);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Ok_And_Reflected_Given_Own_Credential_Via_Cookie()
  {
    (PrincipalId _, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);

    GetCredentials.Response beforeResponse = await ListAsync(httpClient);
    GetCredentials.CredentialSummary targetCredentialSummary = beforeResponse.Credentials.Single();
    targetCredentialSummary.Nickname.ShouldBeNull();

    var command = new RenameCredential.Command { CredentialId = targetCredentialSummary.CredentialId.Value, Nickname = "  Work laptop " };
    HttpResponseMessage httpResponseMessage = await testApiService.GetHttpResponseMessage(command, CancellationToken.None);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

    GetCredentials.CredentialSummary afterCredentialSummary = (await ListAsync(httpClient)).Credentials.Single();
    afterCredentialSummary.Nickname.ShouldBe("Work laptop");
    afterCredentialSummary.Label.ShouldBe(targetCredentialSummary.Label);
    afterCredentialSummary.Fingerprint.ShouldBe(targetCredentialSummary.Fingerprint);
  }

  public static async Task Ok_Given_Own_Credential_Via_Agent_Bearer_Token()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId _, string _, string accessToken) =
      await CredentialCeremonyHelpers.RegisterAgentKeyAndIssueTokenAsync(WebTestServerApplication, integrationSoftwareAgentKey, [AgentScopes.CredentialManage]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);

    GetCredentials.CredentialSummary targetCredentialSummary = (await ListAsync(httpClient)).Credentials.Single();
    var command = new RenameCredential.Command { CredentialId = targetCredentialSummary.CredentialId.Value, Nickname = "ci-runner" };

    HttpResponseMessage httpResponseMessage = await testApiService.GetHttpResponseMessage(command, CancellationToken.None);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    (await ListAsync(httpClient)).Credentials.Single().Nickname.ShouldBe("ci-runner");
  }

  public static async Task ValidationError_Given_Oversize_Nickname()
  {
    (PrincipalId _, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    var testApiService = new TestApiService(httpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);
    GetCredentials.CredentialSummary targetCredentialSummary = (await ListAsync(httpClient)).Credentials.Single();

    var command = new RenameCredential.Command
    {
      CredentialId = targetCredentialSummary.CredentialId.Value,
      Nickname = new string('x', Credential.MaxNicknameLength + 1)
    };

    HttpResponseMessage httpResponseMessage = await testApiService.GetHttpResponseMessage(command, CancellationToken.None);

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    (await ListAsync(httpClient)).Credentials.Single().Nickname.ShouldBeNull();
  }

  public static async Task NotFound_Given_Another_Principals_Credential_And_Unknown_Id_Alike()
  {
    (PrincipalId _, string victimCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    using HttpClient victimHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    victimHttpClient.DefaultRequestHeaders.Add("Cookie", victimCookie);
    GetCredentials.CredentialSummary victimCredentialSummary = (await ListAsync(victimHttpClient)).Credentials.Single();

    (PrincipalId _, string attackerCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    using HttpClient attackerHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    attackerHttpClient.DefaultRequestHeaders.Add("Cookie", attackerCookie);
    var testApiService = new TestApiService(attackerHttpClient, ContractSerializationDefaults.JsonSerializerOptions, bearerToken: null);

    HttpResponseMessage crossPrincipalHttpResponseMessage = await testApiService.GetHttpResponseMessage(
      new RenameCredential.Command { CredentialId = victimCredentialSummary.CredentialId.Value, Nickname = "hijacked" },
      CancellationToken.None);
    HttpResponseMessage unknownHttpResponseMessage = await testApiService.GetHttpResponseMessage(
      new RenameCredential.Command { CredentialId = Guid.NewGuid(), Nickname = "ghost" },
      CancellationToken.None);

    crossPrincipalHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    unknownHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    (await crossPrincipalHttpResponseMessage.Content.ReadAsStringAsync()).ShouldBe(await unknownHttpResponseMessage.Content.ReadAsStringAsync());
    (await ListAsync(victimHttpClient)).Credentials.Single().Nickname.ShouldBeNull();
  }

  private static async Task<GetCredentials.Response> ListAsync(HttpClient httpClient)
  {
    var query = new GetCredentials.Query { IncludeRevoked = true };
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(query.GetRouteWithQueryString());
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    GetCredentials.Response? parsedResponse =
      JsonSerializer.Deserialize<GetCredentials.Response>(await httpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    parsedResponse.ShouldNotBeNull();
    return parsedResponse;
  }
}
