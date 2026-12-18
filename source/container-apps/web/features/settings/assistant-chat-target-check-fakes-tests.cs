#region Purpose
// Shared fake for runfiles that build a settings handler: a fixed answer to IAssistantChatTargetCheck.
#endregion

#region Design
// Task 635. GetSiteSettings, UpdateSiteSettings and MarkAuthenticationSetupIntended ask whether the
// assistant has a site-wide chat target. A test that is not about the assistant row passes
// ConfiguredFixedAssistantChatTarget, so that row stays hidden and the test's own rows are the whole list. UnconfiguredFixedAssistantChatTarget is
// the answer for a site with no host AI configuration and no stored site chat target.
#endregion

namespace TimeWarp.Architecture.Features.Settings.Application;

internal sealed class FixedAssistantChatTarget(bool hasChatTarget) : IAssistantChatTargetCheck
{
  public static FixedAssistantChatTarget ConfiguredFixedAssistantChatTarget { get; } = new(hasChatTarget: true);

  public static FixedAssistantChatTarget UnconfiguredFixedAssistantChatTarget { get; } = new(hasChatTarget: false);

  public Task<bool> HasChatTargetAsync(CancellationToken cancellationToken) => Task.FromResult(hasChatTarget);
}
