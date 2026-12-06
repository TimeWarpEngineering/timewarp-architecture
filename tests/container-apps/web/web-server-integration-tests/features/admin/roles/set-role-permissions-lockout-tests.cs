#region Purpose
// End-to-end proof of SetRolePermissions protected-core (Administrator) and happy path.
#endregion

#region Design
// Real HTTP + passkey cookie, same isolation posture as roles-authorization-tests. Protected-core
// is a handler 409 (not store): stripping admin.roles.manage from Administrator must fail and
// leave the store unchanged. Non-Administrator roles (Member) may clear permissions 200.
#endregion

namespace SetRolePermissionsLockout_;

using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using GetCurrentSession = TimeWarp.Architecture.Features.Identity.GetCurrentSession;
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

  public static async Task Conflict_When_Stripping_Core_Admin_Permission_From_Administrator()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie();

    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    IRolePermissionStore rolePermissionStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRolePermissionStore>();
    IRoleStore roleAggregatesRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);

    IReadOnlyList<string> before =
      await rolePermissionStore.GetPermissionIdsForRoleAsync(RoleIds.AdministratorRoleId);

    List<string> withoutManage =
    [
      PermissionIds.AdminAccess,
      PermissionIds.AdminRolesRead,
      PermissionIds.AdminPrincipalsRead,
      PermissionIds.AdminPrincipalsManage,
      PermissionIds.AdminProfilesRead,
      PermissionIds.ProfileRead,
      PermissionIds.SettingsRead,
    ];

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

    string body = JsonSerializer.Serialize(
      new { userId = Guid.NewGuid(), permissionIds = withoutManage },
      ContractSerializationDefaults.JsonSerializerOptions);

    HttpResponseMessage httpResponseMessage = await httpClient.PutAsync(
      $"api/admin/roles/{RoleIds.AdministratorRoleId}/permissions",
      new StringContent(body, Encoding.UTF8, "application/json"));

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldContain("Protected core");
    json.ShouldContain(PermissionIds.AdminRolesManage);

    IReadOnlyList<string> after =
      await rolePermissionStore.GetPermissionIdsForRoleAsync(RoleIds.AdministratorRoleId);
    after.Order().ShouldBe(before.Order());
  }

  public static async Task Ok_When_Setting_Member_Permissions()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie();

    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    IRolePermissionStore rolePermissionStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRolePermissionStore>();
    IRoleStore roleAggregatesRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);

    IReadOnlyList<string> originalMember =
      await rolePermissionStore.GetPermissionIdsForRoleAsync(RoleIds.MemberRoleId);
    try
    {
      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

      string[] desired = [PermissionIds.ProfileRead, PermissionIds.SettingsRead, PermissionIds.DeveloperAccess];
      string body = JsonSerializer.Serialize(
        new { userId = Guid.NewGuid(), permissionIds = desired },
        ContractSerializationDefaults.JsonSerializerOptions);

      HttpResponseMessage httpResponseMessage = await httpClient.PutAsync(
        $"api/admin/roles/{RoleIds.MemberRoleId}/permissions",
        new StringContent(body, Encoding.UTF8, "application/json"));

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string json = await httpResponseMessage.Content.ReadAsStringAsync();
      json.ShouldContain(PermissionIds.DeveloperAccess);

      IReadOnlyList<string> stored =
        await rolePermissionStore.GetPermissionIdsForRoleAsync(RoleIds.MemberRoleId);
      stored.ShouldContain(PermissionIds.DeveloperAccess);
      stored.ShouldContain(PermissionIds.ProfileRead);
    }
    finally
    {
      await roleAggregatesRoleStore.SetPermissionIdsForRoleAsync(RoleIds.MemberRoleId, originalMember);
    }
  }

  public static async Task Ok_When_Administrator_Keeps_All_Core_Permissions()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie();

    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    IRolePermissionStore rolePermissionStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRolePermissionStore>();
    IRoleStore roleAggregatesRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);

    IReadOnlyList<string> original =
      await rolePermissionStore.GetPermissionIdsForRoleAsync(RoleIds.AdministratorRoleId);
    try
    {
      List<string> withExtra =
      [
        .. RolePermissionSeed.AdminPermissions,
        PermissionIds.ProfileRead,
        PermissionIds.SettingsRead,
        PermissionIds.DeveloperAccess,
      ];

      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

      string body = JsonSerializer.Serialize(
        new { userId = Guid.NewGuid(), permissionIds = withExtra },
        ContractSerializationDefaults.JsonSerializerOptions);

      HttpResponseMessage httpResponseMessage = await httpClient.PutAsync(
        $"api/admin/roles/{RoleIds.AdministratorRoleId}/permissions",
        new StringContent(body, Encoding.UTF8, "application/json"));

      httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      IReadOnlyList<string> stored =
        await rolePermissionStore.GetPermissionIdsForRoleAsync(RoleIds.AdministratorRoleId);
      stored.ShouldContain(PermissionIds.DeveloperAccess);
      foreach (string core in RolePermissionSeed.AdminPermissions)
      {
        stored.ShouldContain(core);
      }
    }
    finally
    {
      await roleAggregatesRoleStore.SetPermissionIdsForRoleAsync(RoleIds.AdministratorRoleId, original);
    }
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

    return (cookieHeader, response.PrincipalId.Value);
  }

  private static byte[] ReadChallenge(string optionsJson)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(optionsJson);
    string challengeBase64Url = jsonDocument.RootElement.GetProperty("challenge").GetString()!;
    return Base64Url.DecodeFromChars(challengeBase64Url);
  }
}
