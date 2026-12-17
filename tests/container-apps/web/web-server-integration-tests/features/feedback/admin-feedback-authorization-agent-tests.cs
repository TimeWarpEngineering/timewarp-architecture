#region Purpose
// End-to-end proof of the admin feedback endpoints under agent bearer tokens: per-scope grants, the
// four-scope workflow, and role-assigned agents not inheriting human grants.
#endregion

#region Design
// Real HTTP, isolated clients, roles via IPrincipalRoleStore, as in the
// principals-authorization-*-tests files. Human sessions are in admin-feedback-authorization-human-tests.
// A real agent bearer token is the only grant. feedback:read lists and is refused
// the writes. Each write scope is refused the other writes and the list. Reply needs
// admin.feedback.manage, which no agent scope expands to, so an ordinary agent token is 403 even
// when it holds every feedback scope (the route accepts the agent scheme for a linked agent acting
// for an administrator, task 409). A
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
    FeedbackItemId feedbackItemId;
    using (HttpClient filerHttpClient = Client(WebTestServerApplication, filerCookie))
    {
      feedbackItemId = await FileFeedbackFromPageAsync(filerHttpClient, "Agent triage target", "/Counter");
    }

    string? serverVersion = typeof(TimeWarp.Architecture.Web.Server.IAssemblyMarker).Assembly
      .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
      ?.InformationalVersion;
    serverVersion.ShouldNotBeNullOrWhiteSpace();

    (string readToken, IntegrationSoftwareAgentKey readIntegrationSoftwareAgentKey) = await IssueTokenAsync(WebTestServerApplication, AgentScopes.FeedbackRead);
    (string noteToken, IntegrationSoftwareAgentKey noteIntegrationSoftwareAgentKey) = await IssueTokenAsync(WebTestServerApplication, AgentScopes.FeedbackNote);
    (string severityToken, IntegrationSoftwareAgentKey severityIntegrationSoftwareAgentKey) = await IssueTokenAsync(WebTestServerApplication, AgentScopes.FeedbackSeverity);
    (string statusToken, IntegrationSoftwareAgentKey statusIntegrationSoftwareAgentKey) = await IssueTokenAsync(WebTestServerApplication, AgentScopes.FeedbackStatus);
    (string everyToken, IntegrationSoftwareAgentKey everyIntegrationSoftwareAgentKey) = await IssueTokenAsync(WebTestServerApplication,
      AgentScopes.FeedbackRead,
      AgentScopes.FeedbackNote,
      AgentScopes.FeedbackSeverity,
      AgentScopes.FeedbackStatus);

    using (HttpClient readerHttpClient = Bearer(WebTestServerApplication, readToken, readIntegrationSoftwareAgentKey))
    {
      HttpResponseMessage listHttpResponseMessage = await readerHttpClient.GetAsync(new ListFeedback.Query().GetRouteWithQueryString());
      listHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      (await listHttpResponseMessage.Content.ReadAsStringAsync()).ShouldContain(feedbackItemId.Value.ToString());
      ListFeedback.Response changedResponse = await ReadAsync<ListFeedback.Response>(await readerHttpClient.GetAsync(
        new ListFeedback.Query { ActivityFrom = beforeFiling, PageSize = ListFeedback.MaxPageSize }.GetRouteWithQueryString()));
      changedResponse.Items.Single(item => item.FeedbackItemId == feedbackItemId).LastActivityAt.ShouldBeGreaterThanOrEqualTo(beforeFiling);
      ListFeedback.Response laterResponse = await ReadAsync<ListFeedback.Response>(await readerHttpClient.GetAsync(
        new ListFeedback.Query { ActivityFrom = DateTimeOffset.UtcNow.AddHours(1) }.GetRouteWithQueryString()));
      laterResponse.Items.ShouldNotContain(item => item.FeedbackItemId == feedbackItemId);
      ListFeedback.Item listedItem = changedResponse.Items.Single(item => item.FeedbackItemId == feedbackItemId);
      listedItem.AppVersion.ShouldBe(serverVersion);
      listedItem.PagePath.ShouldBe("/Counter");
      GetFeedbackForAdmin.Response detailResponse = await ReadAsync<GetFeedbackForAdmin.Response>(
        await readerHttpClient.GetAsync($"api/admin/feedback/{feedbackItemId.Value}"));
      detailResponse.ItemFeedbackAdminView.AppVersion.ShouldBe(serverVersion);
      detailResponse.ItemFeedbackAdminView.PagePath.ShouldBe("/Counter");
      (await PostNoteAsync(readerHttpClient, feedbackItemId, "from read")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PutSeverityAsync(readerHttpClient, feedbackItemId, FeedbackSeverity.Low)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PutStatusAsync(readerHttpClient, feedbackItemId, FeedbackStatus.UnderReview)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PostReplyAsync(readerHttpClient, feedbackItemId)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    using (HttpClient noteHttpClient = Bearer(WebTestServerApplication, noteToken, noteIntegrationSoftwareAgentKey))
    {
      (await noteHttpClient.GetAsync(new ListFeedback.Query().GetRouteWithQueryString())).StatusCode
        .ShouldBe(HttpStatusCode.Forbidden);
      (await PutSeverityAsync(noteHttpClient, feedbackItemId, FeedbackSeverity.Low)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PutStatusAsync(noteHttpClient, feedbackItemId, FeedbackStatus.UnderReview)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PostReplyAsync(noteHttpClient, feedbackItemId)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PostNoteAsync(noteHttpClient, feedbackItemId, "internal")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    using (HttpClient severityHttpClient = Bearer(WebTestServerApplication, severityToken, severityIntegrationSoftwareAgentKey))
    {
      (await severityHttpClient.GetAsync(new ListFeedback.Query().GetRouteWithQueryString())).StatusCode
        .ShouldBe(HttpStatusCode.Forbidden);
      (await PostNoteAsync(severityHttpClient, feedbackItemId, "nope")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PutStatusAsync(severityHttpClient, feedbackItemId, FeedbackStatus.UnderReview)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PostReplyAsync(severityHttpClient, feedbackItemId)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PutSeverityAsync(severityHttpClient, feedbackItemId, FeedbackSeverity.Low)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    using (HttpClient statusHttpClient = Bearer(WebTestServerApplication, statusToken, statusIntegrationSoftwareAgentKey))
    {
      (await statusHttpClient.GetAsync(new ListFeedback.Query().GetRouteWithQueryString())).StatusCode
        .ShouldBe(HttpStatusCode.Forbidden);
      (await PostNoteAsync(statusHttpClient, feedbackItemId, "nope")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PutSeverityAsync(statusHttpClient, feedbackItemId, FeedbackSeverity.High)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PostReplyAsync(statusHttpClient, feedbackItemId)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
      (await PutStatusAsync(statusHttpClient, feedbackItemId, FeedbackStatus.UnderReview)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    using HttpClient everyHttpClient = Bearer(WebTestServerApplication, everyToken, everyIntegrationSoftwareAgentKey);
    (await PostReplyAsync(everyHttpClient, feedbackItemId)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
  }

  public static async Task Ok_Given_Four_Scope_Token_Processes_A_New_Item()
  {
    (string filerCookie, PrincipalId filerPrincipalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, filerPrincipalId, RoleIds.MemberRoleId);
    FeedbackItemId feedbackItemId;
    using (HttpClient filerHttpClient = Client(WebTestServerApplication, filerCookie))
    {
      feedbackItemId = await FileFeedbackAsync(filerHttpClient, "Reviewer loop target");
    }

    (string token, IntegrationSoftwareAgentKey reviewerIntegrationSoftwareAgentKey) = await IssueTokenAsync(WebTestServerApplication,
      AgentScopes.FeedbackRead,
      AgentScopes.FeedbackNote,
      AgentScopes.FeedbackSeverity,
      AgentScopes.FeedbackStatus);

    using HttpClient reviewerHttpClient = Bearer(WebTestServerApplication, token, reviewerIntegrationSoftwareAgentKey);
    ListFeedback.Query listNewQuery = new()
    {
      FeedbackStatus = FeedbackStatus.New,
      PageSize = ListFeedback.MaxPageSize,
    };
    string listRoute = listNewQuery.GetRouteWithQueryString();
    ListFeedback.Response beforeResponse = await ReadAsync<ListFeedback.Response>(await reviewerHttpClient.GetAsync(listRoute));
    beforeResponse.Items.ShouldContain(item => item.FeedbackItemId == feedbackItemId);

    GetFeedbackForAdmin.Response detailResponse = await ReadAsync<GetFeedbackForAdmin.Response>(
      await reviewerHttpClient.GetAsync($"api/admin/feedback/{feedbackItemId.Value}"));
    detailResponse.ItemFeedbackAdminView.FeedbackItemId.ShouldBe(feedbackItemId);

    (await PutSeverityAsync(reviewerHttpClient, feedbackItemId, FeedbackSeverity.High)).StatusCode.ShouldBe(HttpStatusCode.OK);
    (await PostNoteAsync(reviewerHttpClient, feedbackItemId, "Reviewed by the agent")).StatusCode.ShouldBe(HttpStatusCode.OK);
    (await PutStatusAsync(reviewerHttpClient, feedbackItemId, FeedbackStatus.UnderReview)).StatusCode.ShouldBe(HttpStatusCode.OK);

    ListFeedback.Response afterResponse = await ReadAsync<ListFeedback.Response>(await reviewerHttpClient.GetAsync(listRoute));
    afterResponse.Items.ShouldNotContain(item => item.FeedbackItemId == feedbackItemId);
  }

  public static async Task Role_Assigned_Agent_Should_Not_Inherit_Human_Grants()
  {
    (string filerCookie, PrincipalId filerPrincipalId) = await MintIdentitySessionCookie(WebTestServerApplication);
    await SetRolesAsync(WebTestServerApplication, filerPrincipalId, RoleIds.MemberRoleId);
    string displayName = await EnsureProfileAsync(WebTestServerApplication, filerPrincipalId);
    FeedbackItemId feedbackItemId;
    FeedbackAttachmentId feedbackAttachmentId;
    using (HttpClient filerHttpClient = Client(WebTestServerApplication, filerCookie))
    {
      feedbackAttachmentId = await UploadAttachmentAsync(filerHttpClient, "notes.txt", "attached by the filer"u8.ToArray());
      feedbackItemId = await FileFeedbackAsync(filerHttpClient, "Role assigned agent", feedbackAttachmentId);
    }

    (PrincipalId notePrincipalId, string noteToken, IntegrationSoftwareAgentKey noteIntegrationSoftwareAgentKey) = await IssueTokenForPrincipalAsync(WebTestServerApplication, AgentScopes.FeedbackNote);
    await SetRolesAsync(WebTestServerApplication, notePrincipalId, RoleIds.AdministratorRoleId);
    using (HttpClient noteHttpClient = Bearer(WebTestServerApplication, noteToken, noteIntegrationSoftwareAgentKey))
    {
      (await noteHttpClient.GetAsync(DownloadFeedbackAttachment.DownloadPath(feedbackAttachmentId))).StatusCode
        .ShouldBe(HttpStatusCode.NotFound);
    }

    (PrincipalId readPrincipalId, string readToken, IntegrationSoftwareAgentKey readIntegrationSoftwareAgentKey) = await IssueTokenForPrincipalAsync(WebTestServerApplication, AgentScopes.FeedbackRead);
    await SetRolesAsync(WebTestServerApplication, readPrincipalId, RoleIds.AdministratorRoleId);
    using HttpClient readerHttpClient = Bearer(WebTestServerApplication, readToken, readIntegrationSoftwareAgentKey);
    HttpResponseMessage downloadHttpResponseMessage = await readerHttpClient.GetAsync(DownloadFeedbackAttachment.DownloadPath(feedbackAttachmentId));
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
    ListFeedback.Item rowItem = response.Items.Single(item => item.FeedbackItemId == feedbackItemId);
    rowItem.OwnerPrincipalId.ShouldBe(filerPrincipalId);
    rowItem.OwnerDisplayName.ShouldBeNull();

    HttpResponseMessage detailHttpResponseMessage = await readerHttpClient.GetAsync($"api/admin/feedback/{feedbackItemId.Value}");
    detailHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string detailJson = await detailHttpResponseMessage.Content.ReadAsStringAsync();
    detailJson.ShouldNotContain(displayName);
    JsonSerializer.Deserialize<GetFeedbackForAdmin.Response>(detailJson, ContractSerializationDefaults.JsonSerializerOptions)
      .ShouldNotBeNull().ItemFeedbackAdminView.OwnerDisplayName.ShouldBeNull();
  }
}
