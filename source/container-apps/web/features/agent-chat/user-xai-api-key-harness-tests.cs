#region Purpose
// Shared fakes and the harness for the per-user xAI API key runfile: in-memory secret store, scripted probe, and log capture.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats
{

  using Microsoft.Extensions.FileProviders;
  using Microsoft.Extensions.Hosting;
  using Microsoft.Extensions.Logging;
  using Microsoft.Extensions.Options;
  using OneOf;
  using Shouldly;
  using TimeWarp.Architecture.Abstractions;
  using TimeWarp.Architecture.Features.AgentChats.Application;
  using TimeWarp.Architecture.Secrets;
  using TimeWarp.Foundation.Types;
  using TimeWarp.Identity;

  internal sealed class XaiKeyTestHarness
  {
    private XaiKeyTestHarness(
      UserXaiApiKey userXaiApiKey,
      XaiApiKeyResolver xaiApiKeyResolver,
      XaiKeyTestStore xaiKeyTestStore,
      XaiKeyTestLogger<UserXaiApiKey> xaiKeyTestLogger,
      InMemorySiteSettingsStore inMemorySiteSettingsStore,
      XaiKeyTestProbe xaiKeyTestProbe)
    {
      UserXaiApiKey = userXaiApiKey;
      XaiApiKeyResolver = xaiApiKeyResolver;
      XaiKeyTestStore = xaiKeyTestStore;
      XaiKeyTestLogger = xaiKeyTestLogger;
      InMemorySiteSettingsStore = inMemorySiteSettingsStore;
      XaiKeyTestProbe = xaiKeyTestProbe;
    }

    public UserXaiApiKey UserXaiApiKey { get; }

    public XaiApiKeyResolver XaiApiKeyResolver { get; }

    public XaiKeyTestStore XaiKeyTestStore { get; }

    public XaiKeyTestLogger<UserXaiApiKey> XaiKeyTestLogger { get; }

    public XaiKeyTestProbe XaiKeyTestProbe { get; }

    private InMemorySiteSettingsStore InMemorySiteSettingsStore { get; }

    public static readonly PrincipalId UserAPrincipalId = PrincipalId.From(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));

    public static async Task<XaiKeyTestHarness> OpenAsync(PrincipalId? principalId, string? hostKey, XaiByokMode xaiByokMode)
    {
      XaiKeyTestStore xaiKeyTestStore = new();
      XaiKeyTestProbe xaiKeyTestProbe = new();
      XaiKeyTestLogger<UserXaiApiKey> xaiKeyTestLogger = new();
      XaiKeyTestMonitor xaiKeyTestMonitor = new(new XaiChatOptions { ApiKey = hostKey });
      XaiKeyTestHostEnvironment xaiKeyTestHostEnvironment = new("Production");
      InMemorySiteSettingsStore inMemorySiteSettingsStore = new();
      await inMemorySiteSettingsStore.AddAsync(SiteSettings.Create(xaiByokMode: xaiByokMode));
      UserXaiApiKey userXaiApiKey = new(xaiKeyTestStore, xaiKeyTestProbe, xaiKeyTestMonitor, xaiKeyTestHostEnvironment, xaiKeyTestLogger, inMemorySiteSettingsStore);
      XaiKeyTestLogger<SiteXaiApiKey> siteXaiKeyTestLogger = new();
      SiteXaiApiKey siteXaiApiKey = new(xaiKeyTestStore, xaiKeyTestMonitor, xaiKeyTestHostEnvironment, siteXaiKeyTestLogger);
      XaiKeyTestPrincipal? xaiKeyTestPrincipal = principalId is { } currentPrincipalId
        ? new XaiKeyTestPrincipal(currentPrincipalId)
        : null;
      XaiApiKeyResolver xaiApiKeyResolver = new(xaiKeyTestMonitor, userXaiApiKey, siteXaiApiKey, inMemorySiteSettingsStore, xaiKeyTestPrincipal);
      return new XaiKeyTestHarness(userXaiApiKey, xaiApiKeyResolver, xaiKeyTestStore, xaiKeyTestLogger, inMemorySiteSettingsStore, xaiKeyTestProbe);
    }

    public Task<ProtectedSecretWrite> StoreUserAsync(PrincipalId principalId, string apiKey) =>
      XaiKeyTestStore.SetAsync(
        UserXaiApiKeyNames.NameFor(principalId),
        UserXaiApiKeyNames.PurposeFor(principalId),
        apiKey,
        principalId,
        DateTimeOffset.UnixEpoch,
        CancellationToken.None);

    public Task<ProtectedSecretWrite> StoreSiteAsync(string apiKey) =>
      XaiKeyTestStore.SetAsync(
        SiteXaiApiKeyNames.Name,
        SiteXaiApiKeyNames.Purpose,
        apiKey,
        UserAPrincipalId,
        DateTimeOffset.UnixEpoch,
        CancellationToken.None);

    public async Task SetModeAsync(XaiByokMode xaiByokMode)
    {
      SiteSettings? currentSiteSettings = await InMemorySiteSettingsStore.GetAsync();
      currentSiteSettings.ShouldNotBeNull();
      currentSiteSettings.SetXaiByokMode(xaiByokMode);
      await InMemorySiteSettingsStore.UpdateAsync(currentSiteSettings);
    }
  }

  internal sealed class XaiKeyTestProbe : IXaiApiKeyProbe
  {
    public SharedProblemDetails? SharedProblemDetails { get; set; }

    public Task<OneOf<bool, SharedProblemDetails>> ValidateAsync(
      string apiKey,
      CancellationToken cancellationToken)
    {
      _ = apiKey;
      cancellationToken.ThrowIfCancellationRequested();
      if (SharedProblemDetails is not null)
      {
        return Task.FromResult<OneOf<bool, SharedProblemDetails>>(SharedProblemDetails);
      }

      return Task.FromResult<OneOf<bool, SharedProblemDetails>>(true);
    }
  }

  internal sealed class XaiKeyTestPrincipal(PrincipalId principalId) : ICurrentPrincipalAccessor
  {
    public Task<PrincipalId?> GetCurrentPrincipalIdAsync(CancellationToken cancellationToken) =>
      Task.FromResult<PrincipalId?>(principalId);
  }

  internal sealed class XaiKeyTestMonitor : IOptionsMonitor<XaiChatOptions>
  {
    public XaiKeyTestMonitor(XaiChatOptions valueXaiChatOptions)
    {
      CurrentValue = valueXaiChatOptions;
    }

    public XaiChatOptions CurrentValue { get; }

    public XaiChatOptions Get(string? name) => CurrentValue;

    public IDisposable OnChange(Action<XaiChatOptions, string?> listener) => new Noop();

    private sealed class Noop : IDisposable
    {
      public void Dispose()
      {
      }
    }
  }

  internal sealed class XaiKeyTestHostEnvironment : IHostEnvironment
  {
    public XaiKeyTestHostEnvironment(string environmentName)
    {
      EnvironmentName = environmentName;
    }

    public string EnvironmentName { get; set; }

    public string ApplicationName { get; set; } = "tests";

    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
  }

  internal sealed class XaiKeyTestLogger<T> : ILogger<T>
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

  internal sealed class XaiKeyTestStore : IProtectedSecretStore
  {
    private readonly Dictionary<string, (string Plaintext, ProtectedSecretRecord Record)> Rows = [];

    public bool StorageAvailable => true;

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
      PrincipalId setByPrincipalId,
      DateTimeOffset setAt,
      CancellationToken cancellationToken)
    {
      cancellationToken.ThrowIfCancellationRequested();
      bool inserted = !Rows.ContainsKey(name);
      Rows[name] = (plaintext, new ProtectedSecretRecord(
        name,
        purpose,
        ProtectedSecretSuffix.From(plaintext),
        setAt,
        setByPrincipalId));
      return Task.FromResult(inserted ? ProtectedSecretWrite.Inserted : ProtectedSecretWrite.Replaced);
    }

    public Task<string?> UnprotectAsync(string name, string purpose, CancellationToken cancellationToken)
    {
      cancellationToken.ThrowIfCancellationRequested();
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
