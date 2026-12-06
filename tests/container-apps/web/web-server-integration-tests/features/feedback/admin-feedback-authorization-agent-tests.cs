#region Purpose
// End-to-end proof of the admin feedback endpoints under agent bearer tokens: per-scope grants, the
// four-scope workflow, and role-assigned agents not inheriting human grants.
#endregion

#region Design
// Real HTTP, isolated clients, roles via IPrincipalRoleStore, as in the
// principals-authorization-*-tests files. Human sessions are in admin-feedback-authorization-human-tests.
// A real agent bearer token is the only grant. feedback:read lists and is refused
// the writes. Each write scope is refused the other writes and the list. Reply stays on the
// human schemes, so an agent token is 401 even when it holds every feedback scope. A
// principal who also holds Administrator is still evaluated as the agent token: a
// feedback:note token cannot download, and a feedback:read token does not receive the
// owner display name.
// The feedback:read token lists with ActivityFrom (no extra scope). A bound before the
// filing returns the item with LastActivityAt; a bound an hour ahead does not.
// The same token reads AppVersion (the web-server assembly's informational version,
// set by the server) and PagePath (sent by the filer) on the list item and the detail.
// One token that holds all four feedback scopes lists Status = New, reads the item, sets
// severity, adds a note, and moves status off New. The next Status = New list omits it.
#endregion

namespace AdminFeedbackAuthorization_;

using DownloadFeedbackAttachment = TimeWarp.Architecture.Features.Feedback.DownloadFeedbackAttachment;
using GetFeedbackForAdmin = TimeWarp.Architecture.Features.Feedback.GetFeedbackForAdmin;
using ListFeedback = TimeWarp.Architecture.Features.Feedback.ListFeedback;
using static AdminFeedbackAuthorization_.AdminFeedbackAuthorizationFixture;

internal class Agent_Returns_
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
  internal static void Register() => RegisterTests<Agent_Returns_>();

  public static async Task Scoped_Given_Agent_Bearer_Tokens()
  {
    (string filerCookie, PrincipalId filerPrincipalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, filerPrincipalId, RoleIds.MemberRoleId);
    DateTimeOffset beforeFiling = DateTimeOffset.UtcNow.AddMinutes(-1);
    Guid itemId;
    using (HttpClient filerHttpClient = Client(WebTestServerApplication, filerCookie))
    {
      itemId = await FileFeedbackFromPageAsync(filerHttpClient, "Agent triage target", "/Counter");
    }

    string? serverVersion = typeof(TimeWarp.Architecture.Web.Server.IAssemblyMarker).Assembly
      .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
      ?.InformationalVersion;
    serverVersion.ShouldNotBeNullOrWhiteSpace();

    string readToken = await IssueTokenAsync(WebTestServerApplication, AgentScopes.FeedbackRead);
    string noteToken = await IssueTokenAsync(WebTestServerApplication, AgentScopes.FeedbackNote);
    string severityToken = await IssueTokenAsync(WebTestServerApplication, AgentScopes.FeedbackSeverity);
    string statusToken = await IssueTokenAsync(WebTestServerApplication, AgentScopes.FeedbackStatus);
    string everyToken = await IssueTokenAsync(WebTestServerApplication,
      AgentScopes.FeedbackRead,
      AgentScopes.FeedbackNote,
      AgentScopes.FeedbackSeverity,
      AgentScopes.FeedbackStatus);

    using (HttpClient readerHttpClient = Bearer(WebTestServerApplication, readToken))
    {
      HttpResponseMessage listHttpResponseMessage = await readerHttpClient.GetAsync(new ListFeedback.Query().GetRouteWithQueryString());
      listHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      (await listHttpResponseMessage.Content.ReadAsStringAsync()).ShouldContain(itemId.ToString());
      ListFeedback.Response changedResponse = await ReadAsync<ListFeedback.Response>(await readerHttpClient.GetAsync(
        new ListFeedback.Query { ActivityFrom = beforeFiling, PageSize = ListFeedback.MaxPageSize }.GetRouteWithQueryString()));
      changedResponse.Items.Single(item => item.FeedbackItemId.Value == itemId).LastActivityAt.ShouldBeGreaterThanOrEqualTo(beforeFiling);
      ListFeedback.Response laterResponse = await ReadAsync<ListFeedback.Response>(await readerHttpClient.GetAsync(
        new ListFeedback.Query { ActivityFrom = DateTimeOffset.UtcNow.AddHours(1) }.GetRouteWithQueryString()));
      laterResponse.Items.ShouldNotContain(item => item.FeedbackItemId.Value == itemId);
      ListFeedback.Item listedItem = changedResponse.Items.Single(item => item.FeedbackItemId.Value == itemId);
      listedItem.AppVersion.ShouldBe(serverVersion);
      listedItem.PagePath.ShouldBe("/Counter");
      GetFeedbackForAdmin.Response detailResponse = await ReadAsync<GetFeedbackForAdmin.Response>(
        await readerHttpClient.GetAsync($"api/admin/feedback/{itemId}"));
      detailResponse.ItemFeedbackAdminView.AppVersion.ShouldBe(serverVersion);
      detailResponse.ItemFeedbackAdminView.PagePath.ShouldBe("/Counter");
      (await PostNoteAsync(readerHttpClient, itemId, "from read")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PutSeverityAsync(readerHttpClient, itemId, FeedbackSeverity.Low)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PutStatusAsync(readerHttpClient, itemId, FeedbackStatus.UnderReview)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PostReplyAsync(readerHttpClient, itemId)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    using (HttpClient noteHttpClient = Bearer(WebTestServerApplication, noteToken))
    {
      (await noteHttpClient.GetAsync(new ListFeedback.Query().GetRouteWithQueryString())).StatusCode
        .ShouldBe(HttpStatusCode.Forbidden);
      (await PutSeverityAsync(noteHttpClient, itemId, FeedbackSeverity.Low)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PutStatusAsync(noteHttpClient, itemId, FeedbackStatus.UnderReview)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PostReplyAsync(noteHttpClient, itemId)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
      (await PostNoteAsync(noteHttpClient, itemId, "internal")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    using (HttpClient severityHttpClient = Bearer(WebTestServerApplication, severityToken))
    {
      (await severityHttpClient.GetAsync(new ListFeedback.Query().GetRouteWithQueryString())).StatusCode
        .ShouldBe(HttpStatusCode.Forbidden);
      (await PostNoteAsync(severityHttpClient, itemId, "nope")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PutStatusAsync(severityHttpClient, itemId, FeedbackStatus.UnderReview)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PostReplyAsync(severityHttpClient, itemId)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
      (await PutSeverityAsync(severityHttpClient, itemId, FeedbackSeverity.Low)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    using (HttpClient statusHttpClient = Bearer(WebTestServerApplication, statusToken))
    {
      (await statusHttpClient.GetAsync(new ListFeedback.Query().GetRouteWithQueryString())).StatusCode
        .ShouldBe(HttpStatusCode.Forbidden);
      (await PostNoteAsync(statusHttpClient, itemId, "nope")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PutSeverityAsync(statusHttpClient, itemId, FeedbackSeverity.High)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PostReplyAsync(statusHttpClient, itemId)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
      (await PutStatusAsync(statusHttpClient, itemId, FeedbackStatus.UnderReview)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    using HttpClient everyHttpClient = Bearer(WebTestServerApplication, everyToken);
    (await PostReplyAsync(everyHttpClient, itemId)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  public static async Task Ok_Given_Four_Scope_Token_Processes_A_New_Item()
  {
    (string filerCookie, PrincipalId filerPrincipalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, filerPrincipalId, RoleIds.MemberRoleId);
    Guid itemId;
    using (HttpClient filerHttpClient = Client(WebTestServerApplication, filerCookie))
    {
      itemId = await FileFeedbackAsync(filerHttpClient, "Reviewer loop target");
    }

    string token = await IssueTokenAsync(WebTestServerApplication,
      AgentScopes.FeedbackRead,
      AgentScopes.FeedbackNote,
      AgentScopes.FeedbackSeverity,
      AgentScopes.FeedbackStatus);

    using HttpClient reviewerHttpClient = Bearer(WebTestServerApplication, token);
    ListFeedback.Query listNewQuery = new()
    {
      FeedbackStatus = FeedbackStatus.New,
      PageSize = ListFeedback.MaxPageSize,
    };
    string listRoute = listNewQuery.GetRouteWithQueryString();
    ListFeedback.Response beforeResponse = await ReadAsync<ListFeedback.Response>(await reviewerHttpClient.GetAsync(listRoute));
    beforeResponse.Items.ShouldContain(item => item.FeedbackItemId.Value == itemId);

    GetFeedbackForAdmin.Response detailResponse = await ReadAsync<GetFeedbackForAdmin.Response>(
      await reviewerHttpClient.GetAsync($"api/admin/feedback/{itemId}"));
    detailResponse.ItemFeedbackAdminView.FeedbackItemId.Value.ShouldBe(itemId);

    (await PutSeverityAsync(reviewerHttpClient, itemId, FeedbackSeverity.High)).StatusCode.ShouldBe(HttpStatusCode.OK);
    (await PostNoteAsync(reviewerHttpClient, itemId, "Reviewed by the agent")).StatusCode.ShouldBe(HttpStatusCode.OK);
    (await PutStatusAsync(reviewerHttpClient, itemId, FeedbackStatus.UnderReview)).StatusCode.ShouldBe(HttpStatusCode.OK);

    ListFeedback.Response afterResponse = await ReadAsync<ListFeedback.Response>(await reviewerHttpClient.GetAsync(listRoute));
    afterResponse.Items.ShouldNotContain(item => item.FeedbackItemId.Value == itemId);
  }

  public static async Task Role_Assigned_Agent_Should_Not_Inherit_Human_Grants()
  {
    (string filerCookie, PrincipalId filerPrincipalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, filerPrincipalId, RoleIds.MemberRoleId);
    string displayName = await EnsureProfileAsync(WebTestServerApplication, filerPrincipalId);
    Guid itemId;
    Guid attachmentId;
    using (HttpClient filerHttpClient = Client(WebTestServerApplication, filerCookie))
    {
      attachmentId = await UploadAttachmentAsync(filerHttpClient, "notes.txt", "attached by the filer"u8.ToArray());
      itemId = await FileFeedbackAsync(filerHttpClient, "Role assigned agent", attachmentId);
    }

    (PrincipalId notePrincipalId, string noteToken) = await IssueTokenForPrincipalAsync(WebTestServerApplication, AgentScopes.FeedbackNote);
    await SetRolesAsync(WebTestServerApplication, notePrincipalId, RoleIds.AdministratorRoleId);
    using (HttpClient noteHttpClient = Bearer(WebTestServerApplication, noteToken))
    {
      (await noteHttpClient.GetAsync(DownloadFeedbackAttachment.DownloadPath(attachmentId))).StatusCode
        .ShouldBe(HttpStatusCode.NotFound);
    }

    (PrincipalId readPrincipalId, string readToken) = await IssueTokenForPrincipalAsync(WebTestServerApplication, AgentScopes.FeedbackRead);
    await SetRolesAsync(WebTestServerApplication, readPrincipalId, RoleIds.AdministratorRoleId);
    using HttpClient readerHttpClient = Bearer(WebTestServerApplication, readToken);
    HttpResponseMessage downloadHttpResponseMessage = await readerHttpClient.GetAsync(DownloadFeedbackAttachment.DownloadPath(attachmentId));
    downloadHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    (await downloadHttpResponseMessage.Content.ReadAsStringAsync()).ShouldBe("attached by the filer");

    HttpResponseMessage listHttpResponseMessage = await readerHttpClient.GetAsync(
      new ListFeedback.Query { PageSize = ListFeedback.MaxPageSize }.GetRouteWithQueryString());
    listHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string listJson = await listHttpResponseMessage.Content.ReadAsStringAsync();
    listJson.ShouldNotContain(displayName);
    ListFeedback.Response response = JsonSerializer
      .Deserialize<ListFeedback.Response>(listJson, ContractSerializationDefaults.JsonSerializerOptions)
      .ShouldNotBeNull();
    ListFeedback.Item rowItem = response.Items.Single(item => item.FeedbackItemId.Value == itemId);
    rowItem.OwnerPrincipalId.ShouldBe(filerPrincipalId);
    rowItem.OwnerDisplayName.ShouldBeNull();

    HttpResponseMessage detailHttpResponseMessage = await readerHttpClient.GetAsync($"api/admin/feedback/{itemId}");
    detailHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string detailJson = await detailHttpResponseMessage.Content.ReadAsStringAsync();
    detailJson.ShouldNotContain(displayName);
    JsonSerializer.Deserialize<GetFeedbackForAdmin.Response>(detailJson, ContractSerializationDefaults.JsonSerializerOptions)
      .ShouldNotBeNull().ItemFeedbackAdminView.OwnerDisplayName.ShouldBeNull();
  }
}
