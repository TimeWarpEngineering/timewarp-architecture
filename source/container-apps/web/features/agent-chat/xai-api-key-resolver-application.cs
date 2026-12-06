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

public enum XaiApiKeyOrigin
{
  None = 0,

  Host = 1,

  User = 2,

  Site = 3
}

public sealed record ResolvedXaiApiKey(string? ApiKey, XaiByokMode XaiByokMode, XaiApiKeyOrigin XaiApiKeyOrigin);

public interface IXaiApiKeyResolver
{
  Task<ResolvedXaiApiKey> ResolveAsync(CancellationToken cancellationToken);
}

public sealed class XaiApiKeyResolver : IXaiApiKeyResolver
{
  private static readonly Action<ILogger, string, Exception?> LogModeUnreadable =
    LoggerMessage.Define<string>
    (
      LogLevel.Warning,
      new EventId(1, nameof(LogModeUnreadable)),
      "xAI BYOK mode could not be read ({ExceptionType})"
    );

  private readonly IOptionsMonitor<XaiChatOptions> OptionsOptionsMonitor;
  private readonly ISiteSettingsStore? SiteSettingsStore;
  private readonly IUserXaiApiKey UsersUserXaiApiKey;
  private readonly ISiteXaiApiKey SiteSiteXaiApiKey;
  private readonly ICurrentPrincipalAccessor? CurrentPrincipalAccessor;
  private readonly ILogger<XaiApiKeyResolver>? Logger;

  public XaiApiKeyResolver(
    IOptionsMonitor<XaiChatOptions> optionsMonitor,
    IUserXaiApiKey userXaiApiKey,
    ISiteXaiApiKey siteXaiApiKey,
    ISiteSettingsStore? siteSettingsStore = null,
    ICurrentPrincipalAccessor? currentPrincipalAccessor = null,
    ILogger<XaiApiKeyResolver>? logger = null)
  {
    OptionsOptionsMonitor = optionsMonitor ?? throw new ArgumentNullException(nameof(optionsMonitor));
    UsersUserXaiApiKey = userXaiApiKey ?? throw new ArgumentNullException(nameof(userXaiApiKey));
    SiteSiteXaiApiKey = siteXaiApiKey ?? throw new ArgumentNullException(nameof(siteXaiApiKey));
    SiteSettingsStore = siteSettingsStore;
    CurrentPrincipalAccessor = currentPrincipalAccessor;
    Logger = logger;
  }

  public async Task<ResolvedXaiApiKey> ResolveAsync(CancellationToken cancellationToken)
  {
    XaiByokMode xaiByokMode = await ReadModeAsync(cancellationToken).ConfigureAwait(false);
    string? host = OptionsOptionsMonitor.CurrentValue.ApiKey;
    if (!string.IsNullOrWhiteSpace(host))
    {
      return new ResolvedXaiApiKey(host, xaiByokMode, XaiApiKeyOrigin.Host);
    }

    if (xaiByokMode != XaiByokMode.Off)
    {
      PrincipalId? currentPrincipalId = await CurrentPrincipalIdAsync(cancellationToken).ConfigureAwait(false);
      if (currentPrincipalId is { } principalId)
      {
        string? userKey = await UsersUserXaiApiKey.ReadAsync(principalId, cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(userKey))
        {
          return new ResolvedXaiApiKey(userKey, xaiByokMode, XaiApiKeyOrigin.User);
        }
      }
    }

    if (xaiByokMode == XaiByokMode.Required)
    {
      return new ResolvedXaiApiKey(null, xaiByokMode, XaiApiKeyOrigin.None);
    }

    string? siteKey = await SiteSiteXaiApiKey.ResolveApiKeyAsync(cancellationToken).ConfigureAwait(false);
    if (!string.IsNullOrWhiteSpace(siteKey))
    {
      return new ResolvedXaiApiKey(siteKey, xaiByokMode, XaiApiKeyOrigin.Site);
    }

    return new ResolvedXaiApiKey(null, xaiByokMode, XaiApiKeyOrigin.None);
  }

  private async Task<XaiByokMode> ReadModeAsync(CancellationToken cancellationToken)
  {
    if (SiteSettingsStore is null)
    {
      return XaiByokMode.Allow;
    }

    try
    {
      SiteSettings? siteSettings = await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
      return siteSettings?.XaiByokMode ?? XaiByokMode.Allow;
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      if (Logger is not null)
      {
        LogModeUnreadable(Logger, exception.GetType().Name, exception);
      }

      return XaiByokMode.Required;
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
