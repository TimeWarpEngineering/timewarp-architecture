#region Purpose
// Answers the settings slice's IAssistantChatTargetCheck: a host chat target, a stored site chat target, or the fake upstream.
#endregion

#region Design
// Task 635. The Setup row "the assistant has no chat target" uses the same notion of configured
// as Ask, without the person's own key: the fake upstream where AiChatFakeUpstream allows it
// (the same rule AiChatUpstream reads), else ISiteChatTarget.ResolveAsync, which is the host
// target when AI:ApiKey is set and otherwise the stored site row. A store that cannot be read
// resolves null there, so the row shows; Admin → AI then says why.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

[CrossSliceReference(typeof(Settings.Application.IAssistantChatTargetCheck), "The Setup checklist asks the agent-chat slice whether the assistant has a site-wide chat target (task 635).")]
public sealed class AssistantChatTargetCheck : Settings.Application.IAssistantChatTargetCheck
{
  private readonly ISiteChatTarget SiteSiteChatTarget;
  private readonly IOptionsMonitor<AiChatOptions> OptionsOptionsMonitor;
  private readonly IHostEnvironment HostEnvironment;

  public AssistantChatTargetCheck(
    ISiteChatTarget siteChatTarget,
    IOptionsMonitor<AiChatOptions> optionsMonitor,
    IHostEnvironment hostEnvironment)
  {
    SiteSiteChatTarget = siteChatTarget ?? throw new ArgumentNullException(nameof(siteChatTarget));
    OptionsOptionsMonitor = optionsMonitor ?? throw new ArgumentNullException(nameof(optionsMonitor));
    HostEnvironment = hostEnvironment ?? throw new ArgumentNullException(nameof(hostEnvironment));
  }

  public async Task<bool> HasChatTargetAsync(CancellationToken cancellationToken)
  {
    if (AiChatFakeUpstream.Active(OptionsOptionsMonitor.CurrentValue, HostEnvironment))
    {
      return true;
    }

    return await SiteSiteChatTarget.ResolveAsync(cancellationToken).ConfigureAwait(false) is not null;
  }
}
