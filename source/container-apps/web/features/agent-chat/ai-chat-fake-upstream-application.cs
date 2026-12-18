#region Purpose
// The one rule for when AI:UseFakeUpstream is honored: Development or Testing only.
#endregion

#region Design
// AiChatUpstream hands out the fake client by this rule, and AssistantChatTargetCheck (task 635)
// counts the fake as a chat target by the same rule, so the Setup row and Ask agree.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

public static class AiChatFakeUpstream
{
  public static bool Allowed(IHostEnvironment hostEnvironment)
  {
    ArgumentNullException.ThrowIfNull(hostEnvironment);
    return hostEnvironment.IsDevelopment() || hostEnvironment.IsEnvironment("Testing");
  }

  public static bool Active(AiChatOptions aiChatOptions, IHostEnvironment hostEnvironment)
  {
    ArgumentNullException.ThrowIfNull(aiChatOptions);
    return aiChatOptions.UseFakeUpstream && Allowed(hostEnvironment);
  }
}
