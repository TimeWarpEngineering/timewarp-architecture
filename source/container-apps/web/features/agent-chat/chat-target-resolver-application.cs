#region Purpose
// Chooses the xAI API key for one Ask turn: host, then the user or the site per policy.
#endregion

#region Design
// The host key is read from IOptionsMonitor, so a configuration change is visible on the next
// call. The mode is read from ISiteSettingsStore on every call, so an admin change is visible
// on the next call. Required does not call the site store. Off does not read a user row. Allow
// reads the user row first and the site row only when the user has none. A missing principal
// skips the user tier. A missing settings store reads as Allow. A settings read that throws is
// logged and treated as Required, so the site key is not used when the mode is unknown. The
// plaintext is returned to the caller and is not logged.
// ReadModeAsync: Required skips the site tier. Allow would bill the site when the mode cannot be read.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public enum ChatTargetOrigin
{
  None = 0,

  Host = 1,

  User = 2,

  Site = 3
}

public sealed record ResolvedChatTarget(string? ApiKey, AiByokMode AiByokMode, ChatTargetOrigin ChatTargetOrigin);

public interface IChatTargetResolver
{
  Task<ResolvedChatTarget> ResolveAsync(CancellationToken cancellationToken);
}

public sealed class ChatTargetResolver : IChatTargetResolver
{
  private static readonly Action<ILogger, string, Exception?> LogModeUnreadable =
    LoggerMessage.Define<string>
    (
      LogLevel.Warning,
      new EventId(1, nameof(LogModeUnreadable)),
      "xAI BYOK mode could not be read ({ExceptionType})"
    );

  private readonly IOptionsMonitor<AiChatOptions> OptionsOptionsMonitor;
  private readonly ISiteSettingsStore? SiteSettingsStore;
  private readonly IUserChatTarget UsersUserChatTarget;
  private readonly ISiteChatTarget SiteSiteChatTarget;
  private readonly ICurrentPrincipalAccessor? CurrentPrincipalAccessor;
  private readonly ILogger<ChatTargetResolver>? Logger;

  public ChatTargetResolver(
    IOptionsMonitor<AiChatOptions> optionsMonitor,
    IUserChatTarget userChatTarget,
    ISiteChatTarget siteChatTarget,
    ISiteSettingsStore? siteSettingsStore = null,
    ICurrentPrincipalAccessor? currentPrincipalAccessor = null,
    ILogger<ChatTargetResolver>? logger = null)
  {
    OptionsOptionsMonitor = optionsMonitor ?? throw new ArgumentNullException(nameof(optionsMonitor));
    UsersUserChatTarget = userChatTarget ?? throw new ArgumentNullException(nameof(userChatTarget));
    SiteSiteChatTarget = siteChatTarget ?? throw new ArgumentNullException(nameof(siteChatTarget));
    SiteSettingsStore = siteSettingsStore;
    CurrentPrincipalAccessor = currentPrincipalAccessor;
    Logger = logger;
  }

  public async Task<ResolvedChatTarget> ResolveAsync(CancellationToken cancellationToken)
  {
    AiByokMode aiByokMode = await ReadModeAsync(cancellationToken).ConfigureAwait(false);
    string? host = OptionsOptionsMonitor.CurrentValue.ApiKey;
    if (!string.IsNullOrWhiteSpace(host))
    {
      return new ResolvedChatTarget(host, aiByokMode, ChatTargetOrigin.Host);
    }

    if (aiByokMode != AiByokMode.Off)
    {
      PrincipalId? currentPrincipalId = await CurrentPrincipalIdAsync(cancellationToken).ConfigureAwait(false);
      if (currentPrincipalId is { } principalId)
      {
        string? userKey = await UsersUserChatTarget.ReadAsync(principalId, cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(userKey))
        {
          return new ResolvedChatTarget(userKey, aiByokMode, ChatTargetOrigin.User);
        }
      }
    }

    if (aiByokMode == AiByokMode.Required)
    {
      return new ResolvedChatTarget(null, aiByokMode, ChatTargetOrigin.None);
    }

    string? siteKey = await SiteSiteChatTarget.ResolveApiKeyAsync(cancellationToken).ConfigureAwait(false);
    if (!string.IsNullOrWhiteSpace(siteKey))
    {
      return new ResolvedChatTarget(siteKey, aiByokMode, ChatTargetOrigin.Site);
    }

    return new ResolvedChatTarget(null, aiByokMode, ChatTargetOrigin.None);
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
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      if (Logger is not null)
      {
        LogModeUnreadable(Logger, exception.GetType().Name, exception);
      }

      return AiByokMode.Required;
    }
  }

  private async Task<PrincipalId?> CurrentPrincipalIdAsync(CancellationToken cancellationToken)
  {
    if (CurrentPrincipalAccessor is null)
    {
      return null;
    }

    return await CurrentPrincipalAccessor
      .GetCurrentPrincipalIdAsync(cancellationToken)
      .ConfigureAwait(false);
  }
}
