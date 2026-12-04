#region Purpose
// Server port the completion handler calls. The application layer does not reference a model SDK.
#endregion

#region Design
// IsConfiguredAsync is the fake flag, the host key, or one read of the admin secret. BeginKeyResolution
// opens a slot on the caller's async flow; the server upstream fills it, including the mode, from
// that read and CompleteAsync consumes the key, so one turn does not read twice. A value set inside
// IsConfiguredAsync would not be visible to the caller, which is why the mode lives on the slot.
// A changed admin key is visible on the next call. CompleteAsync either
// returns the model's text and function calls or a problem whose detail is safe to show.
// Implementations must not execute tool declarations. Model is the sync host-or-fake view; the
// configuration handler computes the model from options once IsConfiguredAsync is true, so an
// admin-only key still reports one.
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

  XaiByokMode ResolvedXaiByokMode => XaiByokMode.Allow;

  string MissingKeyDetail(bool development) => XaiChatDefaults.HostSetupText(development);
}
