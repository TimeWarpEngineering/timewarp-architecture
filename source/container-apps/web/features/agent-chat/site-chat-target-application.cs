#region Purpose
// Resolves the site chat target and applies admin set, replace, and clear.
#endregion

#region Design
// Host configuration wins and is not written to the store. Otherwise the protected-secret row is
// the target Ask uses. The row's plaintext is ChatTarget JSON (endpoint, model, api key); resolve
// reads it on every call so a change applies without a restart. A store failure (missing table,
// database down) returns null from resolve, and 503 from status, set, and clear. The log names the
// exception type, never the key. Configured is a trial unprotect and parse: a row that cannot be
// read, or is not a ChatTarget payload, is NeedsReplacement, not configured, and its endpoint and
// model are not returned. Set validates all three fields, then asks IChatTargetProbe with the
// submitted endpoint and key, and stores nothing when either fails. Audit lines name the action
// (set, replace, clear) and the principal id. Set and replace come from the store's write result,
// so a concurrent first insert is audited as replace. They do not include the key, the suffix, or
// the endpoint. The suffix is the key's last four characters. A clear of an empty store still
// audits, because an admin did clear it.
// StorageAvailable: False when this host cannot store a secret that survives a restart.
// GetStatusAsync: Status for Admin → AI. A trial unprotect decides Configured. The plaintext is not
// returned. When the host target wins, Endpoint and Model are the host values (never the key).
// 503 when the store throws.
// ResolveAsync: The host target when AI:ApiKey is set, otherwise the stored site target, or null.
// ReadStoredAsync: The protected site row only. Model listing uses this so a host key is never
// sent to a chosen endpoint.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public interface ISiteChatTarget
{
  bool StorageAvailable { get; }

  Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> GetStatusAsync(CancellationToken cancellationToken);

  Task<ChatTarget?> ResolveAsync(CancellationToken cancellationToken);

  Task<ChatTarget?> ReadStoredAsync(CancellationToken cancellationToken);

  Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> SetAsync(
    string endpoint,
    string model,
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
  string? Endpoint,
  string? Model,
  DateTimeOffset? SetAt,
  PrincipalId? SetByPrincipalId);

public sealed class SiteChatTarget : ISiteChatTarget
{
  private static readonly Action<ILogger, string, PrincipalId, Exception?> LogChanged =
    LoggerMessage.Define<string, PrincipalId>
    (
      LogLevel.Information,
      new EventId(1, nameof(LogChanged)),
      "Site chat target {Action} by {PrincipalId}"
    );

  private static readonly Action<ILogger, string, Exception?> LogStorageFailed =
    LoggerMessage.Define<string>
    (
      LogLevel.Warning,
      new EventId(2, nameof(LogStorageFailed)),
      "Site chat target storage failed ({ExceptionType})"
    );

  private readonly IProtectedSecretStore ProtectedSecretStore;
  private readonly IChatTargetProbe ChatTargetProbe;
  private readonly IOptionsMonitor<AiChatOptions> OptionsOptionsMonitor;
  private readonly IHostEnvironment HostEnvironment;
  private readonly ILogger<SiteChatTarget> Logger;

  public SiteChatTarget(
    IProtectedSecretStore protectedSecretStore,
    IChatTargetProbe chatTargetProbe,
    IOptionsMonitor<AiChatOptions> optionsMonitor,
    IHostEnvironment hostEnvironment,
    ILogger<SiteChatTarget> logger)
  {
    ProtectedSecretStore = protectedSecretStore ?? throw new ArgumentNullException(nameof(protectedSecretStore));
    ChatTargetProbe = chatTargetProbe ?? throw new ArgumentNullException(nameof(chatTargetProbe));
    OptionsOptionsMonitor = optionsMonitor ?? throw new ArgumentNullException(nameof(optionsMonitor));
    HostEnvironment = hostEnvironment ?? throw new ArgumentNullException(nameof(hostEnvironment));
    Logger = logger ?? throw new ArgumentNullException(nameof(logger));
  }

  public bool StorageAvailable => ProtectedSecretStore.StorageAvailable;

  public async Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> GetStatusAsync(CancellationToken cancellationToken)
  {
    ChatTarget? hostChatTarget = HostChatTarget.From(OptionsOptionsMonitor.CurrentValue);
    if (hostChatTarget is not null || !ProtectedSecretStore.StorageAvailable)
    {
      return IdleStatus(hostChatTarget);
    }

    try
    {
      ProtectedSecretRecord? rowProtectedSecretRecord = await ProtectedSecretStore.FindAsync(SiteChatTargetNames.Name, cancellationToken)
        .ConfigureAwait(false);
      ChatTarget? storedChatTarget = rowProtectedSecretRecord is null
        ? null
        : ChatTarget.FromPayload(
          await ProtectedSecretStore.UnprotectAsync(SiteChatTargetNames.Name, SiteChatTargetNames.Purpose, cancellationToken)
            .ConfigureAwait(false));
      bool readable = rowProtectedSecretRecord is not null && storedChatTarget is not null;
      return new SiteChatTargetStatus(
        ManagedByHost: false,
        Configured: readable,
        StorageAvailable: true,
        CanChange: true,
        NeedsReplacement: rowProtectedSecretRecord is not null && !readable,
        Suffix: rowProtectedSecretRecord?.Suffix,
        Endpoint: storedChatTarget?.Endpoint,
        Model: storedChatTarget?.Model,
        SetAt: rowProtectedSecretRecord?.SetAt,
        SetByPrincipalId: rowProtectedSecretRecord?.SetByPrincipalId);
    }
    catch (Exception exception) when (IsStorageFailure(exception))
    {
      LogStorageFailed(Logger, exception.GetType().Name, exception);
      return ChatTargetProblems.StorageFailed();
    }
  }

  public async Task<ChatTarget?> ResolveAsync(CancellationToken cancellationToken)
  {
    if (HostChatTarget.From(OptionsOptionsMonitor.CurrentValue) is { } hostChatTarget)
    {
      return hostChatTarget;
    }

    return await ReadStoredAsync(cancellationToken).ConfigureAwait(false);
  }

  public async Task<ChatTarget?> ReadStoredAsync(CancellationToken cancellationToken)
  {
    if (!ProtectedSecretStore.StorageAvailable)
    {
      return null;
    }

    try
    {
      return ChatTarget.FromPayload(
        await ProtectedSecretStore.UnprotectAsync(SiteChatTargetNames.Name, SiteChatTargetNames.Purpose, cancellationToken)
          .ConfigureAwait(false));
    }
    catch (Exception exception) when (IsStorageFailure(exception))
    {
      LogStorageFailed(Logger, exception.GetType().Name, exception);
      return null;
    }
  }

  public async Task<OneOf<SiteChatTargetStatus, SharedProblemDetails>> SetAsync(
    string endpoint,
    string model,
    string apiKey,
    PrincipalId setByPrincipalId,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(endpoint);
    ArgumentNullException.ThrowIfNull(model);
    ArgumentNullException.ThrowIfNull(apiKey);
    if (HostKeyIsSet())
    {
      return ChatTargetProblems.HostManaged();
    }

    if (!ProtectedSecretStore.StorageAvailable)
    {
      return ChatTargetProblems.StorageUnavailable(HostEnvironment.IsDevelopment());
    }

    if (!ChatTargetFields.IsAcceptable(endpoint, model, apiKey))
    {
      return ChatTargetProblems.Rejected(endpoint, model, apiKey);
    }

    ChatTarget chatTarget = new(endpoint, model, apiKey);
    OneOf<bool, SharedProblemDetails> probed = await ChatTargetProbe
      .ValidateAsync(chatTarget.Endpoint, chatTarget.ApiKey, cancellationToken)
      .ConfigureAwait(false);
    if (probed.IsT1)
    {
      return probed.AsT1;
    }

    if (!probed.AsT0)
    {
      return UserChatTargetProblems.ProviderUnreachable();
    }

    ProtectedSecretWrite protectedSecretWrite;
    try
    {
      protectedSecretWrite = await ProtectedSecretStore.SetAsync(
        SiteChatTargetNames.Name,
        SiteChatTargetNames.Purpose,
        chatTarget.ToPayload(),
        chatTarget.Suffix,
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

  private SiteChatTargetStatus IdleStatus(ChatTarget? hostChatTarget) =>
    new(
      ManagedByHost: hostChatTarget is not null,
      Configured: hostChatTarget is not null,
      StorageAvailable: ProtectedSecretStore.StorageAvailable,
      CanChange: ProtectedSecretStore.StorageAvailable && hostChatTarget is null,
      NeedsReplacement: false,
      Suffix: null,
      Endpoint: hostChatTarget?.Endpoint,
      Model: hostChatTarget?.Model,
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
