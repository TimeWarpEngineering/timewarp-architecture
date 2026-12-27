#region Purpose
// Shared builders and test doubles for the chat upstream test classes: service provider factory,
// turn builders, a switching principal, capturing / tracking chat client factories and an in-memory secret store.
#endregion

namespace AiChatUpstream_;

using static TimeWarp.Architecture.Features.AgentChats.CompleteAgentChat;

internal static class AiChatUpstreamFixture
{
  public static Turn SiteMapCall() => new()
  {
    Role = "assistant",
    ToolCalls = [new ToolCall { Name = "site_map", CallId = "call-site-map", ArgumentsJson = "{}" }]
  };

  public static Turn SiteMapResult() => new()
  {
    Role = "tool",
    ToolCallId = "call-site-map",
    ToolResult = """
      {"destinations":[
        {"title":"Counter","url":"/Counter","group":"","icon":"x","description":"Count things."},
        {"title":"Settings","url":"/Settings","group":"","icon":"x","description":"Manage passkeys and linked accounts."}
      ]}
      """
  };

  public static Command UserTurn(string text, params string[] toolNames) => new()
  {
    Messages = [new Turn { Role = "user", Text = text }],
    Tools = toolNames
      .Select(name => new ToolDefinition { Name = name, ParametersJson = """{"type":"object","properties":{}}""" })
      .ToList()
  };

  public static Task StoreUserKeyAsync(MemoryProtectedSecretStore memoryProtectedSecretStore, PrincipalId principalId, string apiKey) =>
    StoreUserTargetAsync(memoryProtectedSecretStore, principalId, new ChatTarget(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, apiKey));

  public static async Task StoreUserTargetAsync(MemoryProtectedSecretStore memoryProtectedSecretStore, PrincipalId principalId, ChatTarget chatTarget) =>
    await memoryProtectedSecretStore.SetAsync(
      UserChatTargetNames.NameFor(principalId),
      UserChatTargetNames.PurposeFor(principalId),
      chatTarget.ToPayload(),
      chatTarget.Suffix,
      principalId,
      DateTimeOffset.UnixEpoch,
      CancellationToken.None);

  public static async Task StoreSiteTargetAsync(MemoryProtectedSecretStore memoryProtectedSecretStore, ChatTarget chatTarget) =>
    await memoryProtectedSecretStore.SetAsync(
      SiteChatTargetNames.Name,
      SiteChatTargetNames.Purpose,
      chatTarget.ToPayload(),
      chatTarget.Suffix,
      PrincipalId.From(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")),
      DateTimeOffset.UnixEpoch,
      CancellationToken.None);

  public static async Task<TimeWarp.Architecture.Features.AgentChats.GetAgentChatConfiguration.Response> Configuration(
    ServiceProvider serviceProvider,
    ICurrentPrincipalAccessor currentPrincipalAccessor)
  {
    OneOf<TimeWarp.Architecture.Features.AgentChats.GetAgentChatConfiguration.Response, SharedProblemDetails> result = await ConfigurationResult(serviceProvider, currentPrincipalAccessor, admin: true);
    result.IsT0.ShouldBeTrue();
    return result.AsT0;
  }

  public static async Task<OneOf<TimeWarp.Architecture.Features.AgentChats.GetAgentChatConfiguration.Response, SharedProblemDetails>> ConfigurationResult(
    ServiceProvider serviceProvider,
    ICurrentPrincipalAccessor currentPrincipalAccessor,
    bool admin)
  {
    PrincipalId? principalId = await currentPrincipalAccessor.GetCurrentPrincipalIdAsync(CancellationToken.None);
    TimeWarp.Architecture.Authorization.HumanPermissionGrants humanPermissionGrants = new();
    if (admin && principalId is { } adminPrincipalId)
    {
      humanPermissionGrants.Grant(adminPrincipalId, PermissionIds.SettingsWrite);
    }

    TimeWarp.Architecture.Features.AgentChats.Application.GetAgentChatConfiguration.Handler handler = new(
      currentPrincipalAccessor,
      serviceProvider.GetRequiredService<IAgentChatUpstream>(),
      serviceProvider.GetRequiredService<IOptions<AiChatOptions>>(),
      serviceProvider.GetRequiredService<IHostEnvironment>(),
      serviceProvider.GetRequiredService<ISiteChatTarget>(),
      serviceProvider.GetService<ISiteSettingsStore>() ?? new InMemorySiteSettingsStore(),
      TimeWarp.Architecture.Authorization.CallerPermissionCheckFactory.Create(
        currentPrincipalAccessor,
        humanPermissionGrants,
        TimeWarp.Architecture.Authorization.NoHeldAgentScopes.SharedNoHeldAgentScopes));
    return await handler.Handle(
        new TimeWarp.Architecture.Features.AgentChats.GetAgentChatConfiguration.Query(),
        CancellationToken.None);
  }

  public static Command UserTurn() => new()
  {
    Messages = [new Turn { Role = "user", Text = "What is on this page?" }]
  };

  public static AiChatOptions CompleteHostOptions(bool enableSensitiveTelemetry = false) =>
    new()
    {
      ApiKey = "xai-test-key",
      Endpoint = AiChatDefaults.DefaultEndpoint,
      Model = AiChatDefaults.DefaultModel,
      EnableSensitiveTelemetry = enableSensitiveTelemetry
    };

  public static ServiceProvider Build(
    string environmentName,
    bool useFake,
    string? apiKey,
    IProtectedSecretStore? protectedSecretStore = null,
    IAiChatClientFactory? aiChatClientFactory = null,
    ISiteSettingsStore? siteSettingsStore = null,
    ICurrentPrincipalAccessor? currentPrincipalAccessor = null)
  {
    Dictionary<string, string?> values = new()
    {
      ["AI:UseFakeUpstream"] = useFake ? "true" : "false"
    };
    if (apiKey is not null)
    {
      values["AI:ApiKey"] = apiKey;
      values["AI:Endpoint"] = AiChatDefaults.DefaultEndpoint;
      values["AI:Model"] = AiChatDefaults.DefaultModel;
    }

    IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    ServiceCollection serviceCollection = new();
    serviceCollection.AddLogging();
    serviceCollection.AddSingleton<IHostEnvironment>(new NamedEnvironment(environmentName));
    if (protectedSecretStore is not null)
    {
      serviceCollection.AddSingleton(protectedSecretStore);
    }

    if (aiChatClientFactory is not null)
    {
      serviceCollection.AddSingleton(aiChatClientFactory);
    }

    if (siteSettingsStore is not null)
    {
      serviceCollection.AddSingleton(siteSettingsStore);
    }

    if (currentPrincipalAccessor is not null)
    {
      serviceCollection.AddSingleton(currentPrincipalAccessor);
    }

    AiChatRegistration.ConfigureServices(serviceCollection, configuration);
    return serviceCollection.BuildServiceProvider();
  }

  internal sealed class SwitchingPrincipal : ICurrentPrincipalAccessor
  {
    public PrincipalId? PrincipalId { get; set; }

    public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
      Task.FromResult(PrincipalId);
  }

  internal sealed class CapturingChatClientFactory : IAiChatClientFactory
  {
    public List<string> Keys { get; } = [];

    public List<(string Endpoint, string Model)> Targets { get; } = [];

    public IChatClient Create(
      string apiKey,
      string endpoint,
      string model,
      bool enableSensitiveTelemetry,
      ChatTargetOrigin chatTargetOrigin)
    {
      _ = enableSensitiveTelemetry;
      _ = chatTargetOrigin;
      Targets.Add((endpoint, model));
      return new StubChatClient(apiKey, Keys);
    }
  }

  internal sealed class StubChatClient : IChatClient
  {
    private readonly string ApiKey;
    private readonly List<string> Keys;

    public StubChatClient(string apiKey, List<string> keys)
    {
      ApiKey = apiKey;
      Keys = keys;
    }

    public Task<ChatResponse> GetResponseAsync(
      IEnumerable<ChatMessage> messages,
      ChatOptions? options = null,
      CancellationToken cancellationToken = default)
    {
      _ = messages;
      _ = options;
      _ = cancellationToken;
      Keys.Add(ApiKey);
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

  internal sealed class TrackingChatClientFactory : IAiChatClientFactory
  {
    private readonly List<TrackingChatClient> Clients = [];

    public int Created => Clients.Count;

    public int Live => Clients.Count(trackingChatClient => !trackingChatClient.Disposed);

    public IChatClient Create(
      string apiKey,
      string endpoint,
      string model,
      bool enableSensitiveTelemetry,
      ChatTargetOrigin chatTargetOrigin)
    {
      _ = apiKey;
      _ = endpoint;
      _ = model;
      _ = enableSensitiveTelemetry;
      _ = chatTargetOrigin;
      TrackingChatClient trackingChatClient = new();
      Clients.Add(trackingChatClient);
      return trackingChatClient;
    }
  }

  internal sealed class TrackingChatClient : IChatClient
  {
    public bool Disposed { get; private set; }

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

    public void Dispose() => Disposed = true;
  }

  internal sealed class MemoryProtectedSecretStore : IProtectedSecretStore
  {
    private readonly Dictionary<string, (string Plaintext, ProtectedSecretRecord Record)> Rows = [];

    public bool StorageAvailable => true;

    public string? FailingName { get; set; }

    public int UnprotectCalls { get; private set; }

    public Task<ProtectedSecretRecord?> FindAsync(string name, CancellationToken cancellationToken)
    {
      cancellationToken.ThrowIfCancellationRequested();
      return Task.FromResult(Rows.TryGetValue(name, out (string Plaintext, ProtectedSecretRecord Record) row)
        ? row.Record
        : null);
    }

    public Task<ProtectedSecretWrite> SetAsync(
      string name,
      string purpose,
      string plaintext,
      string suffix,
      PrincipalId setByPrincipalId,
      DateTimeOffset setAt,
      CancellationToken cancellationToken)
    {
      cancellationToken.ThrowIfCancellationRequested();
      bool inserted = !Rows.ContainsKey(name);
      Rows[name] = (plaintext, new ProtectedSecretRecord(
        name,
        purpose,
        suffix,
        setAt,
        setByPrincipalId));
      return Task.FromResult(inserted ? ProtectedSecretWrite.Inserted : ProtectedSecretWrite.Replaced);
    }

    public Task<string?> UnprotectAsync(string name, string purpose, CancellationToken cancellationToken)
    {
      cancellationToken.ThrowIfCancellationRequested();
      UnprotectCalls++;
      if (name == FailingName)
      {
        throw new TimeoutException();
      }

      if (!Rows.TryGetValue(name, out (string Plaintext, ProtectedSecretRecord Record) row)
        || !string.Equals(row.Record.Purpose, purpose, StringComparison.Ordinal))
      {
        return Task.FromResult<string?>(null);
      }

      return Task.FromResult<string?>(row.Plaintext);
    }

    public Task<bool> ClearAsync(string name, CancellationToken cancellationToken)
    {
      cancellationToken.ThrowIfCancellationRequested();
      return Task.FromResult(Rows.Remove(name));
    }
  }

  internal sealed class NamedEnvironment : IHostEnvironment
  {
    public NamedEnvironment(string environmentName)
    {
      EnvironmentName = environmentName;
    }

    public string EnvironmentName { get; set; }

    public string ApplicationName { get; set; } = "tests";

    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
  }
}
