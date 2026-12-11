#region Purpose
// Resolves the site xAI API key and applies admin set, replace, and clear.
#endregion

#region Design
// Host configuration wins and is not written to the store. Otherwise the protected-secret row is
// the key Ask uses. Resolve reads it on every call so a change applies without a restart. A store
// failure (missing table, database down) returns null from resolve, and 503 from status, set, and
// clear. The log names the exception type, never the key. Configured is a trial unprotect: a row
// that cannot be read is NeedsReplacement, not configured. Audit lines name the action (set,
// replace, clear) and the principal id. Set and replace come from the store's write result, so a
// concurrent first insert is audited as replace. They do not include the key or the suffix. The
// plaintext is trimmed before protect. A clear of an empty store still audits, because an admin
// did clear it.
// StorageAvailable: False when this host cannot store a secret that survives a restart.
// GetStatusAsync: Status for Admin → AI. A trial unprotect decides Configured. The plaintext is not
// returned. 503 when the store throws.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public interface ISiteChatTarget
{
  bool StorageAvailable { get; }

  Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> GetStatusAsync(CancellationToken cancellationToken);

  Task<string?> ResolveApiKeyAsync(CancellationToken cancellationToken);

  Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> SetAsync(
    string apiKey,
    PrincipalId setByPrincipalId,
    CancellationToken cancellationToken);

  Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> ClearAsync(
    PrincipalId setByPrincipalId,
    CancellationToken cancellationToken);
}

public sealed record SiteChatTargetStatus(
  bool ManagedByHost,
  bool Configured,
  bool StorageAvailable,
  bool CanChange,
  bool NeedsReplacement,
  string? Suffix,
  DateTimeOffset? SetAt,
  PrincipalId? SetByPrincipalId);

public sealed class SiteChatTarget : ISiteChatTarget
{
  private static readonly Action<ILogger, string, PrincipalId, Exception?> LogChanged =
    LoggerMessage.Define<string, PrincipalId>
    (
      LogLevel.Information,
      new EventId(1, nameof(LogChanged)),
      "Site xAI API key {Action} by {PrincipalId}"
    );

  private static readonly Action<ILogger, string, Exception?> LogStorageFailed =
    LoggerMessage.Define<string>
    (
      LogLevel.Warning,
      new EventId(2, nameof(LogStorageFailed)),
      "Site xAI API key storage failed ({ExceptionType})"
    );

  private readonly IProtectedSecretStore ProtectedSecretStore;
  private readonly IOptionsMonitor<AiChatOptions> OptionsOptionsMonitor;
  private readonly IHostEnvironment HostEnvironment;
  private readonly ILogger<SiteChatTarget> Logger;

  public SiteChatTarget(
    IProtectedSecretStore protectedSecretStore,
    IOptionsMonitor<AiChatOptions> optionsMonitor,
    IHostEnvironment hostEnvironment,
    ILogger<SiteChatTarget> logger)
  {
    ProtectedSecretStore = protectedSecretStore ?? throw new ArgumentNullException(nameof(protectedSecretStore));
    OptionsOptionsMonitor = optionsMonitor ?? throw new ArgumentNullException(nameof(optionsMonitor));
    HostEnvironment = hostEnvironment ?? throw new ArgumentNullException(nameof(hostEnvironment));
    Logger = logger ?? throw new ArgumentNullException(nameof(logger));
  }

  public bool StorageAvailable => ProtectedSecretStore.StorageAvailable;

  public async Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> GetStatusAsync(CancellationToken cancellationToken)
  {
    bool host = HostKeyIsSet();
    if (host || !ProtectedSecretStore.StorageAvailable)
    {
      return IdleStatus(host);
    }

    try
    {
      ProtectedSecretRecord? rowProtectedSecretRecord = await ProtectedSecretStore.FindAsync(SiteChatTargetNames.Name, cancellationToken)
        .ConfigureAwait(false);
      string? plain = rowProtectedSecretRecord is null
        ? null
        : await ProtectedSecretStore.UnprotectAsync(SiteChatTargetNames.Name, SiteChatTargetNames.Purpose, cancellationToken)
          .ConfigureAwait(false);
      bool readable = rowProtectedSecretRecord is not null && !string.IsNullOrWhiteSpace(plain);
      return new SiteChatTargetStatus(
        ManagedByHost: false,
        Configured: readable,
        StorageAvailable: true,
        CanChange: true,
        NeedsReplacement: rowProtectedSecretRecord is not null && !readable,
        Suffix: rowProtectedSecretRecord?.Suffix,
        SetAt: rowProtectedSecretRecord?.SetAt,
        SetByPrincipalId: rowProtectedSecretRecord?.SetByPrincipalId);
    }
    catch (Exception exception) when (IsStorageFailure(exception))
    {
      LogStorageFailed(Logger, exception.GetType().Name, exception);
      return ChatTargetProblems.StorageFailed();
    }
  }

  public async Task<string?> ResolveApiKeyAsync(CancellationToken cancellationToken)
  {
    string? host = OptionsOptionsMonitor.CurrentValue.ApiKey;
    if (!string.IsNullOrWhiteSpace(host))
    {
      return host;
    }

    if (!ProtectedSecretStore.StorageAvailable)
    {
      return null;
    }

    try
    {
      return await ProtectedSecretStore.UnprotectAsync(SiteChatTargetNames.Name, SiteChatTargetNames.Purpose, cancellationToken)
        .ConfigureAwait(false);
    }
    catch (Exception exception) when (IsStorageFailure(exception))
    {
      LogStorageFailed(Logger, exception.GetType().Name, exception);
      return null;
    }
  }

  public async Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> SetAsync(
    string apiKey,
    PrincipalId setByPrincipalId,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(apiKey);
    if (HostKeyIsSet())
    {
      return ChatTargetProblems.HostManaged();
    }

    if (!ProtectedSecretStore.StorageAvailable)
    {
      return ChatTargetProblems.StorageUnavailable(HostEnvironment.IsDevelopment());
    }

    if (!SiteChatTargetNames.IsAcceptable(apiKey))
    {
      return ChatTargetProblems.Rejected();
    }

    string trimmed = apiKey.Trim();
    ProtectedSecretWrite protectedSecretWrite;
    try
    {
      protectedSecretWrite = await ProtectedSecretStore.SetAsync(
        SiteChatTargetNames.Name,
        SiteChatTargetNames.Purpose,
        trimmed,
        setByPrincipalId,
        DateTimeOffset.UtcNow,
        cancellationToken).ConfigureAwait(false);
    }
    catch (Exception exception) when (IsStorageFailure(exception))
    {
      LogStorageFailed(Logger, exception.GetType().Name, exception);
      return ChatTargetProblems.StorageFailed();
    }

    LogChanged(Logger, protectedSecretWrite == ProtectedSecretWrite.Inserted ? "set" : "replace", setByPrincipalId, null);
    return await GetStatusAsync(cancellationToken).ConfigureAwait(false);
  }

  public async Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> ClearAsync(
    PrincipalId setByPrincipalId,
    CancellationToken cancellationToken)
  {
    if (HostKeyIsSet())
    {
      return ChatTargetProblems.HostManaged();
    }

    if (!ProtectedSecretStore.StorageAvailable)
    {
      return ChatTargetProblems.StorageUnavailable(HostEnvironment.IsDevelopment());
    }

    try
    {
      _ = await ProtectedSecretStore.ClearAsync(SiteChatTargetNames.Name, cancellationToken).ConfigureAwait(false);
    }
    catch (Exception exception) when (IsStorageFailure(exception))
    {
      LogStorageFailed(Logger, exception.GetType().Name, exception);
      return ChatTargetProblems.StorageFailed();
    }

    LogChanged(Logger, "clear", setByPrincipalId, null);
    return await GetStatusAsync(cancellationToken).ConfigureAwait(false);
  }

  private SiteChatTargetStatus IdleStatus(bool host) =>
    new(
      ManagedByHost: host,
      Configured: host,
      StorageAvailable: ProtectedSecretStore.StorageAvailable,
      CanChange: ProtectedSecretStore.StorageAvailable && !host,
      NeedsReplacement: false,
      Suffix: null,
      SetAt: null,
      SetByPrincipalId: null);

  private bool HostKeyIsSet() => !string.IsNullOrWhiteSpace(OptionsOptionsMonitor.CurrentValue.ApiKey);

  private static bool IsStorageFailure(Exception exception)
  {
    for (Exception? currentException = exception; currentException is not null; currentException = currentException.InnerException)
    {
      if (currentException is OperationCanceledException)
      {
        return false;
      }

      if (currentException is TimeoutException or IOException)
      {
        return true;
      }

      string text = currentException.GetType().FullName + " " + currentException.Message;
      if (text.Contains("42P01", StringComparison.Ordinal)
        || text.Contains("Npgsql", StringComparison.Ordinal)
        || text.Contains("DbUpdateException", StringComparison.Ordinal)
        || text.Contains("DbException", StringComparison.Ordinal))
      {
        return true;
      }
    }

    return false;
  }
}
