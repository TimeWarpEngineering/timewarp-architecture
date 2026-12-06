#region Purpose
// HTTP proof that the authentication setup checklist follows settings.read and settings.write.
#endregion

#region Design
// Real HTTP through the ASP.NET pipeline. A roleless human is still Member, and Member has
// settings.read, so the denied caller holds a role whose grants omit settings.read. That
// caller is never the first account: the first registration is the bootstrap administrator
// even after its stored roles change. A member has settings.read and not settings.write,
// so the checklist is on the read and the mark is refused. The item conditions themselves
// are covered by the handler runfile.
#endregion

namespace AuthenticationSetupChecklistEndpoints_;

using static TimeWarp.Architecture.Web.Server.Integration.Tests.Features.Identity.Infrastructure.CredentialCeremonyHelpers;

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

  public static async Task Caller_Without_SettingsRead_Should_Not_Get_The_Checklist()
  {
    await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    IRoleStore rolesRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRoleStore>();
    Role role = Role.Create("No settings read", "Holds profile.read and not settings.read.");
    role.SetPermissions([PermissionIds.ProfileRead]);
    await rolesRoleStore.AddAsync(role);
    await principalRoleStore.SetRoleIdsAsync(principalId, [role.Id]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/settings");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    string body = await httpResponseMessage.Content.ReadAsStringAsync();
    body.ShouldNotContain("setupChecklist");
    body.ShouldNotContain("Anyone can create an account with a passkey.");
  }

  public static async Task Member_Get_Should_Include_The_Checklist()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/settings");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldContain("setupChecklist");
    GetSiteSettings.Response? parsedResponse =
      JsonSerializer.Deserialize<GetSiteSettings.Response>(json, ContractSerializationDefaults.JsonSerializerOptions);
    parsedResponse.ShouldNotBeNull();
    parsedResponse.SetupChecklist.ShouldNotBeNull();
  }

  public static async Task Member_Mark_Intended_Should_403()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(WebTestServerApplication);
    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, [RoleIds.MemberRoleId]);

    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    HttpResponseMessage httpResponseMessage = await httpClient.PutAsync(
      "api/settings/authentication-setup/new-passkey-accounts-open/intended",
      new StringContent("{}", Encoding.UTF8, "application/json"));
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }
}
