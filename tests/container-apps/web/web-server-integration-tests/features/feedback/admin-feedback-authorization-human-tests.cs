#region Purpose
// End-to-end proof that the admin feedback endpoints require admin.feedback.read / .manage for human
// sessions: anonymous, member, administrator, read-only, attachment download and owner display name.
#endregion

#region Design
// Mirrors the principals-authorization-*-tests files: real HTTP, isolated clients, passkey cookie
// mint, roles via IPrincipalRoleStore. Anonymous is 401. A Member-only session is 403 on the admin
// list and on a status change. An Administrator lists, changes status, and the filer then sees
// the new status and the reply on their own item (the filer view never shows an internal
// note). Read-without-manage shrinks the Administrator bundle to admin.feedback.read: list 200,
// status change 403. Attachment download shrinks the
// bundle to admin.access + admin.feedback.read with no feedback.file.self: the admin reads the
// filer's attachment 200 while another Member gets 404, so the route never gates on the filer
// permission. The original bundle is restored in finally.
// An Administrator sees the filer's display name on the list row and the detail; an
// Operator granted admin.access + admin.feedback.read without admin.profiles.read (the
// reachable no-PII shape, as in principals-authorization-get-principal-tests) sees ids only.
// Agent bearer tokens are in admin-feedback-authorization-agent-tests.
#endregion

namespace AdminFeedbackAuthorization_;

using DownloadFeedbackAttachment = TimeWarp.Architecture.Features.Feedback.DownloadFeedbackAttachment;
using GetFeedbackForAdmin = TimeWarp.Architecture.Features.Feedback.GetFeedbackForAdmin;
using ListFeedback = TimeWarp.Architecture.Features.Feedback.ListFeedback;
using static AdminFeedbackAuthorization_.AdminFeedbackAuthorizationFixture;
using IRoleStore = TimeWarp.Architecture.Features.Admin.Roles.Application.IRoleStore;

internal class Human_Returns_
{
  private static HostGraph? Graph;
  private static WebTestServerApplication Web => Graph!.Web!;

  public static async Task SetupOnce() => Graph = await AdminFeedbackAuthorizationFixture.CreateHostAsync();

  public static async Task CleanUpOnce()
  {
    if (Graph is not null)
    {
      await Graph.DisposeAsync();
      Graph = null;
    }
  }

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Human_Returns_>();

  public static async Task Unauthorized_Given_Anonymous_List()
  {
    using HttpClient client = new() { BaseAddress = Web.HttpClient.BaseAddress };
    HttpResponseMessage response = await client.GetAsync("api/admin/feedback");
    response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Forbidden_Given_Member_Only_Session()
  {
    (string cookie, PrincipalId principalId) = await MintIdentitySessionCookie(Web);
    await SetRolesAsync(Web, principalId, RoleIds.Member);
    using HttpClient client = Client(Web, cookie);

    Guid itemId = await FileFeedbackAsync(client, "Member filing");

    HttpResponseMessage list = await client.GetAsync(new ListFeedback.Query().GetRouteWithQueryString());
    list.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

    HttpResponseMessage change = await PutStatusAsync(client, itemId, FeedbackStatus.Planned);
    change.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Ok_Given_Administrator_And_Filer_Sees_The_Outcome()
  {
    (string filerCookie, PrincipalId filerId) = await MintIdentitySessionCookie(Web);
    await SetRolesAsync(Web, filerId, RoleIds.Member);
    using HttpClient filer = Client(Web, filerCookie);
    Guid itemId = await FileFeedbackAsync(filer, "Please triage me");

    (string adminCookie, PrincipalId adminId) = await MintIdentitySessionCookie(Web);
    await SetRolesAsync(Web, adminId, RoleIds.Member, RoleIds.Administrator);
    using HttpClient admin = Client(Web, adminCookie);

    HttpResponseMessage list = await admin.GetAsync(new ListFeedback.Query().GetRouteWithQueryString());
    list.StatusCode.ShouldBe(HttpStatusCode.OK);
    (await list.Content.ReadAsStringAsync()).ShouldContain(itemId.ToString());

    (await PutStatusAsync(admin, itemId, FeedbackStatus.Planned)).StatusCode.ShouldBe(HttpStatusCode.OK);
    (await PostAsync(admin, $"api/admin/feedback/{itemId}/replies", new { body = "On the roadmap." }))
      .StatusCode.ShouldBe(HttpStatusCode.OK);
    (await PostAsync(admin, $"api/admin/feedback/{itemId}/notes", new { body = "Secret triage note" }))
      .StatusCode.ShouldBe(HttpStatusCode.OK);

    HttpResponseMessage own = await filer.GetAsync($"api/feedback/{itemId}");
    own.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await own.Content.ReadAsStringAsync();
    json.ShouldContain("\"status\":\"Planned\"");
    json.ShouldContain("On the roadmap.");
    json.ShouldNotContain("Secret triage note");
    json.Contains("severity", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();

    (await PutSeverityAsync(admin, itemId, FeedbackSeverity.High)).StatusCode.ShouldBe(HttpStatusCode.OK);
    HttpResponseMessage afterReview = await filer.GetAsync($"api/feedback/{itemId}");
    (await afterReview.Content.ReadAsStringAsync()).Contains("severity", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();

    (await PostAsync(filer, $"api/feedback/{itemId}/replies", new { body = "Thank you!" }))
      .StatusCode.ShouldBe(HttpStatusCode.OK);
    (await PostAsync(filer, $"api/admin/feedback/{itemId}/replies", new { body = "Pretending to be admin" }))
      .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Forbidden_Manage_Given_Administrator_With_Feedback_Read_Only()
  {
    (string filerCookie, PrincipalId filerId) = await MintIdentitySessionCookie(Web);
    await SetRolesAsync(Web, filerId, RoleIds.Member);
    Guid itemId;
    using (HttpClient filer = Client(Web, filerCookie))
    {
      itemId = await FileFeedbackAsync(filer, "Read-only admin");
    }

    (string cookie, PrincipalId principalId) = await MintIdentitySessionCookie(Web);
    await SetRolesAsync(Web, principalId, RoleIds.Member, RoleIds.Administrator);

    await using AsyncServiceScope scope = Web.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IRolePermissionStore permissionStore = scope.ServiceProvider.GetRequiredService<IRolePermissionStore>();
    IRoleStore roleAggregates = scope.ServiceProvider.GetRequiredService<IRoleStore>();
    IReadOnlyList<string> original = await permissionStore.GetPermissionIdsForRoleAsync(RoleIds.Administrator);
    try
    {
      await roleAggregates.SetPermissionIdsForRoleAsync(
        RoleIds.Administrator,
        [PermissionIds.AdminAccess, PermissionIds.AdminFeedbackRead, PermissionIds.FeedbackRead, PermissionIds.FeedbackFileSelf]);

      using HttpClient client = Client(Web, cookie);
      (await client.GetAsync(new ListFeedback.Query().GetRouteWithQueryString())).StatusCode.ShouldBe(HttpStatusCode.OK);
      (await client.GetAsync($"api/admin/feedback/{itemId}")).StatusCode.ShouldBe(HttpStatusCode.OK);
      (await PutStatusAsync(client, itemId, FeedbackStatus.Declined)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PutSeverityAsync(client, itemId, FeedbackSeverity.Low)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PostAsync(client, $"api/admin/feedback/{itemId}/notes", new { body = "nope" }))
        .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
    finally
    {
      await roleAggregates.SetPermissionIdsForRoleAsync(RoleIds.Administrator, original);
    }
  }

  public static async Task Ok_Download_Given_Administrator_With_Feedback_Read_And_No_File_Self()
  {
    (string filerCookie, PrincipalId filerId) = await MintIdentitySessionCookie(Web);
    await SetRolesAsync(Web, filerId, RoleIds.Member);
    Guid attachmentId;
    using (HttpClient filer = Client(Web, filerCookie))
    {
      attachmentId = await UploadAttachmentAsync(filer, "notes.txt", "attached by the filer"u8.ToArray());
      await FileFeedbackAsync(filer, "With an attachment", attachmentId);
      (await filer.GetAsync(DownloadFeedbackAttachment.DownloadPath(attachmentId))).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    (string strangerCookie, PrincipalId strangerId) = await MintIdentitySessionCookie(Web);
    await SetRolesAsync(Web, strangerId, RoleIds.Member);
    using (HttpClient stranger = Client(Web, strangerCookie))
    {
      (await stranger.GetAsync(DownloadFeedbackAttachment.DownloadPath(attachmentId))).StatusCode
        .ShouldBe(HttpStatusCode.NotFound);
    }

    (string cookie, PrincipalId principalId) = await MintIdentitySessionCookie(Web);
    await SetRolesAsync(Web, principalId, RoleIds.Administrator);

    await using AsyncServiceScope scope = Web.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IRolePermissionStore permissionStore = scope.ServiceProvider.GetRequiredService<IRolePermissionStore>();
    IRoleStore roleAggregates = scope.ServiceProvider.GetRequiredService<IRoleStore>();
    IReadOnlyList<string> original = await permissionStore.GetPermissionIdsForRoleAsync(RoleIds.Administrator);
    try
    {
      await roleAggregates.SetPermissionIdsForRoleAsync(
        RoleIds.Administrator,
        [PermissionIds.AdminAccess, PermissionIds.AdminFeedbackRead]);

      using HttpClient client = Client(Web, cookie);
      HttpResponseMessage download = await client.GetAsync(DownloadFeedbackAttachment.DownloadPath(attachmentId));
      download.StatusCode.ShouldBe(HttpStatusCode.OK);
      (await download.Content.ReadAsStringAsync()).ShouldBe("attached by the filer");
    }
    finally
    {
      await roleAggregates.SetPermissionIdsForRoleAsync(RoleIds.Administrator, original);
    }
  }

  public static async Task Ok_Owner_Display_Name_Given_Administrator()
  {
    (string filerCookie, PrincipalId filerId) = await MintIdentitySessionCookie(Web);
    await SetRolesAsync(Web, filerId, RoleIds.Member);
    string displayName = await EnsureProfileAsync(Web, filerId);
    Guid itemId;
    using (HttpClient filer = Client(Web, filerCookie))
    {
      itemId = await FileFeedbackAsync(filer, "Named owner");
    }

    (string adminCookie, PrincipalId adminId) = await MintIdentitySessionCookie(Web);
    await SetRolesAsync(Web, adminId, RoleIds.Member, RoleIds.Administrator);
    using HttpClient admin = Client(Web, adminCookie);

    ListFeedback.Response list = await ReadAsync<ListFeedback.Response>(
      await admin.GetAsync(new ListFeedback.Query { PageSize = ListFeedback.MaxPageSize }.GetRouteWithQueryString()));
    list.Items.Single(item => item.FeedbackItemId == itemId).OwnerDisplayName.ShouldBe(displayName);

    GetFeedbackForAdmin.Response detail = await ReadAsync<GetFeedbackForAdmin.Response>(
      await admin.GetAsync($"api/admin/feedback/{itemId}"));
    detail.Item.OwnerDisplayName.ShouldBe(displayName);
  }

  public static async Task Ok_Feedback_Reader_Without_Profiles_Read_Sees_No_Owner_Name()
  {
    (string filerCookie, PrincipalId filerId) = await MintIdentitySessionCookie(Web);
    await SetRolesAsync(Web, filerId, RoleIds.Member);
    string displayName = await EnsureProfileAsync(Web, filerId);
    Guid itemId;
    using (HttpClient filer = Client(Web, filerCookie))
    {
      itemId = await FileFeedbackAsync(filer, "Unnamed owner");
    }

    (string cookie, PrincipalId principalId) = await MintIdentitySessionCookie(Web);
    await SetRolesAsync(Web, principalId, RoleIds.Member, RoleIds.Operator);

    await using AsyncServiceScope scope = Web.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IRolePermissionStore permissionStore = scope.ServiceProvider.GetRequiredService<IRolePermissionStore>();
    IRoleStore roleAggregates = scope.ServiceProvider.GetRequiredService<IRoleStore>();
    IReadOnlyList<string> original = await permissionStore.GetPermissionIdsForRoleAsync(RoleIds.Operator);
    try
    {
      await roleAggregates.SetPermissionIdsForRoleAsync(
        RoleIds.Operator,
        [.. original, PermissionIds.AdminAccess, PermissionIds.AdminFeedbackRead, PermissionIds.FeedbackRead]);

      using HttpClient client = Client(Web, cookie);
      HttpResponseMessage listResponse = await client.GetAsync(
        new ListFeedback.Query { PageSize = ListFeedback.MaxPageSize }.GetRouteWithQueryString());
      listResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
      string listJson = await listResponse.Content.ReadAsStringAsync();
      listJson.ShouldContain(itemId.ToString());
      listJson.ShouldNotContain(displayName);
      ListFeedback.Response list = JsonSerializer
        .Deserialize<ListFeedback.Response>(listJson, ContractSerializationDefaults.Options)
        .ShouldNotBeNull();
      list.Items.ShouldAllBe(item => item.OwnerDisplayName == null);
      list.Items.Single(item => item.FeedbackItemId == itemId).OwnerPrincipalId.ShouldBe(filerId.Value);

      HttpResponseMessage getResponse = await client.GetAsync($"api/admin/feedback/{itemId}");
      getResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
      string getJson = await getResponse.Content.ReadAsStringAsync();
      getJson.ShouldNotContain(displayName);
      JsonSerializer.Deserialize<GetFeedbackForAdmin.Response>(getJson, ContractSerializationDefaults.Options)
        .ShouldNotBeNull().Item.OwnerDisplayName.ShouldBeNull();
    }
    finally
    {
      await roleAggregates.SetPermissionIdsForRoleAsync(RoleIds.Operator, original);
    }
  }
}
