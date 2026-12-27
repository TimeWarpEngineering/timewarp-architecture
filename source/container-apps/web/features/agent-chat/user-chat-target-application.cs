#region Purpose
// Stores one user's chat target (endpoint, model, API key) and removes it when that principal is retired.
#endregion

#region Design
// The row name and Data Protection purpose both include the user id. The plaintext is ChatTarget
// JSON. Set checks all three fields, refuses when the site mode is Off, then asks IChatTargetProbe
// with the submitted endpoint and key. A probe problem is returned as-is and the row is left
// unchanged. Status loads the row for the suffix, which the caller stored as the key's last four
// characters, and unprotects to tell a readable target from one that needs replacement; the
// endpoint and model are returned only after that read succeeds. The status value is the suffix,
// not the key. Read unprotects with that user's purpose only. Delete removes the row and does not
// unprotect. Audit lines name the action and the user id. They do not include the key, the
// suffix, or the endpoint. A store failure is 503 from status, set, and clear, and is logged as
// the exception type. The host key does not block a write: Ask ignores the row until the host key
// is cleared, and the status says so.
// GetStatusAsync: Status for Profile. The plaintext is not returned.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public readonly record struct UserChatTargetRead(ChatTarget? ChatTarget, ProtectedSecretRecord? ProtectedSecretRecord)
{
  public bool NeedsReplacement => ProtectedSecretRecord is not null && ChatTarget is null;
}

public interface IUserChatTarget
{
  Task<OneOf<UserChatTargetStatus, SharedProblemDetails>> GetStatusAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken);

  Task<OneOf<UserChatTargetStatus, SharedProblemDetails>> SetAsync(
    PrincipalId principalId,
    string endpoint,
    string model,
    string apiKey,
    CancellationToken cancellationToken);

  Task<OneOf<UserChatTargetStatus, SharedProblemDetails>> ClearAsync(
    PrincipalId principalId,
    CancellationToken cancellationToken);

  Task DeleteForPrincipalAsync(PrincipalId principalId, CancellationToken cancellationToken);

  Task<OneOf<UserChatTargetRead, SharedProblemDetails>> ReadAsync(PrincipalId principalId, CancellationToken cancellationToken);
}

public sealed class UserChatTarget : IUserChatTarget
{
  private static readonly Action<ILogger, string, PrincipalId, Exception?> LogChanged =
    LoggerMessage.Define<string, PrincipalId>
    (
      LogLevel.Information,
      new EventId(1, nameof(LogChanged)),
      "User chat target {Action} for {PrincipalId}"
    );

  private static readonly Action<ILogger, string, Exception?> LogStorageFailed =
    LoggerMessage.Define<string>
    (
      LogLevel.Warning,
      new EventId(2, nameof(LogStorageFailed)),
      "User chat target storage failed ({ExceptionType})"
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
    ChatTarget? hostChatTarget = HostChatTarget.From(OptionsOptionsMonitor.CurrentValue);
    if (aiByokMode == AiByokMode.Off)
    {
      return Hidden(aiByokMode, hostChatTarget);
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
        supersededByHost: hostChatTarget is not null,
        suffix: null,
        endpoint: null,
        model: null,
        hostEndpoint: hostChatTarget?.Endpoint,
        hostModel: hostChatTarget?.Model);
    }

    OneOf<UserChatTargetRead, SharedProblemDetails> read = await ReadAsync(principalId, cancellationToken).ConfigureAwait(false);
    if (read.TryPickT1(out SharedProblemDetails sharedProblemDetails, out UserChatTargetRead userChatTargetRead))
    {
      return sharedProblemDetails;
    }

    return new UserChatTargetStatus(
      visible: true,
      aiByokMode: aiByokMode,
      configured: userChatTargetRead.ChatTarget is not null,
      needsReplacement: userChatTargetRead.NeedsReplacement,
      canChange: true,
      storageAvailable: true,
      supersededByHost: hostChatTarget is not null,
      suffix: userChatTargetRead.ProtectedSecretRecord?.Suffix,
      endpoint: userChatTargetRead.ChatTarget?.Endpoint,
      model: userChatTargetRead.ChatTarget?.Model,
      hostEndpoint: hostChatTarget?.Endpoint,
      hostModel: hostChatTarget?.Model);
  }

  public async Task<OneOf<UserChatTargetStatus, SharedProblemDetails>> SetAsync(
    PrincipalId principalId,
    string endpoint,
    string model,
    string apiKey,
    CancellationToken cancellationToken)
  {
    ArgumentNullException.ThrowIfNull(endpoint);
    ArgumentNullException.ThrowIfNull(model);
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

    if (!ChatTargetFields.IsAcceptable(endpoint, model, apiKey))
    {
      return UserChatTargetProblems.Rejected(endpoint, model, apiKey);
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

    try
    {
      ProtectedSecretWrite protectedSecretWrite = await ProtectedSecretStore.SetAsync(
        UserChatTargetNames.NameFor(principalId),
        UserChatTargetNames.PurposeFor(principalId),
        chatTarget.ToPayload(),
        chatTarget.Suffix,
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

  public async Task<OneOf<UserChatTargetRead, SharedProblemDetails>> ReadAsync(PrincipalId principalId, CancellationToken cancellationToken)
  {
    if (!ProtectedSecretStore.StorageAvailable)
    {
      return default(UserChatTargetRead);
    }

    try
    {
      string name = UserChatTargetNames.NameFor(principalId);
      ProtectedSecretRecord? storedProtectedSecretRecord = await ProtectedSecretStore.FindAsync(name, cancellationToken).ConfigureAwait(false);
      if (storedProtectedSecretRecord is null)
      {
        return default(UserChatTargetRead);
      }

      string? payload = await ProtectedSecretStore.UnprotectAsync(
        name, UserChatTargetNames.PurposeFor(principalId), cancellationToken).ConfigureAwait(false);
      return new UserChatTargetRead(ChatTarget.FromPayload(payload), storedProtectedSecretRecord);
    }
    catch (Exception exception) when (IsStorageFailure(exception))
    {
      LogStorageFailed(Logger, exception.GetType().Name, exception);
      return ChatTargetProblems.StorageFailed();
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

  private UserChatTargetStatus Hidden(AiByokMode aiByokMode, ChatTarget? hostChatTarget) =>
    new(
      visible: false,
      aiByokMode: aiByokMode,
      configured: false,
      needsReplacement: false,
      canChange: false,
      storageAvailable: ProtectedSecretStore.StorageAvailable,
      supersededByHost: hostChatTarget is not null,
      suffix: null,
      endpoint: null,
      model: null,
      hostEndpoint: hostChatTarget?.Endpoint,
      hostModel: hostChatTarget?.Model);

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
