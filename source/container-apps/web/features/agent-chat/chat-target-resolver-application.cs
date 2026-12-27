#region Purpose
// Chooses the chat target (endpoint, model, API key) for one Ask turn: host, then the user or the site per policy.
#endregion

#region Design
// The host target is read from IOptionsMonitor, so a configuration change is visible on the next
// call. It exists only when AI:ApiKey is non-whitespace, and then AI:Endpoint and AI:Model must
// also be explicitly set and valid. There is no fallback to AiChatDefaults: a host key is never
// paired with a site or user endpoint or model, and never with the xAI placeholders. Incomplete
// host config throws so resolve does not fall through. The mode is read from ISiteSettingsStore on
// every call, so an admin change is visible on the next call. Required does not call the site
// store. Off does not read a user row. Allow reads the user row first and the site row only when
// the user has none. A missing principal skips the user tier. A missing settings store reads as
// Allow. A settings read that throws is logged and treated as Required, so the site target is not
// used when the mode is unknown. The key is returned to the caller and is not logged.
// ReadPolicyAsync: Required skips the site tier. Allow would bill the site when the mode cannot be read.
// The same read carries AssistantScopeMode and ScopeInstructions (task 620) onto the resolved
// target, so the relay decides scope from this turn's read and nothing is cached across turns.
// A missing store, a missing row, or a read that throws stays InstructionsOnly with the default
// text, the protected value.
// HostChatTarget: The host tier, or null when AI:ApiKey is blank. Incomplete host config throws.
// ResolvedChatTarget: Endpoint, Model, and ApiKey are all null when Origin is None. AssistantScopeMode
// and ScopeInstructions default to InstructionsOnly and empty (the default text), so a target
// built without a settings read is scoped.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public enum ChatTargetOrigin
{
  None = 0,

  Host = 1,

  User = 2,

  Site = 3
}

public sealed record ResolvedChatTarget(
  string? Endpoint,
  string? Model,
  string? ApiKey,
  AiByokMode AiByokMode,
  ChatTargetOrigin ChatTargetOrigin,
  AssistantScopeMode AssistantScopeMode = AssistantScopeMode.InstructionsOnly,
  string ScopeInstructions = "")
{
  public SharedProblemDetails? StorageSharedProblemDetails { get; init; }
  public bool NeedsReplacement { get; init; }

  public static ResolvedChatTarget From(ChatTarget chatTarget, AiByokMode aiByokMode, ChatTargetOrigin chatTargetOrigin)
  {
    ArgumentNullException.ThrowIfNull(chatTarget);
    return new ResolvedChatTarget(chatTarget.Endpoint, chatTarget.Model, chatTarget.ApiKey, aiByokMode, chatTargetOrigin);
  }

  public static ResolvedChatTarget None(AiByokMode aiByokMode) => new(null, null, null, aiByokMode, ChatTargetOrigin.None);

  public override string ToString() =>
    ChatTargetOrigin + " " + AiByokMode + " " + Endpoint + " " + Model;
}

public static class HostChatTarget
{
  public static ChatTarget? From(AiChatOptions aiChatOptions)
  {
    ArgumentNullException.ThrowIfNull(aiChatOptions);
    if (string.IsNullOrWhiteSpace(aiChatOptions.ApiKey))
    {
      return null;
    }

    string? reason = IncompleteReason(aiChatOptions);
    if (reason is not null)
    {
      throw new InvalidOperationException(reason);
    }

    return new ChatTarget(aiChatOptions.Endpoint!, aiChatOptions.Model!, aiChatOptions.ApiKey);
  }

  public static string? IncompleteReason(AiChatOptions aiChatOptions)
  {
    ArgumentNullException.ThrowIfNull(aiChatOptions);
    if (string.IsNullOrWhiteSpace(aiChatOptions.ApiKey))
    {
      return null;
    }

    List<string> missing = [];
    if (!ChatTargetFields.IsAcceptableHostEndpoint(aiChatOptions.Endpoint))
    {
      missing.Add(AiChatDefaults.EndpointKey);
    }

    if (!ChatTargetFields.IsAcceptableModel(aiChatOptions.Model))
    {
      missing.Add(AiChatDefaults.ModelKey);
    }

    if (missing.Count == 0)
    {
      return null;
    }

    return "When " + AiChatDefaults.ApiKeyKey + " is set, " + string.Join(" and ", missing)
      + " must also be set and valid. " + ChatTargetFields.HostEndpointMessage + " "
      + ChatTargetFields.ModelMessage;
  }
}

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
      "Chat BYOK mode could not be read ({ExceptionType})"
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
    TurnPolicy turnPolicy = await ReadPolicyAsync(cancellationToken).ConfigureAwait(false);
    ResolvedChatTarget resolvedChatTarget = await ResolveTargetAsync(turnPolicy.AiByokMode, cancellationToken).ConfigureAwait(false);
    return resolvedChatTarget with
    {
      AssistantScopeMode = turnPolicy.AssistantScopeMode,
      ScopeInstructions = turnPolicy.ScopeInstructions
    };
  }

  private async Task<ResolvedChatTarget> ResolveTargetAsync(AiByokMode aiByokMode, CancellationToken cancellationToken)
  {
    if (HostChatTarget.From(OptionsOptionsMonitor.CurrentValue) is { } hostChatTarget)
    {
      return ResolvedChatTarget.From(hostChatTarget, aiByokMode, ChatTargetOrigin.Host);
    }

    if (aiByokMode != AiByokMode.Off)
    {
      PrincipalId? currentPrincipalId = await CurrentPrincipalIdAsync(cancellationToken).ConfigureAwait(false);
      if (currentPrincipalId is { } principalId)
      {
        OneOf<UserChatTargetRead, SharedProblemDetails> read = await UsersUserChatTarget.ReadAsync(principalId, cancellationToken).ConfigureAwait(false);
        if (read.TryPickT1(out SharedProblemDetails sharedProblemDetails, out UserChatTargetRead userChatTargetRead))
        {
          return ResolvedChatTarget.None(aiByokMode) with { StorageSharedProblemDetails = sharedProblemDetails };
        }

        if (userChatTargetRead.NeedsReplacement)
        {
          return ResolvedChatTarget.None(aiByokMode) with { NeedsReplacement = true };
        }

        if (userChatTargetRead.ChatTarget is { } userChatTarget)
        {
          return ResolvedChatTarget.From(userChatTarget, aiByokMode, ChatTargetOrigin.User);
        }
      }
    }

    if (aiByokMode == AiByokMode.Required)
    {
      return ResolvedChatTarget.None(aiByokMode);
    }

    ChatTarget? siteChatTarget = await SiteSiteChatTarget.ResolveAsync(cancellationToken).ConfigureAwait(false);
    if (siteChatTarget is not null)
    {
      return ResolvedChatTarget.From(siteChatTarget, aiByokMode, ChatTargetOrigin.Site);
    }

    return ResolvedChatTarget.None(aiByokMode);
  }

  private async Task<TurnPolicy> ReadPolicyAsync(CancellationToken cancellationToken)
  {
    if (SiteSettingsStore is null)
    {
      return new TurnPolicy(AiByokMode.Allow, AssistantScopeMode.InstructionsOnly, "");
    }

    try
    {
      SiteSettings? siteSettings = await SiteSettingsStore.GetAsync(cancellationToken).ConfigureAwait(false);
      return siteSettings is null
        ? new TurnPolicy(AiByokMode.Allow, AssistantScopeMode.InstructionsOnly, "")
        : new TurnPolicy(siteSettings.AiByokMode, siteSettings.AssistantScopeMode, siteSettings.ScopeInstructions);
    }
    catch (Exception exception) when (exception is not OperationCanceledException)
    {
      if (Logger is not null)
      {
        LogModeUnreadable(Logger, exception.GetType().Name, exception);
      }

      return new TurnPolicy(AiByokMode.Required, AssistantScopeMode.InstructionsOnly, "");
    }
  }

  private readonly record struct TurnPolicy(AiByokMode AiByokMode, AssistantScopeMode AssistantScopeMode, string ScopeInstructions);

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
