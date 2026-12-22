#region Purpose
// HTTP proof that an admin chat target is write-only, encrypted, used by Ask, and refused to a non-admin.
#endregion

#region Design
// One database, two web-server hosts. The first host sets and replaces the target (a non-default
// endpoint and model plus the key) over HTTP with an accepting probe. Ask's resolver on that same
// host returns the new key, and the chat-client factory receives the stored endpoint and model.
// The second host unprotects it, so the Data Protection ring in Postgres is what was written. A host AI:ApiKey on a third host wins and
// rejects writes. Template-excluded when postgres is off.
#endregion

namespace ChatTargetAdmin_;

using GetChatTarget = TimeWarp.Architecture.Features.AgentChats.GetChatTarget;
using static TimeWarp.Architecture.Web.Server.Integration.Tests.Features.Identity.Infrastructure.CredentialCeremonyHelpers;

internal class Returns_
{
  private const string Secret = "xai-test-key-398-aaaa";
  private const string Replacement = "xai-test-key-398-bbbb";
  private const string HostSecret = "xai-host-key-398-hhhh";
  private const string SiteEndpoint = "https://llm.example.test/openai/v1";
  private const string SiteModel = "example-chat-1";

  private static string? ConnectionString;
  private static bool Skip;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Returns_>();

  public static async Task SetupOnce()
  {
    PostgresTestAvailability postgresTestAvailability = await PostgresTestAvailability.ResolveAsync("timewarp_chat_target_admin_tests");
    if (postgresTestAvailability.AdminConnectionString is not { } adminConnectionString)
    {
      if (PostgresTestAvailability.IsCiEnvironment())
      {
        throw new InvalidOperationException(
          "Admin chat target regression requires Postgres under CI. " + postgresTestAvailability.SkipReason);
      }

      Skip = true;
      Console.WriteLine($"[SKIP] ChatTargetAdmin_: {postgresTestAvailability.SkipReason ?? "no connection"}");
      return;
    }

    ConnectionString = await CreateDatabaseAsync(adminConnectionString);
    await using PostgresDbContext postgresDbContext = new(
      new DbContextOptionsBuilder<PostgresDbContext>().UseNpgsql(ConnectionString).Options);
    await postgresDbContext.Database.MigrateAsync();
  }

  public static Task CleanUpOnce() => Task.CompletedTask;

  public static async Task Stored_Key_Should_Be_Write_Only_Encrypted_And_Used_By_Ask()
  {
    if (Skip)
    {
      return;
    }

    CapturingChatClientFactory capturedCapturingChatClientFactory = new();
    await using (HostGraph firstHostGraph = await StartAsync(apiKey: "", configure: serviceCollection =>
    {
      serviceCollection.RemoveAll<IAiChatClientFactory>();
      serviceCollection.AddSingleton<IAiChatClientFactory>(capturedCapturingChatClientFactory);
      serviceCollection.RemoveAll<IChatTargetProbe>();
      serviceCollection.AddSingleton<IChatTargetProbe>(new AcceptingProbe());
    }))
    {
    using HttpClient anonymousHttpClient = Client(firstHostGraph);
    (await anonymousHttpClient.GetAsync("api/admin/ai/chat-target")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

    (PrincipalId memberPrincipalId, string memberCookie) = await RegisterPasskeyAndMintSessionAsync(firstHostGraph.WebTestServerApplication!);
    await SetRolesAsync(firstHostGraph, memberPrincipalId, [RoleIds.MemberRoleId]);
    using HttpClient memberHttpClient = Client(firstHostGraph, memberCookie);
    (await memberHttpClient.GetAsync("api/admin/ai/chat-target")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    (await memberHttpClient.PutAsync("api/admin/ai/chat-target", Json(Secret))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    (await memberHttpClient.DeleteAsync("api/admin/ai/chat-target")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

    (PrincipalId adminPrincipalId, string adminCookie) = await RegisterPasskeyAndMintSessionAsync(firstHostGraph.WebTestServerApplication!);
    await SetRolesAsync(firstHostGraph, adminPrincipalId, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);
    using HttpClient adminHttpClient = Client(firstHostGraph, adminCookie);

    Task<HttpResponseMessage> racedLeft = adminHttpClient.PutAsync("api/admin/ai/chat-target", Json(Secret));
    Task<HttpResponseMessage> racedRight = adminHttpClient.PutAsync("api/admin/ai/chat-target", Json(Replacement));
    await Task.WhenAll(racedLeft, racedRight);
    using HttpResponseMessage leftHttpResponseMessage = await racedLeft;
    using HttpResponseMessage rightHttpResponseMessage = await racedRight;
    leftHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    rightHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string raced = await ResolveAsync(firstHostGraph) ?? "";
    (raced == Secret || raced == Replacement).ShouldBeTrue(raced);

    HttpResponseMessage setHttpResponseMessage = await adminHttpClient.PutAsync("api/admin/ai/chat-target", Json(Secret));
    setHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string setJson = await setHttpResponseMessage.Content.ReadAsStringAsync();
    setJson.ShouldNotContain(Secret);
    PropertyNames(setJson).ShouldNotContain("apiKey");
    GetChatTarget.Response createdResponse = Read(setJson);
    createdResponse.Configured.ShouldBeTrue();
    createdResponse.ManagedByHost.ShouldBeFalse();
    createdResponse.CanChange.ShouldBeTrue();
    createdResponse.Suffix.ShouldBe("aaaa");
    createdResponse.Endpoint.ShouldBe(SiteEndpoint);
    createdResponse.Model.ShouldBe(SiteModel);
    createdResponse.SetByPrincipalId.ShouldBe(adminPrincipalId);

    (await ResolveAsync(firstHostGraph)).ShouldBe(Secret);
    await CompleteAsync(adminHttpClient, capturedCapturingChatClientFactory, Secret);

    HttpResponseMessage replacedHttpResponseMessage = await adminHttpClient.PutAsync("api/admin/ai/chat-target", Json(Replacement));
    replacedHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string replacedJson = await replacedHttpResponseMessage.Content.ReadAsStringAsync();
    replacedJson.ShouldNotContain(Replacement);
    Read(replacedJson).Suffix.ShouldBe("bbbb");
    (await ResolveAsync(firstHostGraph)).ShouldBe(Replacement);
    await CompleteAsync(adminHttpClient, capturedCapturingChatClientFactory, Replacement);
    capturedCapturingChatClientFactory.Keys.ShouldBe([Secret, Replacement]);
    capturedCapturingChatClientFactory.Endpoints.ShouldAllBe(endpoint => endpoint == SiteEndpoint);
    capturedCapturingChatClientFactory.Models.ShouldAllBe(model => model == SiteModel);

    await using (AsyncServiceScope asyncServiceScope = firstHostGraph.WebTestServerApplication!.WebApplicationHost.ServiceProvider.CreateAsyncScope())
    {
      PostgresDbContext postgresDbContext = asyncServiceScope.ServiceProvider.GetRequiredService<PostgresDbContext>();
      ProtectedSecret rowProtectedSecret = await postgresDbContext.ProtectedSecretsDbSet.SingleAsync();
      rowProtectedSecret.Name.ShouldBe(SiteChatTargetNames.Name);
      rowProtectedSecret.Purpose.ShouldBe(SiteChatTargetNames.Purpose);
      rowProtectedSecret.Ciphertext.ShouldNotContain(Replacement);
      rowProtectedSecret.Ciphertext.ShouldNotContain(Secret);
      rowProtectedSecret.Suffix.ShouldBe("bbbb");
      string plain = asyncServiceScope.ServiceProvider.GetRequiredService<IDataProtectionProvider>()
        .CreateProtector(SiteChatTargetNames.Purpose)
        .Unprotect(rowProtectedSecret.Ciphertext);
      using JsonDocument plainJsonDocument = JsonDocument.Parse(plain);
      plainJsonDocument.RootElement.GetProperty("endpoint").GetString().ShouldBe(SiteEndpoint);
      plainJsonDocument.RootElement.GetProperty("model").GetString().ShouldBe(SiteModel);
      plainJsonDocument.RootElement.GetProperty("apiKey").GetString().ShouldBe(Replacement);
    }
    }

    await using (HostGraph secondHostGraph = await StartAsync(apiKey: ""))
    {
      (await ResolveAsync(secondHostGraph)).ShouldBe(Replacement);
    }

    await using (HostGraph hostOwnedHostGraph = await StartAsync(apiKey: HostSecret))
    {
      (await ResolveAsync(hostOwnedHostGraph)).ShouldBe(HostSecret);
      (PrincipalId hostAdminPrincipalId, string hostCookie) = await RegisterPasskeyAndMintSessionAsync(hostOwnedHostGraph.WebTestServerApplication!);
      await SetRolesAsync(hostOwnedHostGraph, hostAdminPrincipalId, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);
      using HttpClient hostHttpClient = Client(hostOwnedHostGraph, hostCookie);
      HttpResponseMessage hostStatusHttpResponseMessage = await hostHttpClient.GetAsync("api/admin/ai/chat-target");
      hostStatusHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string hostJson = await hostStatusHttpResponseMessage.Content.ReadAsStringAsync();
      hostJson.ShouldNotContain(HostSecret);
      hostJson.ShouldNotContain(Replacement);
      GetChatTarget.Response hostViewResponse = Read(hostJson);
      hostViewResponse.ManagedByHost.ShouldBeTrue();
      hostViewResponse.CanChange.ShouldBeFalse();
      hostViewResponse.Suffix.ShouldBeNull();
      hostViewResponse.Endpoint.ShouldBe(AiChatDefaults.DefaultEndpoint);
      hostViewResponse.Model.ShouldBe(AiChatDefaults.DefaultModel);
      hostJson.ShouldContain(AiChatDefaults.DefaultEndpoint);
      hostJson.ShouldContain(AiChatDefaults.DefaultModel);
      HttpResponseMessage refusedHttpResponseMessage = await hostHttpClient.PutAsync("api/admin/ai/chat-target", Json(Secret));
      refusedHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);
      (await refusedHttpResponseMessage.Content.ReadAsStringAsync()).ShouldNotContain(Secret);
    }

    await using (HostGraph clearingHostGraph = await StartAsync(apiKey: ""))
    {
      (PrincipalId clearAdminPrincipalId, string clearCookie) = await RegisterPasskeyAndMintSessionAsync(clearingHostGraph.WebTestServerApplication!);
      await SetRolesAsync(clearingHostGraph, clearAdminPrincipalId, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);
      using HttpClient clearHttpClient = Client(clearingHostGraph, clearCookie);
      HttpResponseMessage clearedHttpResponseMessage = await clearHttpClient.DeleteAsync("api/admin/ai/chat-target");
      clearedHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string clearedJson = await clearedHttpResponseMessage.Content.ReadAsStringAsync();
      clearedJson.ShouldNotContain(Replacement);
      Read(clearedJson).Configured.ShouldBeFalse();
      (await ResolveAsync(clearingHostGraph)).ShouldBeNull();
    }
  }

  private static async Task<HostGraph> StartAsync(string apiKey, Action<IServiceCollection>? configure = null)
  {
    Dictionary<string, string?> configuration = new(WebTestServerApplication.HttpsServiceEndpoints)
    {
      ["PostgresDbOptions:ConnectionString"] = ConnectionString,
      ["AI:ApiKey"] = apiKey,
      ["AI:Endpoint"] = string.IsNullOrEmpty(apiKey) ? null : AiChatDefaults.DefaultEndpoint,
      ["AI:Model"] = string.IsNullOrEmpty(apiKey) ? null : AiChatDefaults.DefaultModel,
      ["AI:UseFakeUpstream"] = "false",
    };
    return await HostGraphFactory.CreateWebAsync(configure, configuration);
  }

  private static async Task CompleteAsync(HttpClient httpClient, CapturingChatClientFactory capturedCapturingChatClientFactory, string expectedKey)
  {
    using StringContent bodyStringContent = new(
      """{"messages":[{"role":"user","text":"hi","toolCalls":[],"images":[]}],"tools":[]}""",
      Encoding.UTF8,
      "application/json");
    HttpResponseMessage httpResponseMessage = await httpClient.PostAsync("api/agent-chat/completions", bodyStringContent);
    string text = await httpResponseMessage.Content.ReadAsStringAsync();
    httpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK, text);
    capturedCapturingChatClientFactory.Keys.ShouldContain(expectedKey);
  }

  private sealed class AcceptingProbe : IChatTargetProbe
  {
    public Task<OneOf<bool, SharedProblemDetails>> ValidateAsync(string endpoint, string apiKey, CancellationToken cancellationToken)
    {
      endpoint.ShouldBe(SiteEndpoint);
      ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
      cancellationToken.ThrowIfCancellationRequested();
      return Task.FromResult<OneOf<bool, SharedProblemDetails>>(true);
    }
  }

  private sealed class CapturingChatClientFactory : IAiChatClientFactory
  {
    public List<string> Keys { get; } = [];

    public List<string> Endpoints { get; } = [];

    public List<string> Models { get; } = [];

    public IChatClient Create(
      string apiKey,
      string endpoint,
      string model,
      bool enableSensitiveTelemetry,
      ChatTargetOrigin chatTargetOrigin)
    {
      _ = enableSensitiveTelemetry;
      _ = chatTargetOrigin;
      Keys.Add(apiKey);
      Endpoints.Add(endpoint);
      Models.Add(model);
      return new StubChatClient();
    }

    private sealed class StubChatClient : IChatClient
    {
      public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
      {
        _ = messages;
        _ = options;
        _ = cancellationToken;
        return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "ok")));
      }

      public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

      public object? GetService(Type serviceType, object? serviceKey = null) => null;

      public void Dispose()
      {
      }
    }
  }

  private static async Task<string?> ResolveAsync(HostGraph hostGraph)
  {
    await using AsyncServiceScope asyncServiceScope = hostGraph.WebTestServerApplication!.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    ISiteChatTarget siteChatTarget = asyncServiceScope.ServiceProvider.GetRequiredService<ISiteChatTarget>();
    ChatTarget? chatTarget = await siteChatTarget.ResolveAsync(CancellationToken.None);
    return chatTarget?.ApiKey;
  }

  private static async Task SetRolesAsync(HostGraph hostGraph, PrincipalId principalId, RoleId[] roles)
  {
    await using AsyncServiceScope asyncServiceScope = hostGraph.WebTestServerApplication!.WebApplicationHost.ServiceProvider.CreateAsyncScope();
    IPrincipalRoleStore principalRoleStore = asyncServiceScope.ServiceProvider.GetRequiredService<IPrincipalRoleStore>();
    await principalRoleStore.SetRoleIdsAsync(principalId, roles);
  }

  private static HttpClient Client(HostGraph hostGraph, string? cookie = null)
  {
    HttpClient httpClient = new() { BaseAddress = hostGraph.WebTestServerApplication!.HttpClient.BaseAddress };
    if (cookie is not null)
    {
      httpClient.DefaultRequestHeaders.Add("Cookie", cookie);
    }

    return httpClient;
  }

  private static StringContent Json(string apiKey) =>
    new(
      JsonSerializer.Serialize(new { endpoint = SiteEndpoint + "/", model = SiteModel, apiKey }, ContractSerializationDefaults.JsonSerializerOptions),
      Encoding.UTF8,
      "application/json");

  private static string[] PropertyNames(string json)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    return [.. jsonDocument.RootElement.EnumerateObject().Select(static jsonProperty => jsonProperty.Name)];
  }

  private static GetChatTarget.Response Read(string json) =>
    JsonSerializer.Deserialize<GetChatTarget.Response>(json, ContractSerializationDefaults.JsonSerializerOptions)
    ?? throw new InvalidOperationException("Chat target status deserialized to null.");

  private static async Task<string> CreateDatabaseAsync(string adminConnectionString)
  {
    string databaseName = "chat_target_" + Guid.NewGuid().ToString("N");
    await using NpgsqlConnection npgsqlConnection = new(adminConnectionString);
    await npgsqlConnection.OpenAsync();
    await using NpgsqlCommand npgsqlCommand = npgsqlConnection.CreateCommand();
#pragma warning disable CA2100 // databaseName is minted above from a Guid, never caller input.
    npgsqlCommand.CommandText = $"CREATE DATABASE \"{databaseName}\"";
#pragma warning restore CA2100
    await npgsqlCommand.ExecuteNonQueryAsync();
    return new NpgsqlConnectionStringBuilder(adminConnectionString) { Database = databaseName }.ConnectionString;
  }
}
