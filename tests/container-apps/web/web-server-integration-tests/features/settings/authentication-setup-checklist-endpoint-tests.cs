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

using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text;
using System.Text.Json;
using TimeWarp.Architecture.Features;
using TimeWarp.Architecture.Features.Admin.Roles.Application;
using TimeWarp.Architecture.Features.Admin.Roles.Domain;
using TimeWarp.Architecture.Features.Settings;
using TimeWarp.Identity;
using static TimeWarp.Architecture.Web.Server.Integration.Tests.Features.Identity.Infrastructure.CredentialCeremonyHelpers;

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

  public static async Task Caller_Without_SettingsRead_Should_Not_Get_The_Checklist()
  {
    await RegisterPasskeyAndMintSessionAsync(Web);
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(Web);
    await using AsyncServiceScope scope = Web.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore roleStore = scope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    IRoleStore roles = scope.ServiceProvider.GetRequiredService<IRoleStore>();
    Role role = Role.Create("No settings read", "Holds profile.read and not settings.read.");
    role.SetPermissions([PermissionIds.ProfileRead]);
    await roles.AddAsync(role);
    await roleStore.SetRoleIdsAsync(principalId, [role.Id.Value]);

    using HttpClient client = new() { BaseAddress = Web.HttpClient.BaseAddress };
    client.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    HttpResponseMessage response = await client.GetAsync("api/settings");
    response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    string body = await response.Content.ReadAsStringAsync();
    body.ShouldNotContain("setupChecklist");
    body.ShouldNotContain("Anyone can create an account with a passkey.");
  }

  public static async Task Member_Get_Should_Include_The_Checklist()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(Web);
    await using AsyncServiceScope scope = Web.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore roleStore = scope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await roleStore.SetRoleIdsAsync(principalId, [RoleIds.Member]);

    using HttpClient client = new() { BaseAddress = Web.HttpClient.BaseAddress };
    client.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    HttpResponseMessage response = await client.GetAsync("api/settings");
    response.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await response.Content.ReadAsStringAsync();
    json.ShouldContain("setupChecklist");
    GetSiteSettings.Response? parsed =
      JsonSerializer.Deserialize<GetSiteSettings.Response>(json, ContractSerializationDefaults.Options);
    parsed.ShouldNotBeNull();
    parsed.SetupChecklist.ShouldNotBeNull();
  }

  public static async Task Member_Mark_Intended_Should_403()
  {
    (PrincipalId principalId, string sessionCookie) = await RegisterPasskeyAndMintSessionAsync(Web);
    await using AsyncServiceScope scope = Web.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore roleStore = scope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await roleStore.SetRoleIdsAsync(principalId, [RoleIds.Member]);

    using HttpClient client = new() { BaseAddress = Web.HttpClient.BaseAddress };
    client.DefaultRequestHeaders.Add("Cookie", sessionCookie);
    HttpResponseMessage response = await client.PutAsync(
      "api/settings/authentication-setup/new-passkey-accounts-open/intended",
      new StringContent("{}", Encoding.UTF8, "application/json"));
    response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }
}
