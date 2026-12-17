#region Purpose
// End-to-end proof that admin Roles endpoints require permissions, not any
// authenticated principal ( identity-session-only posture is retired for Roles).
#endregion

#region Design
// Deliberately real HTTP with isolated HttpClients — never WebTestServerApplication.Send
// (ScopedSender, in-process mediator). That is precisely the reason the pre-110 bug was invisible:
// Roles_Endpoint_Tests.cs (RolesEndpoints_) uses .Send() throughout, which bypasses ASP.NET Core's
// authentication/authorization middleware entirely (no HttpContext, no [EndpointAuthorize] policy
// evaluation) — those tests stayed green whether the generated endpoint was AllowAnonymous() or
// Policies("..."), so they could never have caught this class of bug and still can't. Only a real
// HTTP round-trip through the actual ASP.NET Core pipeline exercises FastEndpoints' Policies(...)
// enforcement.
// The passkey-ceremony cookie mint here duplicates Passkey_Registration_Tests.cs's flow rather than
// calling into it — small deliberate duplication (same rationale as
// IntegrationSoftwareAuthenticator's own Design region: reaching across test files for ~15 lines
// isn't worth the coupling). Each test builds its own isolated HttpClient (never the shared
// WebTestServerApplication.HttpClient) for the SAME per-class-fixture-sharing reason documented in
// Passkey_Registration_Tests.cs's Design region — an anonymous-request test and an
// authenticated-request test must not leak cookies between them via an ambient jar.
// Member-only → 403; Administrator seed permissions → Get 200; Administrator with
// admin.roles.read only (manage stripped via IRolePermissionStore) → Create 403. An ordinary
// agent bearer is 403: the route accepts the agent scheme so a linked agent can act for an
// administrator (task 409), and agent scopes never expand to admin.*.
// Forbidden_Given_Passkey_Member_Only_Session: First human passkey claims Administrator — force Member-only for this case.
#endregion

namespace RolesAuthorization_;

using CompleteAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.CompleteAgentKeyRegistration;
using CompleteAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.CompleteAgentTokenIssuance;
using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using GetCurrentSession = TimeWarp.Architecture.Features.Identity.GetCurrentSession;
using GetRoles = TimeWarp.Architecture.Features.Admin.Roles.GetRoles;
using StartAgentKeyRegistration = TimeWarp.Architecture.Features.Identity.StartAgentKeyRegistration;
using StartAgentTokenIssuance = TimeWarp.Architecture.Features.Identity.StartAgentTokenIssuance;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;
using IRoleStore = TimeWarp.Architecture.Features.Admin.Roles.Application.IRoleStore;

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

  public static async Task Unauthorized_Given_Anonymous_Get()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/admin/roles");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Unauthorized_Given_Anonymous_Post()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    const string requestJson = """{"userId":"11111111-1111-1111-1111-111111111111","name":"Auditor","description":"Read-only access."}""";

    HttpResponseMessage httpResponseMessage = await httpClient.PostAsync
      ("api/admin/roles", new StringContent(requestJson, Encoding.UTF8, "application/json"));

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Forbidden_Given_Passkey_Member_Only_Session()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie();
    await ForceMemberOnlyAsync(principalId);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

    var query = new GetRoles.Query();
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(query.GetRouteWithQueryString());

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Forbidden_Create_Given_Passkey_Member_Only_Session()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie();
    await ForceMemberOnlyAsync(principalId);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    const string requestJson = """{"userId":"11111111-1111-1111-1111-111111111111","name":"Auditor","description":"Read-only access."}""";

    HttpResponseMessage httpResponseMessage = await httpClient.PostAsync(
      "api/admin/roles",
      new StringContent(requestJson, Encoding.UTF8, "application/json"));

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Ok_With_Seeded_Roles_Given_Administrator_Via_Role_Store()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie();

    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

    var query = new GetRoles.Query();
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(query.GetRouteWithQueryString());

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldContain("Administrator");
  }

  public static async Task Forbidden_Create_Given_Administrator_With_Roles_Read_Only()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie();

    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    IRolePermissionStore rolePermissionStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRolePermissionStore>();
    IRoleStore roleAggregatesRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);

    IReadOnlyList<string> originalAdminPermissions =
      await rolePermissionStore.GetPermissionIdsForRoleAsync(RoleIds.AdministratorRoleId);
    try
    {
      await roleAggregatesRoleStore.SetPermissionIdsForRoleAsync(
        RoleIds.AdministratorRoleId,
        [
          PermissionIds.AdminAccess,
          PermissionIds.AdminRolesRead,
          PermissionIds.AdminPrincipalsRead,
          PermissionIds.ProfileRead,
          PermissionIds.SettingsRead,
        ]);

      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

      var query = new GetRoles.Query();
      HttpResponseMessage getHttpResponseMessage = await httpClient.GetAsync(query.GetRouteWithQueryString());
      getHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

      const string requestJson =
        """{"userId":"11111111-1111-1111-1111-111111111111","name":"ReadOnlyDenied","description":"Must not create without manage."}""";
      HttpResponseMessage createHttpResponseMessage = await httpClient.PostAsync(
        "api/admin/roles",
        new StringContent(requestJson, Encoding.UTF8, "application/json"));
      createHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
    finally
    {
      await roleAggregatesRoleStore.SetPermissionIdsForRoleAsync(RoleIds.AdministratorRoleId, originalAdminPermissions);
    }
  }

  public static async Task Forbidden_Given_Agent_Bearer_Token_No_Cookie()
  {
    (string accessToken, IntegrationSoftwareAgentKey integrationSoftwareAgentKey) = await RegisterAndIssueAgentBearerToken();

    using HttpClient httpClient = BoundAgentHttp.Create(
      WebTestServerApplication.HttpClient.BaseAddress,
      accessToken,
      integrationSoftwareAgentKey);

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/admin/roles");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  private static async Task<(string AccessToken, IntegrationSoftwareAgentKey IntegrationSoftwareAgentKey)> RegisterAndIssueAgentBearerToken()
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();

    OneOf<StartAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> registerStart =
      await WebTestServerApplication.GetResponse<StartAgentKeyRegistration.Response>(new StartAgentKeyRegistration.Command(), CancellationToken.None);
    byte[] registerChallenge = Base64Url.DecodeFromChars(registerStart.AsT0.Challenge);
    byte[] registerSignature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.Registration, registerChallenge);

    var registerCommand = new CompleteAgentKeyRegistration.Command
    {
      PublicKey = Base64Url.EncodeToString(integrationSoftwareAgentKey.SpkiPublicKey),
      Challenge = Base64Url.EncodeToString(registerChallenge),
      Signature = Base64Url.EncodeToString(registerSignature)
    };

    OneOf<CompleteAgentKeyRegistration.Response, FileResponse, SharedProblemDetails> registerResult =
      await WebTestServerApplication.GetResponse<CompleteAgentKeyRegistration.Response>(registerCommand, CancellationToken.None);
    registerResult.IsT0.ShouldBeTrue("Registration setup should succeed.");

    OneOf<StartAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenStart =
      await WebTestServerApplication.GetResponse<StartAgentTokenIssuance.Response>(new StartAgentTokenIssuance.Command(), CancellationToken.None);
    byte[] tokenChallenge = Base64Url.DecodeFromChars(tokenStart.AsT0.Challenge);
    byte[] tokenSignature = integrationSoftwareAgentKey.Sign(AgentKeyCeremonyType.TokenIssuance, tokenChallenge);

    var tokenCommand = new CompleteAgentTokenIssuance.Command
    {
      KeyId = registerResult.AsT0.KeyId,
      Challenge = Base64Url.EncodeToString(tokenChallenge),
      Signature = Base64Url.EncodeToString(tokenSignature),
      Scopes = [AgentScopes.IdentityRead]
    };

    OneOf<CompleteAgentTokenIssuance.Response, FileResponse, SharedProblemDetails> tokenResult =
      await WebTestServerApplication.GetResponse<CompleteAgentTokenIssuance.Response>(tokenCommand, CancellationToken.None);
    tokenResult.IsT0.ShouldBeTrue("Token issuance setup should succeed.");

    return (tokenResult.AsT0.AccessToken, integrationSoftwareAgentKey);
  }

  private static async Task ForceMemberOnlyAsync(PrincipalId principalId)
  {
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId]);
  }

  private static async Task<(string Cookie, PrincipalId PrincipalId)> MintIdentitySessionCookie()
  {
    var integrationSoftwareAuthenticator = new IntegrationSoftwareAuthenticator();
    var testApiService = new TestApiService(WebTestServerApplication.HttpClient, ContractSerializationDefaults.JsonSerializerOptions);

    OneOf<StartPasskeyRegistration.Response, FileResponse, SharedProblemDetails> start =
      await WebTestServerApplication.GetResponse<StartPasskeyRegistration.Response>(new StartPasskeyRegistration.Command(), CancellationToken.None);
    byte[] challenge = ReadChallenge(start.AsT0.OptionsJson);
    string origin = WebTestServerApplication.HttpClient.BaseAddress!.GetLeftPart(UriPartial.Authority);

    byte[] authenticatorData = integrationSoftwareAuthenticator.BuildAuthenticatorData("localhost", includeAttestedCredentialData: true);
    byte[] attestationObject = IntegrationSoftwareAuthenticator.BuildAttestationObject(authenticatorData);
    byte[] clientDataJson = IntegrationSoftwareAuthenticator.BuildClientDataJson("webauthn.create", challenge, origin);

    var registerCommand = new CompletePasskeyRegistration.Command
    {
      CredentialId = Base64Url.EncodeToString(integrationSoftwareAuthenticator.CredentialId),
      ClientDataJson = Base64Url.EncodeToString(clientDataJson),
      AttestationObject = Base64Url.EncodeToString(attestationObject)
    };

    HttpResponseMessage registerHttpResponseMessage = await testApiService.GetHttpResponseMessage(registerCommand, CancellationToken.None);
    registerHttpResponseMessage.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? setCookieValues).ShouldBeTrue();
    string? sessionCookie = setCookieValues!.FirstOrDefault
      (value => value.Contains(IdentitySessionDefaults.CookieName, StringComparison.Ordinal));
    sessionCookie.ShouldNotBeNull("Expected the passkey registration to issue an identity-session cookie.");

    string cookieHeader = sessionCookie.Split(';')[0];

    using HttpClient sessionHttpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    sessionHttpClient.DefaultRequestHeaders.Add("Cookie", cookieHeader);
    HttpResponseMessage sessionHttpResponseMessage = await sessionHttpClient.GetAsync(GetCurrentSession.Query.RouteTemplate);
    sessionHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string sessionJson = await sessionHttpResponseMessage.Content.ReadAsStringAsync();
    GetCurrentSession.Response response =
      JsonSerializer.Deserialize<GetCurrentSession.Response>(sessionJson, ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException("GetCurrentSession deserialized to null.");
    response.IsAuthenticated.ShouldBeTrue();
    response.PrincipalId.ShouldNotBeNull();
    response.RoleIds.ShouldContain(RoleIds.MemberRoleId);

    return (cookieHeader, response.PrincipalId.Value);
  }

  private static byte[] ReadChallenge(string optionsJson)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(optionsJson);
    string challengeBase64Url = jsonDocument.RootElement.GetProperty("challenge").GetString()!;
    return Base64Url.DecodeFromChars(challengeBase64Url);
  }

}
