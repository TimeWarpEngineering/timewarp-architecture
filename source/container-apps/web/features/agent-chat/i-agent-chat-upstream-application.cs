#region Purpose
// Server port the completion handler calls. The application layer does not reference a model SDK.
#endregion

#region Design
// IsConfiguredAsync is the fake flag, the host key, or one resolution of the user or site target.
// BeginKeyResolution opens a slot on the caller's async flow; the server upstream fills it with the
// resolved target (endpoint, model, key) and the mode from that read, and CompleteAsync consumes it, so one turn does not read twice. A value set inside
// IsConfiguredAsync would not be visible to the caller, which is why the mode lives on the slot.
// A changed admin or user target is visible on the next call. CompleteAsync either
// returns the model's text and function calls or a problem whose detail is safe to show.
// Implementations must not execute tool declarations. Model is the sync host-or-fake view.
// ResolvedModel and ResolvedEndpoint are the model and endpoint of the target the slot resolved,
// so a site or user target reports its own values; the configuration handler falls back to options
// when they are null (the fake, or a stub). ResolvedChatTargetOrigin is Host when the host triplet
// won.
// MissingKeyDetail: Sentence for a missing key. The default is the host setup text so a stub that
// does not know the policy keeps the pre-BYOK sentence.
#endregion

namespace TimeWarp.Architecture.Features.AgentChats.Application;

using static TimeWarp.Architecture.Features.AgentChats.CompleteAgentChat;

public interface IAgentChatUpstream
{
  void BeginKeyResolution()
  {
  }

  Task<bool> IsConfiguredAsync(CancellationToken cancellationToken);

  string? Model { get; }

  Task<OneOf<Response, SharedProblemDetails>> CompleteAsync
  (
    Command command,
    CancellationToken cancellationToken
  );

  AiByokMode ResolvedAiByokMode => AiByokMode.Allow;

  string? ResolvedModel => null;

  string? ResolvedEndpoint => null;

  ChatTargetOrigin ResolvedChatTargetOrigin => ChatTargetOrigin.None;

  string MissingKeyDetail(bool development) => AiChatDefaults.HostSetupText(development);
}
