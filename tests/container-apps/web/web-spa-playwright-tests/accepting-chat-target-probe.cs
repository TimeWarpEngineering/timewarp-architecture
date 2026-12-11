#region Purpose
// IChatTargetProbe for browser tests that save a chat target without calling a provider.
#endregion

#region Design
// Site and personal saves probe GET {endpoint}/models before they store anything. A browser test
// registers this probe in place of the real one so a made-up key saves. It still refuses a blank key.
#endregion

namespace WebSpaPlaywright_;

internal sealed class AcceptingChatTargetProbe : IChatTargetProbe
{
  public Task<OneOf<bool, SharedProblemDetails>> ValidateAsync(string endpoint, string apiKey, CancellationToken cancellationToken)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
    cancellationToken.ThrowIfCancellationRequested();
    return Task.FromResult<OneOf<bool, SharedProblemDetails>>(true);
  }
}
