#region Purpose
// HTTP proof that an admin key is write-only, encrypted, used by Ask, and refused to a non-admin.
#endregion

#region Design
// One database, two web-server hosts. The first host sets and replaces the key over HTTP. Ask's
// resolver on that same host returns the new key. The second host unprotects it, so the Data
// Protection ring in Postgres is what was written. A host XAI:ApiKey on a third host wins and
// rejects writes. Template-excluded when postgres is off.
#endregion

namespace XaiApiKeyAdmin_;

using GetXaiApiKeyStatus = TimeWarp.Architecture.Features.AgentChats.GetXaiApiKeyStatus;
using static TimeWarp.Architecture.Web.Server.Integration.Tests.Features.Identity.Infrastructure.CredentialCeremonyHelpers;

internal class Returns_
{
  private const string Secret = "xai-test-key-398-aaaa";
  private const string Replacement = "xai-test-key-398-bbbb";
  private const string HostSecret = "xai-host-key-398-hhhh";

  private static string? ConnectionString;
  private static bool Skip;

  [System.Runtime.CompilerServices.ModuleInitializer]
  internal static void Register() => RegisterTests<Returns_>();

  public static async Task SetupOnce()
  {
    PostgresTestAvailability postgresTestAvailability = await PostgresTestAvailability.ResolveAsync("timewarp_xai_api_key_admin_tests");
    if (postgresTestAvailability.AdminConnectionString is not { } adminConnectionString)
    {
      if (PostgresTestAvailability.IsCiEnvironment())
      {
        throw new InvalidOperationException(
          "Admin xAI key regression requires Postgres under CI. " + postgresTestAvailability.SkipReason);
      }

      Skip = true;
      Console.WriteLine($"[SKIP] XaiApiKeyAdmin_: {postgresTestAvailability.SkipReason ?? "no connection"}");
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
    await using (HostGraph firstHostGraph = await StartAsync(apiKey: "", configure: services =>
    {
      services.RemoveAll<IXaiChatClientFactory>();
      services.AddSingleton<IXaiChatClientFactory>(capturedCapturingChatClientFactory);
    }))
    {
    using HttpClient anonymousHttpClient = Client(firstHostGraph);
    (await anonymousHttpClient.GetAsync("api/admin/ai/xai-api-key")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

    (PrincipalId memberPrincipalId, string memberCookie) = await RegisterPasskeyAndMintSessionAsync(firstHostGraph.WebTestServerApplication!);
    await SetRolesAsync(firstHostGraph, memberPrincipalId, [RoleIds.MemberRoleId]);
    using HttpClient memberHttpClient = Client(firstHostGraph, memberCookie);
    (await memberHttpClient.GetAsync("api/admin/ai/xai-api-key")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    (await memberHttpClient.PutAsync("api/admin/ai/xai-api-key", Json(Secret))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    (await memberHttpClient.DeleteAsync("api/admin/ai/xai-api-key")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

    (PrincipalId adminPrincipalId, string adminCookie) = await RegisterPasskeyAndMintSessionAsync(firstHostGraph.WebTestServerApplication!);
    await SetRolesAsync(firstHostGraph, adminPrincipalId, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);
    using HttpClient adminHttpClient = Client(firstHostGraph, adminCookie);

    Task<HttpResponseMessage> racedLeft = adminHttpClient.PutAsync("api/admin/ai/xai-api-key", Json(Secret));
    Task<HttpResponseMessage> racedRight = adminHttpClient.PutAsync("api/admin/ai/xai-api-key", Json(Replacement));
    await Task.WhenAll(racedLeft, racedRight);
    using HttpResponseMessage leftHttpResponseMessage = await racedLeft;
    using HttpResponseMessage rightHttpResponseMessage = await racedRight;
    leftHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    rightHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string raced = await ResolveAsync(firstHostGraph) ?? "";
    (raced == Secret || raced == Replacement).ShouldBeTrue(raced);

    HttpResponseMessage setHttpResponseMessage = await adminHttpClient.PutAsync("api/admin/ai/xai-api-key", Json(Secret));
    setHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string setJson = await setHttpResponseMessage.Content.ReadAsStringAsync();
    setJson.ShouldNotContain(Secret);
    PropertyNames(setJson).ShouldNotContain("apiKey");
    GetXaiApiKeyStatus.Response createdResponse = Read(setJson);
    createdResponse.Configured.ShouldBeTrue();
    createdResponse.ManagedByHost.ShouldBeFalse();
    createdResponse.CanChange.ShouldBeTrue();
    createdResponse.Suffix.ShouldBe("aaaa");
    createdResponse.SetByPrincipalId.ShouldBe(adminPrincipalId);

    (await ResolveAsync(firstHostGraph)).ShouldBe(Secret);
    await CompleteAsync(adminHttpClient, capturedCapturingChatClientFactory, Secret);

    HttpResponseMessage replacedHttpResponseMessage = await adminHttpClient.PutAsync("api/admin/ai/xai-api-key", Json(Replacement));
    replacedHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
    string replacedJson = await replacedHttpResponseMessage.Content.ReadAsStringAsync();
    replacedJson.ShouldNotContain(Replacement);
    Read(replacedJson).Suffix.ShouldBe("bbbb");
    (await ResolveAsync(firstHostGraph)).ShouldBe(Replacement);
    await CompleteAsync(adminHttpClient, capturedCapturingChatClientFactory, Replacement);
    capturedCapturingChatClientFactory.Keys.ShouldBe([Secret, Replacement]);

    await using (AsyncServiceScope asyncServiceScope = firstHostGraph.WebTestServerApplication!.WebApplicationHost.ServiceProvider.CreateAsyncScope())
    {
      PostgresDbContext postgresDbContext = asyncServiceScope.ServiceProvider.GetRequiredService<PostgresDbContext>();
      ProtectedSecret rowProtectedSecret = await postgresDbContext.ProtectedSecretsDbSet.SingleAsync();
      rowProtectedSecret.Name.ShouldBe(SiteXaiApiKeyNames.Name);
      rowProtectedSecret.Purpose.ShouldBe(SiteXaiApiKeyNames.Purpose);
      rowProtectedSecret.Ciphertext.ShouldNotContain(Replacement);
      rowProtectedSecret.Ciphertext.ShouldNotContain(Secret);
      rowProtectedSecret.Suffix.ShouldBe("bbbb");
      string plain = asyncServiceScope.ServiceProvider.GetRequiredService<IDataProtectionProvider>()
        .CreateProtector(SiteXaiApiKeyNames.Purpose)
        .Unprotect(rowProtectedSecret.Ciphertext);
      plain.ShouldBe(Replacement);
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
      HttpResponseMessage hostStatusHttpResponseMessage = await hostHttpClient.GetAsync("api/admin/ai/xai-api-key");
      hostStatusHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.OK);
      string hostJson = await hostStatusHttpResponseMessage.Content.ReadAsStringAsync();
      hostJson.ShouldNotContain(HostSecret);
      hostJson.ShouldNotContain(Replacement);
      GetXaiApiKeyStatus.Response hostViewResponse = Read(hostJson);
      hostViewResponse.ManagedByHost.ShouldBeTrue();
      hostViewResponse.CanChange.ShouldBeFalse();
      hostViewResponse.Suffix.ShouldBeNull();
      HttpResponseMessage refusedHttpResponseMessage = await hostHttpClient.PutAsync("api/admin/ai/xai-api-key", Json(Secret));
      refusedHttpResponseMessage.StatusCode.ShouldBe(HttpStatusCode.Conflict);
      (await refusedHttpResponseMessage.Content.ReadAsStringAsync()).ShouldNotContain(Secret);
    }

    await using (HostGraph clearingHostGraph = await StartAsync(apiKey: ""))
    {
      (PrincipalId clearAdminPrincipalId, string clearCookie) = await RegisterPasskeyAndMintSessionAsync(clearingHostGraph.WebTestServerApplication!);
      await SetRolesAsync(clearingHostGraph, clearAdminPrincipalId, [RoleIds.MemberRoleId, RoleIds.AdministratorRoleId]);
      using HttpClient clearHttpClient = Client(clearingHostGraph, clearCookie);
      HttpResponseMessage clearedHttpResponseMessage = await clearHttpClient.DeleteAsync("api/admin/ai/xai-api-key");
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
      ["XAI:ApiKey"] = apiKey,
      ["XAI:UseFakeUpstream"] = "false",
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

  private sealed class CapturingChatClientFactory : IXaiChatClientFactory
  {
    public List<string> Keys { get; } = [];

    public IChatClient Create(string apiKey, string endpoint, string model, bool enableSensitiveTelemetry)
    {
      _ = endpoint;
      _ = model;
      _ = enableSensitiveTelemetry;
      Keys.Add(apiKey);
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
    ISiteXaiApiKey siteXaiApiKey = asyncServiceScope.ServiceProvider.GetRequiredService<ISiteXaiApiKey>();
    return await siteXaiApiKey.ResolveApiKeyAsync(CancellationToken.None);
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
    new(JsonSerializer.Serialize(new { apiKey }, ContractSerializationDefaults.JsonSerializerOptions), Encoding.UTF8, "application/json");

  private static string[] PropertyNames(string json)
  {
    using JsonDocument jsonDocument = JsonDocument.Parse(json);
    return [.. jsonDocument.RootElement.EnumerateObject().Select(static property => property.Name)];
  }

  private static GetXaiApiKeyStatus.Response Read(string json) =>
    JsonSerializer.Deserialize<GetXaiApiKeyStatus.Response>(json, ContractSerializationDefaults.JsonSerializerOptions)
    ?? throw new InvalidOperationException("XAI API key status deserialized to null.");

  private static async Task<string> CreateDatabaseAsync(string adminConnectionString)
  {
    string databaseName = "xai_" + Guid.NewGuid().ToString("N");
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
