#region Purpose
// End-to-end proof that GetPrincipal requires admin.principals.read and gates profile PII on
// admin.profiles.read.
#endregion

#region Design
// Mirrors roles-authorization-tests: real HTTP, isolated clients, passkey cookie mint, grant via
// IPrincipalRoleStore. GetPrincipal shares admin.principals.read (401 anonymous, 403
// Member, 200 Administrator with the profile). PII gating uses the reachable shape: a
// non-Administrator role (Operator) granted admin.access + admin.principals.read without
// admin.profiles.read gets 200 from List and Get, but no display name or email. Administrator
// cannot drop admin.profiles.read (protected core). List and SetRoles are in
// principals-authorization-list-set-roles-tests.
#endregion

namespace PrincipalsAuthorization_;

using static PrincipalsAuthorization_.PrincipalsAuthorizationFixture;
using IRoleStore = TimeWarp.Architecture.Features.Admin.Roles.Application.IRoleStore;

internal class Get_Principal_Returns_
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
  internal static void Register() => RegisterTests<Get_Principal_Returns_>();

  public static async Task Unauthorized_Given_Anonymous_GetPrincipal()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync($"api/admin/principals/{Guid.NewGuid()}");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Forbidden_GetPrincipal_Given_Passkey_Member_Only_Session()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await ForceMemberOnlyAsync(WebTestServerApplication, principalId);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync($"api/admin/principals/{principalId}");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Ok_GetPrincipal_Given_Administrator_Includes_Profile()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);
    string email = await EnsureProfileAsync(asyncServiceScope, principalId);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync($"api/admin/principals/{principalId}");

    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    GetPrincipal.Response detailResponse = await ReadAsync<GetPrincipal.Response>(httpResponseMessage);
    detailResponse.PrincipalDetailDto.PrincipalId.Value.ShouldBe(principalId.Value);
    detailResponse.PrincipalDetailDto.RoleIds.ShouldContain(RoleIds.AdministratorRoleId);
    detailResponse.PrincipalDetailDto.PrincipalProfileDto.ShouldNotBeNull();
    detailResponse.PrincipalDetailDto.PrincipalProfileDto.DisplayName.ShouldBe("Integration Admin");
    detailResponse.PrincipalDetailDto.PrincipalProfileDto.Email.ShouldBe(email);

    ListPrincipals.Response listResponse = await ReadAsync<ListPrincipals.Response>(
      await httpClient.GetAsync(new ListPrincipals.Query { Search = "integration admin" }.GetRouteWithQueryString()));
    listResponse.Items.Select(principalSummaryDto => principalSummaryDto.PrincipalId.Value).ShouldContain(principalId.Value);
    listResponse.Items.Single(principalSummaryDto => principalSummaryDto.PrincipalId.Value == principalId.Value).Email.ShouldBe(email);
  }

  public static async Task Ok_Principals_Reader_Without_Profiles_Read_Sees_No_Profile_Fields()
  {
    (string sessionCookie, PrincipalId principalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    IRolePermissionStore rolePermissionStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRolePermissionStore>();
    IRoleStore roleAggregatesRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRoleStore>();
    IReadOnlyList<RoleId> originalRoleIds = await principalRoleStore.GetRoleIdsAsync(principalId);
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId, RoleIds.OperatorRoleId]);
    string email = await EnsureProfileAsync(asyncServiceScope, principalId);

    IReadOnlyList<string> originalOperatorPermissions =
      await rolePermissionStore.GetPermissionIdsForRoleAsync(RoleIds.OperatorRoleId);
    try
    {
      await roleAggregatesRoleStore.SetPermissionIdsForRoleAsync(
        RoleIds.OperatorRoleId,
        [.. originalOperatorPermissions, PermissionIds.AdminAccess, PermissionIds.AdminPrincipalsRead]);

      using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
      httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);

      HttpResponseMessage listHttpResponseMessage = await httpClient.GetAsync(
        new ListPrincipals.Query().GetRouteWithQueryString());
      listHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string listJson = await listHttpResponseMessage.Content.ReadAsStringAsync();
      listJson.ShouldNotContain(email);
      listJson.ShouldNotContain("Integration Admin");
      ListPrincipals.Response response = JsonSerializer
        .Deserialize<ListPrincipals.Response>(listJson, ContractSerializationDefaults.JsonSerializerOptions)
        .ShouldNotBeNull();
      response.Items.ShouldAllBe(principalSummaryDto => principalSummaryDto.DisplayName == null && principalSummaryDto.Email == null);

      HttpResponseMessage searchHttpResponseMessage = await httpClient.GetAsync(
        new ListPrincipals.Query { Search = "integration" }.GetRouteWithQueryString());
      searchHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

      HttpResponseMessage getHttpResponseMessage = await httpClient.GetAsync($"api/admin/principals/{principalId}");
      getHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string getJson = await getHttpResponseMessage.Content.ReadAsStringAsync();
      getJson.ShouldNotContain(email);
      JsonSerializer.Deserialize<GetPrincipal.Response>(getJson, ContractSerializationDefaults.JsonSerializerOptions)
        .ShouldNotBeNull().PrincipalDetailDto.PrincipalProfileDto.ShouldBeNull();
    }
    finally
    {
      await roleAggregatesRoleStore.SetPermissionIdsForRoleAsync(RoleIds.OperatorRoleId, originalOperatorPermissions);
      await principalRoleStore.SetRoleIdsAsync(principalId, [.. originalRoleIds]);
    }
  }
}
