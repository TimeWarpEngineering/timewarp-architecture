#region Purpose
// End-to-end proof that ListPrincipals, SetAccountLock and SetPrincipalRoles require permissions, last-administrator
// protection, and the agent bearer refusal.
#endregion

#region Design
// Mirrors roles-authorization-tests: real HTTP, isolated clients, passkey cookie mint, grant via
// IPrincipalRoleStore, then assert 403 → 200. Read-without-manage: shrink Administrator permission
// set to principals.read only → List 200, Set 403. An ordinary agent bearer is 403 (task 409: the
// route accepts the agent scheme for a linked agent, and agent scopes never expand to admin.*).
// GetPrincipal and profile PII gating are in principals-authorization-get-principal-tests.
// Forbidden_Given_Passkey_Member_Only_Session: First human passkey claims Administrator — force Member-only for this case.
// Ok_SetRoles_Given_Administrator_Via_Role_Store: a second administrator is present so demoting the caller is allowed.
// Conflict_SetRoles_When_Demoting_Last_Administrator: no second administrator, so stripping Administrator conflicts.
#endregion

namespace PrincipalsAuthorization_;

using static PrincipalsAuthorization_.PrincipalsAuthorizationFixture;
using IRoleStore = TimeWarp.Architecture.Features.Admin.Roles.Application.IRoleStore;

internal class List_And_Set_Roles_Returns_
{
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  public static async Task SetupOnce() => HostGraph = await PrincipalsAuthorizationFixture.CreateHostAsync();

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<List_And_Set_Roles_Returns_>();

  private static Task<HttpResponseMessage> LockAsync(HttpClient httpClient, PrincipalId principalId) =>
    httpClient.PutAsync($"api/admin/principals/{principalId}/lock",
      new StringContent("""{"isLocked":true}""", Encoding.UTF8, "application/json"));

  public static async Task AccountLock_Validates_State_And_Records_Administrator()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    IPrincipalStore principalStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>();
    Principal targetPrincipal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(targetPrincipal);
    await EnsureOnlyAdminsAsync(principalRoleStore, principalStore, principalId);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    (await LockAsync(httpClient, targetPrincipal.Id)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    (await LockAsync(httpClient, principalId)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
    string route = $"api/admin/principals/{targetPrincipal.Id}";
    HttpResponseMessage missingHttpResponseMessage = await httpClient.PutAsync($"{route}/lock", new StringContent("{}", Encoding.UTF8, "application/json"));
    missingHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    (await LockAsync(httpClient, targetPrincipal.Id)).StatusCode.ShouldBe(HttpStatusCode.OK);
    GetPrincipal.Response response = await ReadAsync<GetPrincipal.Response>(await httpClient.GetAsync(route));
    response.PrincipalDetailDto.IsLocked.ShouldBeTrue();
    GetPrincipal.LockChangeDto lockChangeDto = response.PrincipalDetailDto.LockHistory.Single();
    lockChangeDto.ActorPrincipalId.ShouldBe(principalId);
    lockChangeDto.SubjectPrincipalId.ShouldBeNull();
    lockChangeDto.SyncName.ShouldBeNull();
  }

  public static async Task Unauthorized_Given_Anonymous_List()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/admin/principals");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Forbidden_Given_Passkey_Member_Only_Session()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await ForceMemberOnlyAsync(WebTestServerApplication, principalId);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

    var query = new ListPrincipals.Query();
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(query.GetRouteWithQueryString());

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    (await LockAsync(httpClient, principalId)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Ok_List_Given_Administrator_Via_Role_Store()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie(WebTestServerApplication);

    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

    var query = new ListPrincipals.Query();
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync(query.GetRouteWithQueryString());

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldContain(principalId.ToString());
  }

  public static async Task Conflict_When_Saving_Roles_On_A_Merged_Account()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie(WebTestServerApplication);

    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    IPrincipalStore principalStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>();

    Principal sourcePrincipal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(sourcePrincipal);
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.AdministratorRoleId]);
    Credential credential = Credential.Create(sourcePrincipal.Id, CredentialType.Passkey, Guid.NewGuid().ToByteArray(), [2]);
    await principalStore.AddCredentialAsync(credential);
    await asyncServiceScope.ServiceProvider.GetRequiredService<AccountMerger>().MergeAsync(credential, principalId, default);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

    string body = JsonSerializer.Serialize(
      new
      {
        userId = Guid.NewGuid(),
        roleIds = new[] { RoleIds.MemberRoleId, RoleIds.DeveloperRoleId }
      },
      ContractSerializationDefaults.JsonSerializerOptions);

    HttpResponseMessage httpResponseMessage = await httpClient.PutAsync(
      $"api/admin/principals/{sourcePrincipal.Id}/roles",
      new StringContent(body, Encoding.UTF8, "application/json"));

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    (await httpResponseMessage.Content.ReadAsStringAsync()).ShouldContain("This account was merged into another account. Use the surviving account.");
  }

  public static async Task Ok_SetRoles_Given_Administrator_Via_Role_Store()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie(WebTestServerApplication);

    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    IPrincipalStore principalStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>();

    Principal secondAdminPrincipal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(secondAdminPrincipal);
    await EnsureOnlyAdminsAsync(principalRoleStore, principalStore, principalId, secondAdminPrincipal.Id);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

    string body = JsonSerializer.Serialize(
      new
      {
        userId = Guid.NewGuid(),
        roleIds = new[] { RoleIds.MemberRoleId, RoleIds.DeveloperRoleId }
      },
      ContractSerializationDefaults.JsonSerializerOptions);

    HttpResponseMessage httpResponseMessage = await httpClient.PutAsync(
      $"api/admin/principals/{principalId}/roles",
      new StringContent(body, Encoding.UTF8, "application/json"));

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

    IReadOnlyList<RoleId> stored = await principalRoleStore.GetRoleIdsAsync(principalId);
    stored.ShouldContain(RoleIds.DeveloperRoleId);
    stored.ShouldContain(RoleIds.MemberRoleId);
  }

  public static async Task Conflict_SetRoles_When_Demoting_Last_Administrator()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie(WebTestServerApplication);

    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    IPrincipalStore principalStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>();
    await EnsureOnlyAdminsAsync(principalRoleStore, principalStore, principalId);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

    string body = JsonSerializer.Serialize(
      new
      {
        userId = Guid.NewGuid(),
        roleIds = new[] { RoleIds.MemberRoleId, RoleIds.DeveloperRoleId }
      },
      ContractSerializationDefaults.JsonSerializerOptions);

    HttpResponseMessage httpResponseMessage = await httpClient.PutAsync(
      $"api/admin/principals/{principalId}/roles",
      new StringContent(body, Encoding.UTF8, "application/json"));

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldContain("Last administrator");

    IReadOnlyList<RoleId> stored = await principalRoleStore.GetRoleIdsAsync(principalId);
    stored.ShouldContain(RoleIds.AdministratorRoleId);
  }

  public static async Task Ok_SetRoles_Demote_One_Admin_When_Two_Exist()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie(WebTestServerApplication);

    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    IPrincipalStore principalStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalStore>();

    Principal peerAdminPrincipal = Principal.Create(PrincipalKind.Human);
    await principalStore.AddPrincipalAsync(peerAdminPrincipal);
    await EnsureOnlyAdminsAsync(principalRoleStore, principalStore, principalId, peerAdminPrincipal.Id);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

    string body = JsonSerializer.Serialize(
      new
      {
        userId = Guid.NewGuid(),
        roleIds = new[] { RoleIds.MemberRoleId }
      },
      ContractSerializationDefaults.JsonSerializerOptions);

    HttpResponseMessage httpResponseMessage = await httpClient.PutAsync(
      $"api/admin/principals/{principalId}/roles",
      new StringContent(body, Encoding.UTF8, "application/json"));

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    IReadOnlyList<RoleId> stored = await principalRoleStore.GetRoleIdsAsync(principalId);
    stored.ShouldBe([RoleIds.MemberRoleId]);
  }

  public static async Task Forbidden_SetRoles_Given_Administrator_With_Principals_Read_Only()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie(WebTestServerApplication);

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

      var query = new ListPrincipals.Query();
      HttpResponseMessage listHttpResponseMessage = await httpClient.GetAsync(query.GetRouteWithQueryString());
      listHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);

      string body = JsonSerializer.Serialize(
        new
        {
          userId = Guid.NewGuid(),
          roleIds = new[] { RoleIds.MemberRoleId, RoleIds.DeveloperRoleId }
        },
        ContractSerializationDefaults.JsonSerializerOptions);

      HttpResponseMessage setHttpResponseMessage = await httpClient.PutAsync(
        $"api/admin/principals/{principalId}/roles",
        new StringContent(body, Encoding.UTF8, "application/json"));
      setHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await LockAsync(httpClient, principalId)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
    finally
    {
      await roleAggregatesRoleStore.SetPermissionIdsForRoleAsync(RoleIds.AdministratorRoleId, originalAdminPermissions);
    }
  }

  public static async Task Forbidden_Given_Agent_Bearer_Token_No_Cookie()
  {
    (string accessToken, IntegrationSoftwareAgentKey integrationSoftwareAgentKey) =
      await RegisterAndIssueAgentBearerToken(WebTestServerApplication);

    using HttpClient httpClient = BoundAgentHttp.Create(
      WebTestServerApplication.HttpClient.BaseAddress,
      accessToken,
      integrationSoftwareAgentKey);

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/admin/principals");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }
}
