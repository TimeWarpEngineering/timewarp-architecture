#region Purpose
// Stores one user's xAI API key and removes it when that principal is retired.
#endregion

#region Design
// The row name and Data Protection purpose both include the user id. Set trims, checks the
// length bound, refuses when the site mode is Off, then asks IChatTargetProbe. A probe problem
// is returned as-is and the row is left unchanged. Status loads the row for the suffix, which
// the store keeps as the last four characters, and unprotects to tell a readable key from one
// that needs replacement. The status value is the suffix, not the plaintext. Read unprotects
// with that user's purpose only. Delete removes the row and does not unprotect.
// Audit lines name the action and the user id. They do not include the key or the suffix.
// A store failure is 503 from status, set, and clear, and is logged as the exception type.
// The host key does not block a write: Ask ignores the row until the host key is cleared, and
// the status says so.
// GetStatusAsync: Status for Profile. The plaintext is not returned.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public interface IUserChatTarget
{
  Task<OneOf<UserChatTargetStatus, SharedProblemDetails>> GetStatusAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken);

  Task<OneOf<UserChatTargetStatus, SharedProblemDetails>> SetAsync(
    PrincipalId principalId,
    string apiKey,
    CancellationToken cancellationToken);

  Task<OneOf<UserChatTargetStatus, SharedProblemDetails>> ClearAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken);

  Task DeleteForPrincipalAsync(PrincipalId principalId, CancellationToken cancellationToken);

  Task<string?> ReadAsync(PrincipalId principalId, CancellationToken cancellationToken);
}

public sealed class UserChatTarget : IUserChatTarget
{
  private static readonly Action<ILogger, string, PrincipalId, Exception?> LogChanged =
    LoggerMessage.Define<string, PrincipalId>
    (
      LogLevel.Information,
      new EventId(1, nameof(LogChanged)),
      "User xAI API key {Action} for {PrincipalId}"
    );

  private static readonly Action<ILogger, string, Exception?> LogStorageFailed =
    LoggerMessage.Define<string>
    (
      LogLevel.Warning,
      new EventId(2, nameof(LogStorageFailed)),
      "User xAI API key storage failed ({ExceptionType})"
    );

  private readonly IProtectedSecretStore ProtectedSecretStore;
  private readonly IChatTargetProbe ChatTargetProbe;
  private readonly IOptionsMonitor<AiChatOptions> OptionsOptionsMonitor;
  private readonly ISiteSettingsStore? SiteSettingsStore;
  private readonly IHostEnvironment HostEnvironment;
  private readonly ILogger<UserChatTarget> Logger;

  public UserChatTarget(
    IProtectedSecretStore protectedSecretStore,
    IChatTargetProbe chatTargetProbe,
    IOptionsMonitor<AiChatOptions> optionsMonitor,
    IHostEnvironment hostEnvironment,
    ILogger<UserChatTarget> logger,
    ISiteSettingsStore? siteSettingsStore = null)
  {
    ProtectedSecretStore = protectedSecretStore ?? throw new ArgumentNullException(nameof(protectedSecretStore));
    ChatTargetProbe = chatTargetProbe ?? throw new ArgumentNullException(nameof(chatTargetProbe));
    OptionsOptionsMonitor = optionsMonitor ?? throw new ArgumentNullException(nameof(optionsMonitor));
    HostEnvironment = hostEnvironment ?? throw new ArgumentNullException(nameof(hostEnvironment));
    Logger = logger ?? throw new ArgumentNullException(nameof(logger));
    SiteSettingsStore = siteSettingsStore;
  }

  public async Task<OneOf<UserChatTargetStatus, SharedProblemDetails>> GetStatusAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken)
  {
    AiByokMode aiByokMode = await ReadModeAsync(cancellationToken).ConfigureAwait(false);
    bool host = HostKeyIsSet();
    if (aiByokMode == AiByokMode.Off)
    {
      return Hidden(aiByokMode, host);
    }

    if (!ProtectedSecretStore.StorageAvailable)
    {
      return new UserChatTargetStatus(
        visible: true,
        aiByokMode: aiByokMode,
        configured: false,
        needsReplacement: false,
        canChange: false,
        storageAvailable: false,
        supersededByHost: host,
        suffix: null);
    }

    try
    {
      ProtectedSecretRecord? rowProtectedSecretRecord = await ProtectedSecretStore.FindAsync(UserChatTargetNames.NameFor(principalId), cancellationToken)
        .ConfigureAwait(false);
      string? plain = rowProtectedSecretRecord is null
        ? null
        : await ReadAsync(principalId, cancellationToken).ConfigureAwait(false);
      bool readable = rowProtectedSecretRecord is not null && !string.IsNullOrWhiteSpace(plain);
      return new UserChatTargetStatus(
        visible: true,
        aiByokMode: aiByokMode,
        configured: readable,
        needsReplacement: rowProtectedSecretRecord is not null && !readable,
        canChange: true,
        storageAvailable: true,
        supersededByHost: host,
        suffix: rowProtectedSecretRecord?.Suffix);
    }
    catch (Exception exception) when (IsStorageFailure(exception))
    {
      LogStorageFailed(Logger, exception.GetType().Name, exception);
      return ChatTargetProblems.StorageFailed();
    }
  }

  public async Task<OneOf<UserChatTargetStatus, SharedProblemDetails>> SetAsync(
    PrincipalId principalId,
    string apiKey,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(apiKey);
    AiByokMode aiByokMode = await ReadModeAsync(cancellationToken).ConfigureAwait(false);
    if (aiByokMode == AiByokMode.Off)
    {
      return UserChatTargetProblems.ByokOff();
    }

    if (!ProtectedSecretStore.StorageAvailable)
    {
      return ChatTargetProblems.StorageUnavailable(HostEnvironment.IsDevelopment());
    }

    if (!SiteChatTargetNames.IsAcceptable(apiKey))
    {
      return UserChatTargetProblems.Rejected();
    }

    string trimmed = apiKey.Trim();
    OneOf<bool, SharedProblemDetails> probed = await ChatTargetProbe.ValidateAsync(trimmed, cancellationToken)
      .ConfigureAwait(false);
    if (probed.IsT1)
    {
      return probed.AsT1;
    }

    if (!probed.AsT0)
    {
      return UserChatTargetProblems.ProviderUnreachable();
    }

    try
    {
      ProtectedSecretWrite protectedSecretWrite = await ProtectedSecretStore.SetAsync(
        UserChatTargetNames.NameFor(principalId),
        UserChatTargetNames.PurposeFor(principalId),
        trimmed,
        principalId,
        DateTimeOffset.UtcNow,
        cancellationToken).ConfigureAwait(false);
      LogChanged(Logger, protectedSecretWrite == ProtectedSecretWrite.Inserted ? "set" : "replace", principalId, null);
    }
    catch (Exception exception) when (IsStorageFailure(exception))
    {
      LogStorageFailed(Logger, exception.GetType().Name, exception);
      return ChatTargetProblems.StorageFailed();
    }

    return await GetStatusAsync(principalId, cancellationToken).ConfigureAwait(false);
  }

  public async Task<OneOf<UserChatTargetStatus, SharedProblemDetails>> ClearAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken)
  {
    AiByokMode aiByokMode = await ReadModeAsync(cancellationToken).ConfigureAwait(false);
    if (aiByokMode == AiByokMode.Off)
    {
      return UserChatTargetProblems.ByokOff();
    }

    if (!ProtectedSecretStore.StorageAvailable)
    {
      return ChatTargetProblems.StorageUnavailable(HostEnvironment.IsDevelopment());
    }

    try
    {
      _ = await ProtectedSecretStore.ClearAsync(UserChatTargetNames.NameFor(principalId), cancellationToken).ConfigureAwait(false);
    }
    catch (Exception exception) when (IsStorageFailure(exception))
    {
      LogStorageFailed(Logger, exception.GetType().Name, exception);
      return ChatTargetProblems.StorageFailed();
    }

    LogChanged(Logger, "clear", principalId, null);
    return await GetStatusAsync(principalId, cancellationToken).ConfigureAwait(false);
  }

  public async Task DeleteForPrincipalAsync(PrincipalId principalId, CancellationToken cancellationToken)
  {
    if (!ProtectedSecretStore.StorageAvailable)
    {
      return;
    }

    try
    {
      _ = await ProtectedSecretStore.ClearAsync(UserChatTargetNames.NameFor(principalId), cancellationToken).ConfigureAwait(false);
    }
    catch (Exception exception) when (IsStorageFailure(exception))
    {
      LogStorageFailed(Logger, exception.GetType().Name, exception);
      return;
    }

    LogChanged(Logger, "delete", principalId, null);
  }

  public async Task<string?> ReadAsync(PrincipalId principalId, CancellationToken cancellationToken)
  {
    if (!ProtectedSecretStore.StorageAvailable)
    {
      return null;
    }

    try
    {
      return await ProtectedSecretStore.UnprotectAsync(
        UserChatTargetNames.NameFor(principalId),
        UserChatTargetNames.PurposeFor(principalId),
        cancellationToken).ConfigureAwait(false);
    }
    catch (Exception exception) when (IsStorageFailure(exception))
    {
      LogStorageFailed(Logger, exception.GetType().Name, exception);
      return null;
    }
  }

  private async Task<AiByokMode> ReadModeAsync(CancellationToken cancellationToken)
  {
    if (SiteSettingsStore is null)
    {
      return AiByokMode.Allow;
    }

    try
    {
      SiteSettings? siteSettings = await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
      return siteSettings?.AiByokMode ?? AiByokMode.Allow;
    }
    catch (Exception exception) when (IsStorageFailure(exception))
    {
      LogStorageFailed(Logger, exception.GetType().Name, exception);
      return AiByokMode.Allow;
    }
  }

  private UserChatTargetStatus Hidden(AiByokMode aiByokMode, bool host) =>
    new(
      visible: false,
      aiByokMode: aiByokMode,
      configured: false,
      needsReplacement: false,
      canChange: false,
      storageAvailable: ProtectedSecretStore.StorageAvailable,
      supersededByHost: host,
      suffix: null);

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
