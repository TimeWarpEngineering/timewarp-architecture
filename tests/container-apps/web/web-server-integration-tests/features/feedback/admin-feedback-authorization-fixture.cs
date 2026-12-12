#region Purpose
// Shared host factory, session / token minting and request helpers for the admin feedback authorization
// test classes.
#endregion

#region Design
// C-create: each test class owns its HostGraph (CreateHostAsync in SetupOnce, DisposeAsync in
// CleanUpOnce) and passes its WebTestServerApplication to the helpers that touch the host. The
// fixture keeps no host state, so no host is shared across classes. Each graph runs over its own
// Postgres database (PostgresWebHost): there is no in-memory feedback store.
#endregion

namespace AdminFeedbackAuthorization_;

using CompletePasskeyRegistration = TimeWarp.Architecture.Features.Identity.CompletePasskeyRegistration;
using GetCurrentSession = TimeWarp.Architecture.Features.Identity.GetCurrentSession;
using StartPasskeyRegistration = TimeWarp.Architecture.Features.Identity.StartPasskeyRegistration;
using UploadFeedbackAttachment = TimeWarp.Architecture.Features.Feedback.UploadFeedbackAttachment;

internal static class AdminFeedbackAuthorizationFixture
{
  public static Task<HostGraph> CreateHostAsync() => PostgresWebHost.CreateWebAsync();

  public static async Task<(string AccessToken, IntegrationSoftwareAgentKey IntegrationSoftwareAgentKey)> IssueTokenAsync(
    WebTestServerApplication webTestServerApplication,
    params string[] scopes)
  {
    (_, string accessToken, IntegrationSoftwareAgentKey integrationSoftwareAgentKey) =
      await IssueTokenForPrincipalAsync(webTestServerApplication, scopes);
    return (accessToken, integrationSoftwareAgentKey);
  }

  public static async Task<(PrincipalId PrincipalId, string AccessToken, IntegrationSoftwareAgentKey IntegrationSoftwareAgentKey)> IssueTokenForPrincipalAsync(
    WebTestServerApplication webTestServerApplication,
    params string[] scopes)
  {
    var integrationSoftwareAgentKey = new IntegrationSoftwareAgentKey();
    (PrincipalId principalId, string _, string accessToken) =
      await CredentialCeremonyHelpers.RegisterAgentKeyAndIssueTokenAsync(
        webTestServerApplication,
        integrationSoftwareAgentKey,
        [.. scopes]);
    return (principalId, accessToken, integrationSoftwareAgentKey);
  }

  public static HttpClient Bearer(
    WebTestServerApplication webTestServerApplication,
    string accessToken,
    IntegrationSoftwareAgentKey integrationSoftwareAgentKey) =>
    BoundAgentHttp.Create(webTestServerApplication.HttpClient.BaseAddress, accessToken, integrationSoftwareAgentKey);

  public static Task<HttpResponseMessage> PostNoteAsync(HttpClient httpClient, FeedbackItemId feedbackItemId, string body) =>
    PostAsync(httpClient, $"api/admin/feedback/{feedbackItemId.Value}/notes", new { body });

  public static Task<HttpResponseMessage> PostReplyAsync(HttpClient httpClient, FeedbackItemId feedbackItemId) =>
    PostAsync(httpClient, $"api/admin/feedback/{feedbackItemId.Value}/replies", new { body = "Hello filer" });

  public static async Task<string> EnsureProfileAsync(WebTestServerApplication webTestServerApplication, PrincipalId principalId)
  {
    await using AsyncServiceScope asyncServiceScope = webTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IProfileStore profileStore = asyncServiceScope.ServiceProvider.GetRequiredService<IProfileStore>();
    ProfileId profileId = ProfileId.From(principalId.Value);
    if (await profileStore.FindAsync(profileId) is { } existingProfile)
    {
      return existingProfile.DisplayName;
    }

    string displayName = $"Filer {principalId.Value:N}";
    await profileStore.AddAsync(TimeWarp.Architecture.Features.Profiles.Domain.Profile.Create(
      profileId, displayName, "en-US", "US", "system"));
    return displayName;
  }

  public static async Task<T> ReadAsync<T>(HttpResponseMessage httpResponseMessage)
  {
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string json = await httpResponseMessage.Content.ReadAsStringAsync();
    return JsonSerializer.Deserialize<T>(json, ContractSerializationDefaults.JsonSerializerOptions)
      ?? throw new InvalidOperationException($"{typeof(T).Name} deserialized to null.");
  }

  public static HttpClient Client(WebTestServerApplication webTestServerApplication, string cookie)
  {
    HttpClient httpClient = new() { BaseAddress = webTestServerApplication.HttpClient.BaseAddress };
    httpClient.DefaultRequestHeaders.Add("Cookie", cookie);
    return httpClient;
  }

  public static async Task<FeedbackItemId> FileFeedbackAsync(HttpClient httpClient, string title, params FeedbackAttachmentId[] feedbackAttachmentIds)
  {
    HttpResponseMessage httpResponseMessage = await PostAsync(
      httpClient,
      "api/feedback",
      new { feedbackKind = "BugReport", title, body = "Body for " + title, emailCopy = false, attachmentIds = feedbackAttachmentIds });
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    using JsonDocument jsonDocument = JsonDocument.Parse(await httpResponseMessage.Content.ReadAsStringAsync());
    return FeedbackItemId.From(jsonDocument.RootElement.GetProperty("feedbackItemId").GetGuid());
  }

  public static async Task<FeedbackItemId> FileFeedbackFromPageAsync(HttpClient httpClient, string title, string pagePath)
  {
    HttpResponseMessage httpResponseMessage = await PostAsync(
      httpClient,
      "api/feedback",
      new { feedbackKind = "BugReport", title, body = "Body for " + title, emailCopy = false, pagePath });
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    using JsonDocument jsonDocument = JsonDocument.Parse(await httpResponseMessage.Content.ReadAsStringAsync());
    return FeedbackItemId.From(jsonDocument.RootElement.GetProperty("feedbackItemId").GetGuid());
  }

  public static async Task<FeedbackAttachmentId> UploadAttachmentAsync(HttpClient httpClient, string fileName, byte[] body)
  {
    using HttpRequestMessage httpRequestMessage = new(HttpMethod.Post, UploadFeedbackAttachment.Command.RouteTemplate);
    ByteArrayContent byteArrayContent = new(body);
    byteArrayContent.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
    httpRequestMessage.Content = byteArrayContent;
    httpRequestMessage.Headers.TryAddWithoutValidation(FileUploadHeaders.FileName, Uri.EscapeDataString(fileName));
    using HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage);
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    using JsonDocument jsonDocument = JsonDocument.Parse(await httpResponseMessage.Content.ReadAsStringAsync());
    return FeedbackAttachmentId.From(jsonDocument.RootElement.GetProperty("feedbackAttachmentId").GetGuid());
  }

  public static Task<HttpResponseMessage> PutStatusAsync(HttpClient httpClient, FeedbackItemId feedbackItemId, FeedbackStatus feedbackStatus) =>
    httpClient.PutAsync(
      $"api/admin/feedback/{feedbackItemId.Value}/status",
      new StringContent(
        JsonSerializer.Serialize(new { feedbackStatus }, ContractSerializationDefaults.JsonSerializerOptions),
        Encoding.UTF8,
        "application/json"));

  public static Task<HttpResponseMessage> PutSeverityAsync(HttpClient httpClient, FeedbackItemId feedbackItemId, FeedbackSeverity feedbackSeverity) =>
    httpClient.PutAsync(
      $"api/admin/feedback/{feedbackItemId.Value}/severity",
      new StringContent(
        JsonSerializer.Serialize(new { feedbackSeverity }, ContractSerializationDefaults.JsonSerializerOptions),
        Encoding.UTF8,
        "application/json"));

  public static Task<HttpResponseMessage> PostAsync(HttpClient httpClient, string route, object body) =>
    httpClient.PostAsync(
      route,
      new StringContent(JsonSerializer.Serialize(body, ContractSerializationDefaults.JsonSerializerOptions), Encoding.UTF8, "application/json"));

  public static async Task SetRolesAsync(WebTestServerApplication webTestServerApplication, PrincipalId principalId, params RoleId[] roleIds)
  {
    await using AsyncServiceScope asyncServiceScope = webTestServerApplication.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, roleIds);
  }

  public static async Task<(string Cookie, PrincipalId PrincipalId)> MintIdentitySessionCookie(WebTestServerApplication webTestServerApplication)
  {
    var integrationSoftwareAuthenticator = new IntegrationSoftwareAuthenticator();
    var testApiService = new TestApiService(webTestServerApplication.HttpClient, ContractSerializationDefaults.JsonSerializerOptions);

    OneOf<StartPasskeyRegistration.Response, FileResponse, SharedProblemDetails> start =
      await webTestServerApplication.GetResponse<StartPasskeyRegistration.Response>(new StartPasskeyRegistration.Command(), CancellationToken.None);
    byte[] challenge = ReadChallenge(start.AsT0.OptionsJson);
    string origin = webTestServerApplication.HttpClient.BaseAddress!.GetLeftPart(UriPartial.Authority);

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

    using HttpClient sessionHttpClient = new() { BaseAddress = webTestServerApplication.HttpClient.BaseAddress };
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

  public static byte[] ReadChallenge(string optionsJson)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(optionsJson);
    string challengeBase64Url = jsonDocument.RootElement.GetProperty("challenge").GetString()!;
    return Base64Url.DecodeFromChars(challengeBase64Url);
  }
}
