#region Purpose
// SetPendingNickname: marks a just-registered credential as awaiting its user nickname (prefilled with the provider name).
#endregion

#region Design
// Used by flows that complete a ceremony OUTSIDE CredentialsState (PasskeysPage's
// CompletePasskeyRegistration via PasskeyCeremonyClient). AddPasskey's own handler sets the same
// two fields directly. Pure state mutation — no HTTP. Task 248-001.
// Action: the generated dispatcher drops nullability, so an empty provider label means there
// is no provider name and the prefill falls back.
#endregion

namespace TimeWarp.Architecture.Features.Identity;

partial class CredentialsState
{
  internal static class SetPendingNicknameActionSet
  {
    internal sealed class Action : IBaseAction
    {
      public Action(CredentialId credentialId, string providerLabel)
      {
        CredentialId = credentialId;
        ProviderLabel = string.IsNullOrWhiteSpace(providerLabel) ? null : providerLabel;
      }

      public CredentialId CredentialId { get; }
      public string? ProviderLabel { get; }
    }

    internal sealed class Handler : BaseHandler<Action>
    {
      public Handler(IStore store) : base(store)
      {
      }

      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        _ = cancellationToken;
        CredentialsState.PendingNicknameCredentialId = action.CredentialId;
        CredentialsState.PendingNicknameDefault = action.ProviderLabel;
        CredentialsState.PendingNicknameOwnedByPrompt = false;
        return ValueTask.CompletedTask;
      }
    }
  }
}
