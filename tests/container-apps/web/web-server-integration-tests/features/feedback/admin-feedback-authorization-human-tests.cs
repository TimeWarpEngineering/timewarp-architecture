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
  private static HostGraph? HostGraph;
  private static WebTestServerApplication WebTestServerApplication => HostGraph!.WebTestServerApplication!;

  public static async Task SetupOnce() => HostGraph = await AdminFeedbackAuthorizationFixture.CreateHostAsync();

  public static async Task CleanUpOnce()
  {
    if (HostGraph is not null)
    {
      await HostGraph.DisposeAsync();
      HostGraph = null;
    }
  }

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Human_Returns_>();

  public static async Task Unauthorized_Given_Anonymous_List()
  {
    using HttpClient httpClient = new() { BaseAddress = WebTestServerApplication.HttpClient.BaseAddress };
    HttpResponseMessage httpResponseMessage = await httpClient.GetAsync("api/admin/feedback");
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Forbidden_Given_Member_Only_Session()
  {
    (string cookie, PrincipalId principalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, principalId, RoleIds.MemberRoleId);
    using HttpClient httpClient = Client(WebTestServerApplication, cookie);

    FeedbackItemId feedbackItemId = await FileFeedbackAsync(httpClient, "Member filing");

    HttpResponseMessage listHttpResponseMessage = await httpClient.GetAsync(new ListFeedback.Query().GetRouteWithQueryString());
    listHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

    HttpResponseMessage changeHttpResponseMessage = await PutStatusAsync(httpClient, feedbackItemId, FeedbackStatus.Planned);
    changeHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Ok_Given_Administrator_And_Filer_Sees_The_Outcome()
  {
    (string filerCookie, PrincipalId filerPrincipalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, filerPrincipalId, RoleIds.MemberRoleId);
    using HttpClient filerHttpClient = Client(WebTestServerApplication, filerCookie);
    FeedbackItemId feedbackItemId = await FileFeedbackAsync(filerHttpClient, "Please triage me");

    (string adminCookie, PrincipalId adminPrincipalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, adminPrincipalId, RoleIds.MemberRoleId, RoleIds.AdministratorRoleId);
    using HttpClient adminHttpClient = Client(WebTestServerApplication, adminCookie);

    HttpResponseMessage listHttpResponseMessage = await adminHttpClient.GetAsync(new ListFeedback.Query().GetRouteWithQueryString());
    listHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    (await listHttpResponseMessage.Content.ReadAsStringAsync()).ShouldContain(feedbackItemId.Value.ToString());

    (await PutStatusAsync(adminHttpClient, feedbackItemId, FeedbackStatus.Planned)).StatusCode.ShouldBe(HttpStatusCode.OK);
    (await PostAsync(adminHttpClient, $"api/admin/feedback/{feedbackItemId.Value}/replies", new { body = "On the roadmap." }))
      .StatusCode.ShouldBe(HttpStatusCode.OK);
    (await PostAsync(adminHttpClient, $"api/admin/feedback/{feedbackItemId.Value}/notes", new { body = "Secret triage note" }))
      .StatusCode.ShouldBe(HttpStatusCode.OK);

    HttpResponseMessage ownHttpResponseMessage = await filerHttpClient.GetAsync($"api/feedback/{feedbackItemId.Value}");
    ownHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await ownHttpResponseMessage.Content.ReadAsStringAsync();
    json.ShouldContain("\"feedbackStatus\":\"Planned\"");
    json.ShouldContain("On the roadmap.");
    json.ShouldNotContain("Secret triage note");
    json.Contains("severity", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();

    (await PutSeverityAsync(adminHttpClient, feedbackItemId, FeedbackSeverity.High)).StatusCode.ShouldBe(HttpStatusCode.OK);
    HttpResponseMessage afterReviewHttpResponseMessage = await filerHttpClient.GetAsync($"api/feedback/{feedbackItemId.Value}");
    (await afterReviewHttpResponseMessage.Content.ReadAsStringAsync()).Contains("severity", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();

    (await PostAsync(filerHttpClient, $"api/feedback/{feedbackItemId.Value}/replies", new { body = "Thank you!" }))
      .StatusCode.ShouldBe(HttpStatusCode.OK);
    (await PostAsync(filerHttpClient, $"api/admin/feedback/{feedbackItemId.Value}/replies", new { body = "Pretending to be admin" }))
      .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Forbidden_Manage_Given_Administrator_With_Feedback_Read_Only()
  {
    (string filerCookie, PrincipalId filerPrincipalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, filerPrincipalId, RoleIds.MemberRoleId);
    FeedbackItemId feedbackItemId;
    using (HttpClient filerHttpClient = Client(WebTestServerApplication, filerCookie))
    {
      feedbackItemId = await FileFeedbackAsync(filerHttpClient, "Read-only admin");
    }

    (string cookie, PrincipalId principalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, principalId, RoleIds.MemberRoleId, RoleIds.AdministratorRoleId);

    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IRolePermissionStore rolePermissionStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRolePermissionStore>();
    IRoleStore roleAggregatesRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRoleStore>();
    IReadOnlyList<string> original = await rolePermissionStore.GetPermissionIdsForRoleAsync(RoleIds.AdministratorRoleId);
    try
    {
      await roleAggregatesRoleStore.SetPermissionIdsForRoleAsync(
        RoleIds.AdministratorRoleId,
        [PermissionIds.AdminAccess, PermissionIds.AdminFeedbackRead, PermissionIds.FeedbackRead, PermissionIds.FeedbackFileSelf]);

      using HttpClient httpClient = Client(WebTestServerApplication, cookie);
      (await httpClient.GetAsync(new ListFeedback.Query().GetRouteWithQueryString())).StatusCode.ShouldBe(HttpStatusCode.OK);
      (await httpClient.GetAsync($"api/admin/feedback/{feedbackItemId.Value}")).StatusCode.ShouldBe(HttpStatusCode.OK);
      (await PutStatusAsync(httpClient, feedbackItemId, FeedbackStatus.Declined)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PutSeverityAsync(httpClient, feedbackItemId, FeedbackSeverity.Low)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PostAsync(httpClient, $"api/admin/feedback/{feedbackItemId.Value}/notes", new { body = "nope" }))
        .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }
    finally
    {
      await roleAggregatesRoleStore.SetPermissionIdsForRoleAsync(RoleIds.AdministratorRoleId, original);
    }
  }

  public static async Task Ok_Download_Given_Administrator_With_Feedback_Read_And_No_File_Self()
  {
    (string filerCookie, PrincipalId filerPrincipalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, filerPrincipalId, RoleIds.MemberRoleId);
    FeedbackAttachmentId feedbackAttachmentId;
    using (HttpClient filerHttpClient = Client(WebTestServerApplication, filerCookie))
    {
      feedbackAttachmentId = await UploadAttachmentAsync(filerHttpClient, "notes.txt", "attached by the filer"u8.ToArray());
      await FileFeedbackAsync(filerHttpClient, "With an attachment", feedbackAttachmentId);
      (await filerHttpClient.GetAsync(DownloadFeedbackAttachment.DownloadPath(feedbackAttachmentId))).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    (string strangerCookie, PrincipalId strangerPrincipalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, strangerPrincipalId, RoleIds.MemberRoleId);
    using (HttpClient strangerHttpClient = Client(WebTestServerApplication, strangerCookie))
    {
      (await strangerHttpClient.GetAsync(DownloadFeedbackAttachment.DownloadPath(feedbackAttachmentId))).StatusCode
        .ShouldBe(HttpStatusCode.NotFound);
    }

    (string cookie, PrincipalId principalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, principalId, RoleIds.AdministratorRoleId);

    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IRolePermissionStore rolePermissionStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRolePermissionStore>();
    IRoleStore roleAggregatesRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRoleStore>();
    IReadOnlyList<string> original = await rolePermissionStore.GetPermissionIdsForRoleAsync(RoleIds.AdministratorRoleId);
    try
    {
      await roleAggregatesRoleStore.SetPermissionIdsForRoleAsync(
        RoleIds.AdministratorRoleId,
        [PermissionIds.AdminAccess, PermissionIds.AdminFeedbackRead]);

      using HttpClient httpClient = Client(WebTestServerApplication, cookie);
      HttpResponseMessage downloadHttpResponseMessage = await httpClient.GetAsync(DownloadFeedbackAttachment.DownloadPath(feedbackAttachmentId));
      downloadHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      (await downloadHttpResponseMessage.Content.ReadAsStringAsync()).ShouldBe("attached by the filer");
    }
    finally
    {
      await roleAggregatesRoleStore.SetPermissionIdsForRoleAsync(RoleIds.AdministratorRoleId, original);
    }
  }

  public static async Task Ok_Owner_Display_Name_Given_Administrator()
  {
    (string filerCookie, PrincipalId filerPrincipalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, filerPrincipalId, RoleIds.MemberRoleId);
    string displayName = await EnsureProfileAsync(WebTestServerApplication, filerPrincipalId);
    FeedbackItemId feedbackItemId;
    using (HttpClient filerHttpClient = Client(WebTestServerApplication, filerCookie))
    {
      feedbackItemId = await FileFeedbackAsync(filerHttpClient, "Named owner");
    }

    (string adminCookie, PrincipalId adminPrincipalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, adminPrincipalId, RoleIds.MemberRoleId, RoleIds.AdministratorRoleId);
    using HttpClient adminHttpClient = Client(WebTestServerApplication, adminCookie);

    ListFeedback.Response listResponse = await ReadAsync<ListFeedback.Response>(
      await adminHttpClient.GetAsync(new ListFeedback.Query { PageSize = ListFeedback.MaxPageSize }.GetRouteWithQueryString()));
    listResponse.Items.Single(item => item.FeedbackItemId == feedbackItemId).OwnerDisplayName.ShouldBe(displayName);

    GetFeedbackForAdmin.Response detailResponse = await ReadAsync<GetFeedbackForAdmin.Response>(
      await adminHttpClient.GetAsync($"api/admin/feedback/{feedbackItemId.Value}"));
    detailResponse.ItemFeedbackAdminView.OwnerDisplayName.ShouldBe(displayName);
  }

  public static async Task Ok_Feedback_Reader_Without_Profiles_Read_Sees_No_Owner_Name()
  {
    (string filerCookie, PrincipalId filerPrincipalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, filerPrincipalId, RoleIds.MemberRoleId);
    string displayName = await EnsureProfileAsync(WebTestServerApplication, filerPrincipalId);
    FeedbackItemId feedbackItemId;
    using (HttpClient filerHttpClient = Client(WebTestServerApplication, filerCookie))
    {
      feedbackItemId = await FileFeedbackAsync(filerHttpClient, "Unnamed owner");
    }

    (string cookie, PrincipalId principalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, principalId, RoleIds.MemberRoleId, RoleIds.OperatorRoleId);

    await using AsyncServiceScope asyncServiceScope = WebTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IRolePermissionStore rolePermissionStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRolePermissionStore>();
    IRoleStore roleAggregatesRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IRoleStore>();
    IReadOnlyList<string> original = await rolePermissionStore.GetPermissionIdsForRoleAsync(RoleIds.OperatorRoleId);
    try
    {
      await roleAggregatesRoleStore.SetPermissionIdsForRoleAsync(
        RoleIds.OperatorRoleId,
        [.. original, PermissionIds.AdminAccess, PermissionIds.AdminFeedbackRead, PermissionIds.FeedbackRead]);

      using HttpClient httpClient = Client(WebTestServerApplication, cookie);
      HttpResponseMessage listHttpResponseMessage = await httpClient.GetAsync(
        new ListFeedback.Query { PageSize = ListFeedback.MaxPageSize }.GetRouteWithQueryString());
      listHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string listJson = await listHttpResponseMessage.Content.ReadAsStringAsync();
      listJson.ShouldContain(feedbackItemId.Value.ToString());
      listJson.ShouldNotContain(displayName);
      ListFeedback.Response response = JsonSerializer
        .Deserialize<ListFeedback.Response>(listJson, ContractSerializationDefaults.JsonSerializerOptions)
        .ShouldNotBeNull();
      response.Items.ShouldAllBe(item => item.OwnerDisplayName == null);
      response.Items.Single(item => item.FeedbackItemId == feedbackItemId).OwnerPrincipalId.ShouldBe(filerPrincipalId);

      HttpResponseMessage getHttpResponseMessage = await httpClient.GetAsync($"api/admin/feedback/{feedbackItemId.Value}");
      getHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string getJson = await getHttpResponseMessage.Content.ReadAsStringAsync();
      getJson.ShouldNotContain(displayName);
      JsonSerializer.Deserialize<GetFeedbackForAdmin.Response>(getJson, ContractSerializationDefaults.JsonSerializerOptions)
        .ShouldNotBeNull().ItemFeedbackAdminView.OwnerDisplayName.ShouldBeNull();
    }
    finally
    {
      await roleAggregatesRoleStore.SetPermissionIdsForRoleAsync(RoleIds.OperatorRoleId, original);
    }
  }
}
