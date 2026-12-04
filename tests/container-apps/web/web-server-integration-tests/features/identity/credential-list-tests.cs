#region Purpose
// End-to-end proof of GetCredentials endpoint: both auth schemes can list their OWN
// credentials, revoked entries are hidden unless asked for, an anonymous caller is rejected, and —
// load-bearing, security — the wire response never carries Handle/PublicMaterial.
#endregion

#region Design
// Deliberately real HTTP with isolated HttpClients — same rationale as Roles_Authorization_Tests.cs's
// Design region (only a real round-trip through the ASP.NET Core pipeline exercises
// [EndpointAuthorize(Policy=credential.manage.self, AuthenticationSchemes=identity-session,agent-token)]). Ceremony
// setup goes through CredentialCeremonyHelpers (see that file's Design region for why the
// setup is shared rather than duplicated per file).
// The no-secret-material assertion is two layers: a STRUCTURAL check
// (reflection over CredentialSummary's own property set) is the real guarantee and cannot false-fail
// on Label content, plus the wire-level json.ShouldNotContain as belt-and-suspenders (matches the
// plan's explicit "pin with json.ShouldNotContain" instruction) — it would catch a future contract
// change that added the fields back even if a reviewer forgot to update the reflection check. The
// wire check alone was fragile: a Label containing the substring "handle" would false-fail it, which
// is exactly why the structural check is the one this test actually trusts.
#endregion

namespace CredentialList_;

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

  public static async Task Unauthorized_Given_Anonymous_Request()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    var query = new GetCredentials.Query();

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(query.GetRouteWithQueryString());

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Ok_With_Own_Credential_Given_Cookie_Session()
  {
    (PrincipalId _, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    var query = new GetCredentials.Query();

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(query.GetRouteWithQueryString());

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldContain("\"credentialType\":\"Passkey\"");
    json.ShouldContain("\"isActive\":true");
  }

  public static async Task Ok_With_Own_Credential_Given_Agent_Bearer_Token()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId _, string _, string accessToken) =
      await CredentialCeremonyHelpers.RegisterAgentKeyAndIssueTokenAsync(WebTestServerApplication, integrationSoftwareAgentKey, [AgentScopes.CredentialManage]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    var query = new GetCredentials.Query();

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(query.GetRouteWithQueryString());

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldContain("\"credentialType\":\"AgentKey\"");
    json.ShouldContain("\"isActive\":true");
  }

  public static async Task Forbidden_Given_IdentityReadOnly_Bearer_Token()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId _, string _, string accessToken) =
      await CredentialCeremonyHelpers.RegisterAgentKeyAndIssueTokenAsync(WebTestServerApplication, integrationSoftwareAgentKey, [AgentScopes.IdentityRead]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    var query = new GetCredentials.Query();

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(query.GetRouteWithQueryString());

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Excludes_Revoked_By_Default_And_Includes_When_Asked()
  {
    (PrincipalId _, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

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

    var activeOnlyQuery = new GetCredentials.Query { IncludeRevoked = false };
    HttpResponseMessage activeOnlyHttpResponseMessage = await httpClient.GetAsync(activeOnlyQuery.GetRouteWithQueryString());
    GetCredentials.Response? response = JsonSerializer.Deserialize<GetCredentials.Response>
      (await activeOnlyHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    response.ShouldNotBeNull();
    response.Credentials.Count.ShouldBe(1);
    response.Credentials[0].IsActive.ShouldBeTrue();

    var allQuery = new GetCredentials.Query { IncludeRevoked = true };
    HttpResponseMessage allHttpResponseMessage = await httpClient.GetAsync(allQuery.GetRouteWithQueryString());
    GetCredentials.Response? otherAllResponse = JsonSerializer.Deserialize<GetCredentials.Response>
      (await allHttpResponseMessage.Content.ReadAsStringAsync(), ContractSerializationDefaults.JsonSerializerOptions);
    otherAllResponse.ShouldNotBeNull();
    otherAllResponse.Credentials.Count.ShouldBe(2);
    otherAllResponse.Credentials.Count(c => !c.IsActive).ShouldBe(1);
  }

  public static async Task Never_Serializes_Handle_Or_PublicMaterial()
  {
    string[] propertyNames = typeof(GetCredentials.CredentialSummary).GetProperties().Select(p => p.Name).ToArray();
    propertyNames.ShouldNotContain(nameof(Credential.Handle));
    propertyNames.ShouldNotContain(nameof(Credential.PublicMaterial));

    (PrincipalId _, string sessionCookie) = await CredentialCeremonyHelpers.RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    var query = new GetCredentials.Query();

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(query.GetRouteWithQueryString());

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.ToLowerInvariant().ShouldNotContain("handle");
    json.ToLowerInvariant().ShouldNotContain("publicmaterial");
  }

}
