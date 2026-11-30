#region Purpose
// SessionChanged drops drafts when the signed-in principal changes.
#endregion

#region Design
// Task 544. AuthenticationStateListener dispatches this with AskReferenceState.PrincipalIdOf
// after the persisted state has loaded. The same principal keeps the drafts. A different
// principal, including signed out, replaces them with an empty map and adopts the new id.
// The listener cancels a pending pause first so that pause cannot write the old text after
// this action. The post-processor persists the empty map.
#endregion

namespace TimeWarp.Architecture.Features.Applications;

partial class FormDraftState
{
  public static class SessionChangedActionSet
  {
    [CommandPaletteOptOut("State reset run by authentication changes.")]
    public sealed class Action : IBaseAction
    {
      /// <summary>From <see cref="AskReferenceState.PrincipalIdOf"/>.</summary>
      public string PrincipalId { get; }

      public Action(string principalId)
      {
        PrincipalId = principalId ?? throw new ArgumentNullException(nameof(principalId));
      }
    }

    internal sealed class Handler(IStore store) : BaseHandler<Action>(store)
    {
      public override ValueTask Handle(Action action, CancellationToken cancellationToken)
      {
        ArgumentNullException.ThrowIfNull(action);
        cancellationToken.ThrowIfCancellationRequested();
        if (string.Equals(FormDraftState.PrincipalId, action.PrincipalId, StringComparison.Ordinal))
        {
          return ValueTask.CompletedTask;
        }

        FormDraftState.Adopt(action.PrincipalId);
        return ValueTask.CompletedTask;
      }
    }
  }
}
