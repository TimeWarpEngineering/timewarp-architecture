#region Purpose
// Shared fakes and the harness for the per-user chat target runfile: in-memory secret store, scripted probe, and log capture.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats
{
  using static Shouldly.ShouldBeNullExtensions;
  using AiByokMode = TimeWarp.Identity.AiByokMode;
  using ChatTarget = TimeWarp.Architecture.Features.AgentChats.Application.ChatTarget;
  using ChatTargetResolver = TimeWarp.Architecture.Features.AgentChats.Application.ChatTargetResolver;
  using EventId = Microsoft.Extensions.Logging.EventId;
  using IChatTargetProbe = TimeWarp.Architecture.Features.AgentChats.Application.IChatTargetProbe;
  using ICurrentPrincipalAccessor = TimeWarp.Architecture.Abstractions.ICurrentPrincipalAccessor;
  using IFileProvider = Microsoft.Extensions.FileProviders.IFileProvider;
  using IHostEnvironment = Microsoft.Extensions.Hosting.IHostEnvironment;
  using InMemorySiteSettingsStore = TimeWarp.Identity.InMemorySiteSettingsStore;
  using IProtectedSecretStore = TimeWarp.Architecture.Secrets.IProtectedSecretStore;
  using LogLevel = Microsoft.Extensions.Logging.LogLevel;
  using NullFileProvider = Microsoft.Extensions.FileProviders.NullFileProvider;
  using PrincipalId = TimeWarp.Identity.PrincipalId;
  using ProtectedSecretRecord = TimeWarp.Architecture.Secrets.ProtectedSecretRecord;
  using ProtectedSecretWrite = TimeWarp.Architecture.Secrets.ProtectedSecretWrite;
  using SharedProblemDetails = TimeWarp.Foundation.Types.SharedProblemDetails;
  using SiteChatTarget = TimeWarp.Architecture.Features.AgentChats.Application.SiteChatTarget;
  using SiteSettings = TimeWarp.Identity.SiteSettings;
  using UserChatTarget = TimeWarp.Architecture.Features.AgentChats.Application.UserChatTarget;

  internal sealed class ChatTargetTestHarness
  {
    private ChatTargetTestHarness(
      UserChatTarget userChatTarget,
      ChatTargetResolver chatTargetResolver,
      ChatTargetTestStore chatTargetTestStore,
      ChatTargetTestLogger<UserChatTarget> chatTargetTestLogger,
      InMemorySiteSettingsStore inMemorySiteSettingsStore,
      ChatTargetTestProbe chatTargetTestProbe)
    {
      UserChatTarget = userChatTarget;
      ChatTargetResolver = chatTargetResolver;
      ChatTargetTestStore = chatTargetTestStore;
      ChatTargetTestLogger = chatTargetTestLogger;
      InMemorySiteSettingsStore = inMemorySiteSettingsStore;
      ChatTargetTestProbe = chatTargetTestProbe;
    }

    public UserChatTarget UserChatTarget { get; }

    public ChatTargetResolver ChatTargetResolver { get; }

    public ChatTargetTestStore ChatTargetTestStore { get; }

    public ChatTargetTestLogger<UserChatTarget> ChatTargetTestLogger { get; }

    public ChatTargetTestProbe ChatTargetTestProbe { get; }

    private InMemorySiteSettingsStore InMemorySiteSettingsStore { get; }

    public static readonly PrincipalId UserAPrincipalId = PrincipalId.From(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));

    public static AiChatOptions HostOptions(string? apiKey, string? endpoint = null, string? model = null)
    {
      if (string.IsNullOrWhiteSpace(apiKey))
      {
        return new AiChatOptions { ApiKey = apiKey };
      }

      return new AiChatOptions
      {
        ApiKey = apiKey,
        Endpoint = endpoint ?? AiChatDefaults.DefaultEndpoint,
        Model = model ?? AiChatDefaults.DefaultModel
      };
    }

    public static async Task<ChatTargetTestHarness> OpenAsync(PrincipalId? principalId, string? hostKey, AiByokMode aiByokMode)
    {
      ChatTargetTestStore chatTargetTestStore = new();
      ChatTargetTestProbe chatTargetTestProbe = new();
      ChatTargetTestLogger<UserChatTarget> chatTargetTestLogger = new();
      ChatTargetTestMonitor chatTargetTestMonitor = new(HostOptions(hostKey));
      ChatTargetTestHostEnvironment chatTargetTestHostEnvironment = new("Production");
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(aiByokMode: aiByokMode));
      UserChatTarget userChatTarget = new(chatTargetTestStore, chatTargetTestProbe, chatTargetTestMonitor, chatTargetTestHostEnvironment, chatTargetTestLogger, inMemorySiteSettingsStore);
      ChatTargetTestLogger<SiteChatTarget> siteChatTargetTestLogger = new();
      SiteChatTarget siteChatTarget = new(chatTargetTestStore, chatTargetTestProbe, chatTargetTestMonitor, chatTargetTestHostEnvironment, siteChatTargetTestLogger);
      ChatTargetTestPrincipal? chatTargetTestPrincipal = principalId is { } currentPrincipalId
        ? new ChatTargetTestPrincipal(currentPrincipalId)
        : null;
      ChatTargetResolver chatTargetResolver = new(chatTargetTestMonitor, userChatTarget, siteChatTarget, inMemorySiteSettingsStore, chatTargetTestPrincipal);
      return new ChatTargetTestHarness(userChatTarget, chatTargetResolver, chatTargetTestStore, chatTargetTestLogger, inMemorySiteSettingsStore, chatTargetTestProbe);
    }

    public Task<ProtectedSecretWrite> StoreUserAsync(PrincipalId principalId, string apiKey) =>
      StoreUserAsync(principalId, new ChatTarget(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, apiKey));

    public Task<ProtectedSecretWrite> StoreUserAsync(PrincipalId principalId, ChatTarget chatTarget) =>
      ChatTargetTestStore.SetAsync(
        UserChatTargetNames.NameFor(principalId),
        UserChatTargetNames.PurposeFor(principalId),
        chatTarget.ToPayload(),
        chatTarget.Suffix,
        principalId,
        DateTimeOffset.UnixEpoch,
        CancellationToken.None);

    public Task<ProtectedSecretWrite> StoreSiteAsync(string apiKey) =>
      StoreSiteAsync(new ChatTarget(AiChatDefaults.DefaultEndpoint, AiChatDefaults.DefaultModel, apiKey));

    public Task<ProtectedSecretWrite> StoreSiteAsync(ChatTarget chatTarget) =>
      ChatTargetTestStore.SetAsync(
        SiteChatTargetNames.Name,
        SiteChatTargetNames.Purpose,
        chatTarget.ToPayload(),
        chatTarget.Suffix,
        UserAPrincipalId,
        DateTimeOffset.UnixEpoch,
        CancellationToken.None);

    public async Task SetModeAsync(AiByokMode aiByokMode)
    {
      SiteSettings? currentSiteSettings = await InMemorySiteSettingsStore.GetAsync();
      currentSiteSettings.ShouldNotBeNull();
      currentSiteSettings.SetAiByokMode(aiByokMode);
      await InMemorySiteSettingsStore.UpdateAsync(currentSiteSettings);
    }
  }

  internal sealed class ChatTargetTestProbe : IChatTargetProbe
  {
    public SharedProblemDetails? SharedProblemDetails { get; set; }

    public List<string> Endpoints { get; } = [];

    public Task<OneOf.OneOf<bool, SharedProblemDetails>> ValidateAsync(
      string endpoint,
      string apiKey,
      CancellationToken cancellationToken)
    {
      _ = apiKey;
      cancellationToken.ThrowIfCancellationRequested();
      Endpoints.Add(endpoint);
      if (SharedProblemDetails is not null)
      {
        return Task.FromResult<OneOf.OneOf<bool, SharedProblemDetails>>(SharedProblemDetails);
      }

      return Task.FromResult<OneOf.OneOf<bool, SharedProblemDetails>>(true);
    }
  }

  internal sealed class ChatTargetTestPrincipal(PrincipalId principalId) : ICurrentPrincipalAccessor
  {
    public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
      Task.FromResult<PrincipalId?>(principalId);
  }

  internal sealed class ChatTargetTestMonitor : Microsoft.Extensions.Options.IOptionsMonitor<AiChatOptions>
  {
    public ChatTargetTestMonitor(AiChatOptions valueAiChatOptions)
    {
      CurrentValue = valueAiChatOptions;
    }

    public AiChatOptions CurrentValue { get; }

    public AiChatOptions Get(string? name) => CurrentValue;

    public IDisposable OnChange(Action<AiChatOptions, string?> listener) => new Noop();

    private sealed class Noop : IDisposable
    {
      public void Dispose()
      {
      }
    }
  }

  internal sealed class ChatTargetTestHostEnvironment : IHostEnvironment
  {
    public ChatTargetTestHostEnvironment(string environmentName)
    {
      EnvironmentName = environmentName;
    }

    public string EnvironmentName { get; set; }

    public string ApplicationName { get; set; } = "tests";

    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
  }

  internal sealed class ChatTargetTestLogger<T> : Microsoft.Extensions.Logging.ILogger<T>
  {
    public List<string> Lines { get; } = [];

    public IDisposable BeginScope<TState>(TState state) where TState : notnull => new Noop();

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
      LogLevel logLevel,
      EventId eventId,
      TState state,
      Exception? exception,
      Func<TState, Exception?, string> formatter)
    {
      _ = logLevel;
      _ = eventId;
      _ = exception;
      Lines.Add(formatter(state, exception));
    }

    private sealed class Noop : IDisposable
    {
      public void Dispose()
      {
      }
    }
  }

  internal sealed class ChatTargetTestStore : IProtectedSecretStore
  {
    private readonly Dictionary<string, (string Plaintext, ProtectedSecretRecord Record)> Rows = [];

    public bool StorageAvailable => true;

    public string? FailingName { get; set; }

    public int SiteReads { get; private set; }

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
      if (name == FailingName)
      {
        throw new TimeoutException();
      }

      if (name == SiteChatTargetNames.Name)
      {
        SiteReads++;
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
}
